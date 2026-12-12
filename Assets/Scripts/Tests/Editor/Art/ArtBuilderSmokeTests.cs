using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VanguardBreach.View.Art;

namespace VanguardBreach.Tests.Editor.Art
{
    public class ArtBuilderSmokeTests
    {
        private readonly List<UnityEngine.Object> m_CreatedObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object obj in m_CreatedObjects)
            {
                if (obj != null)
                {
                    UnityEngine.Object.DestroyImmediate(obj);
                }
            }

            m_CreatedObjects.Clear();
        }

        [Test]
        public void CustomUrpShaders_AreFoundAndCompileWithValidPasses()
        {
            string[] shaderNames =
            {
                TacticalShaderIds.WeaponSurfaceShaderName,
                TacticalShaderIds.HoloBarrierShaderName,
                TacticalShaderIds.SilhouetteHighlightShaderName,
                TacticalShaderIds.ArenaTrimShaderName
            };

            foreach (string shaderName in shaderNames)
            {
                Shader shader = Shader.Find(shaderName);
                Assert.IsNotNull(shader, $"Expected URP shader '{shaderName}' to be found.");
                Assert.IsTrue(TacticalShaderIds.IsValidShader(shader), $"Shader '{shaderName}' resolved to error shader.");
                Assert.AreEqual(shaderName, shader.name);
                Assert.GreaterOrEqual(shader.passCount, 1, $"Shader '{shaderName}' should have at least 1 pass.");
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader), $"Shader '{shaderName}' reported compilation errors.");
            }
        }

        [Test]
        public void TacticalShaderIds_LookupsNeverReturnLegacyBuiltInShader()
        {
            Shader weaponShader = TacticalShaderIds.FindWeaponSurfaceShader();
            Shader barrierShader = TacticalShaderIds.FindHoloBarrierShader();
            Shader silhouetteShader = TacticalShaderIds.FindSilhouetteHighlightShader();
            Shader missingFallback = TacticalShaderIds.FindUrpShaderOrFallback("VanguardBreach/DoesNotExist");

            Assert.IsTrue(TacticalShaderIds.IsValidShader(weaponShader));
            Assert.IsTrue(TacticalShaderIds.IsValidShader(barrierShader));
            Assert.IsTrue(TacticalShaderIds.IsValidShader(silhouetteShader));
            Assert.IsTrue(TacticalShaderIds.IsValidShader(missingFallback));

            Assert.AreEqual(TacticalShaderIds.UrpLitFallbackShaderName, missingFallback.name);
            Assert.AreNotEqual("Standard", weaponShader.name);
            Assert.AreNotEqual("Standard", barrierShader.name);
            Assert.AreNotEqual("Standard", silhouetteShader.name);
            Assert.AreNotEqual(0, TacticalShaderIds.HeatRatio);
            Assert.AreNotEqual(0, TacticalShaderIds.FrostAmount);
            Assert.AreNotEqual(0, TacticalShaderIds.BurnAmount);
            Assert.AreNotEqual(0, TacticalShaderIds.HitPulse);
            Assert.AreNotEqual(0, TacticalShaderIds.SonarReveal);
        }

        [Test]
        public void ProceduralTacticalTextures_Generates256TexturesAndDisposesCleanly()
        {
            ProceduralTacticalTextures textures = new ProceduralTacticalTextures(seed: 1337);
            try
            {
                Assert.IsFalse(textures.IsDisposed);

                AssertValid256Texture(textures.HexGridTexture);
                AssertValid256Texture(textures.BrushedGunmetalNormalMap);
                AssertValid256Texture(textures.BrushedGunmetalSmoothnessMap);
                AssertValid256Texture(textures.CircuitCamoTexture);
                AssertValid256Texture(textures.LadderRungGripTexture);
                AssertValid256Texture(textures.VaultBarricadeChevronTexture);
                AssertValid256Texture(textures.HazardStripeTexture);

                // Ensure generated textures contain meaningful variation rather than solid blank pixels
                AssertHasContrast(textures.HexGridTexture, "HexGridTexture should have visible hex grid contrast.");
                AssertHasContrast(textures.LadderRungGripTexture, "LadderRungGripTexture should have visible rung contrast.");
                AssertHasContrast(textures.VaultBarricadeChevronTexture, "VaultBarricadeChevronTexture should have visible chevron contrast.");
                AssertHasContrast(textures.HazardStripeTexture, "HazardStripeTexture should have visible hazard stripe contrast.");
            }
            finally
            {
                textures.Dispose();
            }

            Assert.IsTrue(textures.IsDisposed);
            Assert.IsNull(textures.HexGridTexture);
            Assert.IsNull(textures.BrushedGunmetalNormalMap);
            Assert.IsNull(textures.BrushedGunmetalSmoothnessMap);
            Assert.IsNull(textures.CircuitCamoTexture);
            Assert.IsNull(textures.LadderRungGripTexture);
            Assert.IsNull(textures.VaultBarricadeChevronTexture);
            Assert.IsNull(textures.HazardStripeTexture);

            // Idempotent second Dispose should not throw
            Assert.DoesNotThrow(() => textures.Dispose());
        }

        [Test]
        public void WeaponMasteryMaterialBuilder_CreatesDistinctPresetsForAllOperatorsAndTiers()
        {
            using var textures = new ProceduralTacticalTextures(seed: 42);

            var baseColorsByOperatorTier = new HashSet<string>();
            MasterySkinTier[] tiers = (MasterySkinTier[])Enum.GetValues(typeof(MasterySkinTier));

            foreach (string operatorId in WeaponMasteryMaterialBuilder.AllOperatorIds)
            {
                Color? previousTierColor = null;

                foreach (MasterySkinTier tier in tiers)
                {
                    Material mat = Track(WeaponMasteryMaterialBuilder.CreateWeaponMaterial(
                        operatorId,
                        tier,
                        TeamAffiliation.Alpha,
                        textures));

                    Assert.IsNotNull(mat);
                    Assert.AreEqual(TacticalShaderIds.WeaponSurfaceShaderName, mat.shader.name);

                    Color baseColor = mat.GetColor(TacticalShaderIds.BaseColor);
                    Color accentColor = mat.GetColor(TacticalShaderIds.AccentColor);
                    float metallic = mat.GetFloat(TacticalShaderIds.Metallic);
                    float smoothness = mat.GetFloat(TacticalShaderIds.Smoothness);

                    string signature = $"{baseColor.r:F3},{baseColor.g:F3},{baseColor.b:F3}|{accentColor.r:F3},{accentColor.g:F3},{accentColor.b:F3}|{metallic:F2}|{smoothness:F2}";
                    Assert.IsTrue(
                        baseColorsByOperatorTier.Add(signature),
                        $"Expected distinct material signature for ({operatorId}, {tier}).");

                    if (previousTierColor.HasValue)
                    {
                        Assert.AreNotEqual(previousTierColor.Value, baseColor, $"Tiers for {operatorId} should differ visually.");
                    }

                    previousTierColor = baseColor;
                }
            }

            var block = new MaterialPropertyBlock();
            WeaponMasteryMaterialBuilder.ApplyWeaponPreset(block, WeaponMasteryMaterialBuilder.PhantomId, MasterySkinTier.GodfallGold, TeamAffiliation.Bravo);
            WeaponMasteryMaterialBuilder.ApplyWeaponStatusEffects(block, heatRatio: 0.85f, frostAmount: 0.4f, burnAmount: 0.2f);
            Assert.AreEqual(0.85f, block.GetFloat(TacticalShaderIds.HeatRatio), 0.001f);
            Assert.AreEqual(0.4f, block.GetFloat(TacticalShaderIds.FrostAmount), 0.001f);
            Assert.AreEqual(0.2f, block.GetFloat(TacticalShaderIds.BurnAmount), 0.001f);
        }

        [Test]
        public void HoloBarrierAndSilhouetteMaterials_DifferentiateAlphaAndBravoTeams()
        {
            using var textures = new ProceduralTacticalTextures(seed: 77);

            Material alphaBarrier = Track(WeaponMasteryMaterialBuilder.CreateHoloBarrierMaterial(TeamAffiliation.Alpha, textures));
            Material bravoBarrier = Track(WeaponMasteryMaterialBuilder.CreateHoloBarrierMaterial(TeamAffiliation.Bravo, textures));
            Material alphaSilhouette = Track(WeaponMasteryMaterialBuilder.CreateOperatorSilhouetteMaterial(WeaponMasteryMaterialBuilder.AegisId, TeamAffiliation.Alpha));
            Material bravoSilhouette = Track(WeaponMasteryMaterialBuilder.CreateOperatorSilhouetteMaterial(WeaponMasteryMaterialBuilder.AegisId, TeamAffiliation.Bravo));

            Assert.AreEqual(TacticalShaderIds.HoloBarrierShaderName, alphaBarrier.shader.name);
            Assert.AreEqual(TacticalShaderIds.SilhouetteHighlightShaderName, alphaSilhouette.shader.name);

            Assert.AreNotEqual(
                alphaBarrier.GetColor(TacticalShaderIds.TeamColor),
                bravoBarrier.GetColor(TacticalShaderIds.TeamColor));
            Assert.AreNotEqual(
                alphaSilhouette.GetColor(TacticalShaderIds.TeamAccent),
                bravoSilhouette.GetColor(TacticalShaderIds.TeamAccent));
        }

        [Test]
        public void ArenaTrimAndLightingHelper_CreateTeamMaterialsAndApplyPresets()
        {
            Material alphaTrim = Track(TacticalArenaLightingHelper.CreateArenaTrimMaterial(TeamAffiliation.Alpha, 2.0f));
            Material bravoTrim = Track(TacticalArenaLightingHelper.CreateArenaTrimMaterial(TeamAffiliation.Bravo, 2.0f));
            Material neutralTrim = Track(TacticalArenaLightingHelper.CreateArenaTrimMaterial(null, 1.2f));

            Assert.AreEqual(TacticalShaderIds.ArenaTrimShaderName, alphaTrim.shader.name);
            Assert.AreNotEqual("Standard", alphaTrim.shader.name);
            Assert.AreNotEqual(
                alphaTrim.GetColor(TacticalShaderIds.TeamColor),
                bravoTrim.GetColor(TacticalShaderIds.TeamColor));
            Assert.AreEqual(
                TacticalArenaLightingHelper.NeutralTrimColor,
                neutralTrim.GetColor(TacticalShaderIds.TeamColor));

            Assert.DoesNotThrow(() => TacticalArenaLightingHelper.ApplyArenaLightingPreset(ArenaLightingPreset.NeonFoundry));
            Assert.DoesNotThrow(() => TacticalArenaLightingHelper.ApplyArenaLightingPreset(ArenaLightingPreset.OrbitalDock));
        }

        [Test]
        public void Level1ObstacleMaterials_UseUrpShadersAndProceduralTextures()
        {
            using var textures = new ProceduralTacticalTextures(seed: 2046);

            Material ladderLit = Track(TacticalArenaLightingHelper.CreateLadderGripMaterial(textures, useUnlit: false));
            Material ladderUnlit = Track(TacticalArenaLightingHelper.CreateLadderGripMaterial(textures, useUnlit: true));
            Material barricade = Track(TacticalArenaLightingHelper.CreateVaultBarricadeMaterial(textures));
            Material hazardWarning = Track(TacticalArenaLightingHelper.CreateHazardWarningMaterial(textures, emissionIntensity: 1.8f));
            Material hazardGrid = Track(TacticalArenaLightingHelper.CreateHazardLaserGridTrimMaterial(pulseSpeed: 3.5f, trimIntensity: 2.5f));

            Assert.AreEqual(TacticalShaderIds.UrpLitFallbackShaderName, ladderLit.shader.name);
            Assert.AreEqual(TacticalShaderIds.UrpUnlitFallbackShaderName, ladderUnlit.shader.name);
            Assert.AreEqual(TacticalShaderIds.UrpLitFallbackShaderName, barricade.shader.name);
            Assert.AreEqual(TacticalShaderIds.UrpLitFallbackShaderName, hazardWarning.shader.name);
            Assert.AreEqual(TacticalShaderIds.ArenaTrimShaderName, hazardGrid.shader.name);

            Assert.AreNotEqual("Standard", ladderLit.shader.name);
            Assert.AreNotEqual("Standard", ladderUnlit.shader.name);
            Assert.AreNotEqual("Standard", barricade.shader.name);
            Assert.AreNotEqual("Standard", hazardWarning.shader.name);
            Assert.AreNotEqual("Standard", hazardGrid.shader.name);

            Assert.AreSame(textures.LadderRungGripTexture, ladderLit.GetTexture(TacticalShaderIds.BaseMap));
            Assert.AreSame(textures.LadderRungGripTexture, ladderUnlit.GetTexture(TacticalShaderIds.BaseMap));
            Assert.AreSame(textures.VaultBarricadeChevronTexture, barricade.GetTexture(TacticalShaderIds.BaseMap));
            Assert.AreSame(textures.HazardStripeTexture, hazardWarning.GetTexture(TacticalShaderIds.BaseMap));
            Assert.AreSame(textures.HazardStripeTexture, hazardWarning.GetTexture(TacticalShaderIds.EmissionMap));
            Assert.IsTrue(hazardWarning.IsKeywordEnabled("_EMISSION"));
            Assert.Greater(hazardGrid.GetFloat(TacticalShaderIds.TrimIntensity), 0f);
        }

        [Test]
        public void Level1SectorLighting_AppliesDistinctMoodAndFogForAllFourSectors()
        {
            GameObject lightGo = Track(new GameObject("TestSectorDirectionalLight"));
            Light dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;

            Level1Sector[] sectors = (Level1Sector[])Enum.GetValues(typeof(Level1Sector));
            Assert.AreEqual(4, sectors.Length);

            var signatures = new HashSet<string>();
            foreach (Level1Sector sector in sectors)
            {
                TacticalArenaLightingHelper.ApplyLevel1SectorLighting(sector, dirLight);

                Assert.IsTrue(RenderSettings.fog, $"Fog should be enabled for sector {sector}.");
                Assert.Greater(RenderSettings.fogDensity, 0f, $"Fog density should be positive for sector {sector}.");
                Assert.Greater(dirLight.intensity, 0f, $"Directional light intensity should be positive for sector {sector}.");

                string signature =
                    $"{RenderSettings.ambientSkyColor.r:F2},{RenderSettings.ambientSkyColor.g:F2},{RenderSettings.ambientSkyColor.b:F2}|" +
                    $"{RenderSettings.fogColor.r:F2},{RenderSettings.fogColor.g:F2},{RenderSettings.fogColor.b:F2}|" +
                    $"{RenderSettings.fogDensity:F4}|{dirLight.intensity:F2}";
                Assert.IsTrue(signatures.Add(signature), $"Sector {sector} should have a distinct lighting signature.");
            }
        }

        [Test]
        public void TeamColorTrimApplier_SwitchesSingleModelBetweenAlphaCobaltAndBravoCrimsonAmber()
        {
            GameObject model = Track(GameObject.CreatePrimitive(PrimitiveType.Capsule));
            Renderer renderer = model.GetComponent<Renderer>();
            Shader litShader = TacticalShaderIds.FindUrpShaderOrFallback(TacticalShaderIds.UrpLitFallbackShaderName);
            Material bodyMat = Track(new Material(litShader) { name = "Slot0_Body" });
            Material trimMat = Track(new Material(litShader) { name = "Slot1_Trim" });
            renderer.sharedMaterials = new[] { bodyMat, trimMat };

            int alphaSlot = TeamColorTrimApplier.ApplyToRenderer(renderer, TeamAffiliation.Alpha, materialSlotIndex: 1);
            Assert.AreEqual(1, alphaSlot);

            var alphaBlock = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(alphaBlock, 1);
            AssertColorApproximately(TeamColorTrimApplier.AlphaCobaltBlue, alphaBlock.GetColor(TacticalShaderIds.TeamAccent));

            int bravoSlot = TeamColorTrimApplier.ApplyToRenderer(renderer, TeamAffiliation.Bravo, materialSlotIndex: 1);
            Assert.AreEqual(1, bravoSlot);

            var bravoBlock = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(bravoBlock, 1);
            AssertColorApproximately(TeamColorTrimApplier.BravoCrimsonAmber, bravoBlock.GetColor(TacticalShaderIds.TeamAccent));
            Assert.AreNotEqual(
                alphaBlock.GetColor(TacticalShaderIds.TeamAccent),
                bravoBlock.GetColor(TacticalShaderIds.TeamAccent));

            // Shared materials must remain untouched (no material duplication)
            Assert.AreSame(bodyMat, renderer.sharedMaterials[0]);
            Assert.AreSame(trimMat, renderer.sharedMaterials[1]);
        }

        private static void AssertValid256Texture(Texture2D texture)
        {
            Assert.IsNotNull(texture);
            Assert.AreEqual(ProceduralTacticalTextures.DefaultResolution, texture.width);
            Assert.AreEqual(ProceduralTacticalTextures.DefaultResolution, texture.height);
        }

        private static void AssertHasContrast(Texture2D texture, string message)
        {
            Color32[] pixels = texture.GetPixels32();
            Color32 first = pixels[0];
            bool hasContrast = false;
            for (int i = 1; i < pixels.Length; i++)
            {
                if (Mathf.Abs(pixels[i].r - first.r) > 20 ||
                    Mathf.Abs(pixels[i].g - first.g) > 20 ||
                    Mathf.Abs(pixels[i].b - first.b) > 20)
                {
                    hasContrast = true;
                    break;
                }
            }

            Assert.IsTrue(hasContrast, message);
        }

        private static void AssertColorApproximately(Color expected, Color actual)
        {
            const float tolerance = 0.001f;
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(tolerance));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(tolerance));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(tolerance));
            Assert.That(actual.a, Is.EqualTo(expected.a).Within(tolerance));
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            m_CreatedObjects.Add(obj);
            return obj;
        }
    }
}
