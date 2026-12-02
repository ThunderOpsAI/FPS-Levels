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

                // Ensure generated textures contain meaningful variation rather than solid blank pixels
                Color32[] hexPixels = textures.HexGridTexture.GetPixels32();
                Color32 firstHex = hexPixels[0];
                bool hasHexContrast = false;
                for (int i = 1; i < hexPixels.Length; i++)
                {
                    if (Mathf.Abs(hexPixels[i].r - firstHex.r) > 20)
                    {
                        hasHexContrast = true;
                        break;
                    }
                }

                Assert.IsTrue(hasHexContrast, "HexGridTexture should have visible hex grid contrast.");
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
