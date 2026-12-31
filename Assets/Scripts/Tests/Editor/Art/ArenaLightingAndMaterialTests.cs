using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using VanguardBreach.View.Art;

namespace VanguardBreach.Tests.Editor.Art
{
    public sealed class ArenaLightingAndMaterialTests
    {
        private AmbientMode _prevAmbientMode;
        private Color _prevAmbientSky;
        private Color _prevAmbientEquator;
        private Color _prevAmbientGround;
        private bool _prevFog;
        private FogMode _prevFogMode;
        private Color _prevFogColor;
        private float _prevFogDensity;

        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();
        private readonly List<ProceduralTacticalTextures> _createdTextureSets = new List<ProceduralTacticalTextures>();

        [SetUp]
        public void SetUp()
        {
            _prevAmbientMode = RenderSettings.ambientMode;
            _prevAmbientSky = RenderSettings.ambientSkyColor;
            _prevAmbientEquator = RenderSettings.ambientEquatorColor;
            _prevAmbientGround = RenderSettings.ambientGroundColor;
            _prevFog = RenderSettings.fog;
            _prevFogMode = RenderSettings.fogMode;
            _prevFogColor = RenderSettings.fogColor;
            _prevFogDensity = RenderSettings.fogDensity;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdTextureSets.Count - 1; i >= 0; i--)
            {
                _createdTextureSets[i]?.Dispose();
            }
            _createdTextureSets.Clear();

            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            RenderSettings.ambientMode = _prevAmbientMode;
            RenderSettings.ambientSkyColor = _prevAmbientSky;
            RenderSettings.ambientEquatorColor = _prevAmbientEquator;
            RenderSettings.ambientGroundColor = _prevAmbientGround;
            RenderSettings.fog = _prevFog;
            RenderSettings.fogMode = _prevFogMode;
            RenderSettings.fogColor = _prevFogColor;
            RenderSettings.fogDensity = _prevFogDensity;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null)
            {
                _createdObjects.Add(obj);
            }
            return obj;
        }

        private ProceduralTacticalTextures Track(ProceduralTacticalTextures set)
        {
            if (set != null)
            {
                _createdTextureSets.Add(set);
            }
            return set;
        }

        [Test]
        public void TacticalShaderIds_AllCachedIdsAreNonZeroAndUnique()
        {
            int[] ids =
            {
                TacticalShaderIds.BaseMap,
                TacticalShaderIds.BaseColor,
                TacticalShaderIds.Metallic,
                TacticalShaderIds.Smoothness,
                TacticalShaderIds.BumpMap,
                TacticalShaderIds.BumpScale,
                TacticalShaderIds.CamoMap,
                TacticalShaderIds.AccentColor,
                TacticalShaderIds.AccentIntensity,
                TacticalShaderIds.EmissionMap,
                TacticalShaderIds.EmissionColor,
                TacticalShaderIds.HeatRatio,
                TacticalShaderIds.FrostAmount,
                TacticalShaderIds.BurnAmount,
                TacticalShaderIds.HexMap,
                TacticalShaderIds.HexScale,
                TacticalShaderIds.TeamColor,
                TacticalShaderIds.FresnelPower,
                TacticalShaderIds.BaseAlpha,
                TacticalShaderIds.HitPulse,
                TacticalShaderIds.HitOrigin,
                TacticalShaderIds.PulseSpeed,
                TacticalShaderIds.TeamAccent,
                TacticalShaderIds.RimPower,
                TacticalShaderIds.RimIntensity,
                TacticalShaderIds.SonarReveal,
                TacticalShaderIds.SonarOrigin,
                TacticalShaderIds.SonarScanFrequency,
                TacticalShaderIds.GridColor,
                TacticalShaderIds.TrimIntensity,
                TacticalShaderIds.GridScale,
                TacticalShaderIds.BaseMapST,
                TacticalShaderIds.MetallicGlossMap,
                TacticalShaderIds.OcclusionMap,
                TacticalShaderIds.OcclusionStrength,
                TacticalShaderIds.SpecColor,
                TacticalShaderIds.SmoothnessTextureChannel,
                TacticalShaderIds.Cutoff,
                TacticalShaderIds.Surface,
                TacticalShaderIds.Blend,
                TacticalShaderIds.Cull,
                TacticalShaderIds.ZWrite,
                TacticalShaderIds.EnvironmentReflections,
                TacticalShaderIds.ReceiveShadows,
                TacticalShaderIds.FogColor,
                TacticalShaderIds.FogDensity
            };

            var seen = new HashSet<int>();
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.AreNotEqual(0, ids[i], $"Shader property ID at index {i} should be non-zero.");
                Assert.IsTrue(seen.Add(ids[i]), $"Duplicate shader property ID detected at index {i}: {ids[i]}");
            }
        }

        [Test]
        public void TacticalShaderIds_ShaderNamesAreNonEmptyAndUrpSafe()
        {
            string[] names =
            {
                TacticalShaderIds.WeaponSurfaceShaderName,
                TacticalShaderIds.HoloBarrierShaderName,
                TacticalShaderIds.SilhouetteHighlightShaderName,
                TacticalShaderIds.ArenaTrimShaderName,
                TacticalShaderIds.UrpLitFallbackShaderName,
                TacticalShaderIds.UrpUnlitFallbackShaderName
            };

            foreach (string shaderName in names)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(shaderName));
                Assert.AreNotEqual("Standard", shaderName);
            }
        }

        [Test]
        public void SectorPresets_HaveValidBoundsAndTrilightContrast()
        {
            foreach (Level1Sector sector in Enum.GetValues(typeof(Level1Sector)))
            {
                SectorLightingPreset preset = TacticalArenaLightingHelper.GetLevel1SectorPreset(sector);

                Assert.That(preset.FogDensity, Is.InRange(
                    TacticalArenaLightingHelper.MinFogDensity,
                    TacticalArenaLightingHelper.MaxFogDensity), $"Fog density out of bounds for {sector}.");

                Assert.That(preset.DirectionalLightIntensity, Is.InRange(
                    TacticalArenaLightingHelper.MinDirectionalIntensity,
                    TacticalArenaLightingHelper.MaxDirectionalIntensity), $"Directional intensity out of bounds for {sector}.");

                float skyLum = preset.AmbientSkyColor.grayscale;
                float eqLum = preset.AmbientEquatorColor.grayscale;
                float groundLum = preset.AmbientGroundColor.grayscale;

                Assert.Greater(skyLum, groundLum, $"Expected sky luminance > ground luminance for {sector}.");
                Assert.Greater(skyLum, eqLum, $"Expected sky luminance > equator luminance for {sector}.");
                Assert.Greater(eqLum, groundLum, $"Expected equator luminance > ground luminance for {sector}.");
            }
        }

        [Test]
        public void ClampHelpers_GuardOutOfRangeAndNaN()
        {
            Assert.AreEqual(TacticalArenaLightingHelper.MinFogDensity, TacticalArenaLightingHelper.ClampFogDensity(-1f));
            Assert.AreEqual(TacticalArenaLightingHelper.MaxFogDensity, TacticalArenaLightingHelper.ClampFogDensity(5f));
            Assert.AreEqual(TacticalArenaLightingHelper.MinFogDensity, TacticalArenaLightingHelper.ClampFogDensity(float.NaN));
            Assert.AreEqual(TacticalArenaLightingHelper.MinFogDensity, TacticalArenaLightingHelper.ClampFogDensity(float.PositiveInfinity));

            Assert.AreEqual(TacticalArenaLightingHelper.MinDirectionalIntensity, TacticalArenaLightingHelper.ClampDirectionalIntensity(0f));
            Assert.AreEqual(TacticalArenaLightingHelper.MaxDirectionalIntensity, TacticalArenaLightingHelper.ClampDirectionalIntensity(12f));
            Assert.AreEqual(TacticalArenaLightingHelper.MinDirectionalIntensity, TacticalArenaLightingHelper.ClampDirectionalIntensity(float.NaN));
        }

        [Test]
        public void MapStorySectorIndexToLighting_CoversStoryProgression()
        {
            Assert.AreEqual(Level1Sector.EntryTrench, TacticalArenaLightingHelper.MapStorySectorIndexToLighting(0));
            Assert.AreEqual(Level1Sector.CargoYard, TacticalArenaLightingHelper.MapStorySectorIndexToLighting(1));
            Assert.AreEqual(Level1Sector.ClimbTower, TacticalArenaLightingHelper.MapStorySectorIndexToLighting(2));
            Assert.AreEqual(Level1Sector.ConduitBridge, TacticalArenaLightingHelper.MapStorySectorIndexToLighting(3));
            Assert.AreEqual(Level1Sector.ReactorConduit, TacticalArenaLightingHelper.MapStorySectorIndexToLighting(4));
            Assert.AreEqual(Level1Sector.ExtractionOverlook, TacticalArenaLightingHelper.MapStorySectorIndexToLighting(5));
        }

        [Test]
        public void ApplyLevel1SectorLighting_EnforcesTrilightAndSafeShadows()
        {
            var go = Track(new GameObject("TestKeyLight"));
            var keyLight = go.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = 1.0f;

            TacticalArenaLightingHelper.ApplyLevel1SectorLighting(Level1Sector.ReactorConduit, keyLight);

            Assert.AreEqual(AmbientMode.Trilight, RenderSettings.ambientMode);
            Assert.IsTrue(RenderSettings.fog);
            Assert.AreEqual(FogMode.ExponentialSquared, RenderSettings.fogMode);
            Assert.LessOrEqual(keyLight.shadowStrength, TacticalArenaLightingHelper.MaxShadowStrengthAndroid);
            Assert.AreEqual(TacticalArenaLightingHelper.SafeShadowBiasAndroid, keyLight.shadowBias, 0.0001f);

            var fillGo = Track(new GameObject("TestFillLight"));
            var fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.shadows = LightShadows.Hard;

            TacticalArenaLightingHelper.ApplySafeDirectionalLightSettings(fillLight);
            Assert.AreEqual(LightShadows.None, fillLight.shadows);
        }

        [Test]
        public void AtmosphereTransitioner_EvaluateEase_IsDeterministicAndBounded()
        {
            Assert.AreEqual(0f, Level1AtmosphereTransitioner.EvaluateEase(-2f), 0.0001f);
            Assert.AreEqual(0f, Level1AtmosphereTransitioner.EvaluateEase(0f), 0.0001f);
            Assert.AreEqual(0.5f, Level1AtmosphereTransitioner.EvaluateEase(0.5f), 0.0001f);
            Assert.AreEqual(1f, Level1AtmosphereTransitioner.EvaluateEase(1f), 0.0001f);
            Assert.AreEqual(1f, Level1AtmosphereTransitioner.EvaluateEase(3f), 0.0001f);
            Assert.AreEqual(1f, Level1AtmosphereTransitioner.EvaluateEase(float.NaN), 0.0001f);
            Assert.Less(Level1AtmosphereTransitioner.EvaluateEase(0.25f), Level1AtmosphereTransitioner.EvaluateEase(0.5f));
            Assert.Less(Level1AtmosphereTransitioner.EvaluateEase(0.5f), Level1AtmosphereTransitioner.EvaluateEase(0.75f));
        }

        [Test]
        public void AtmosphereTransitioner_ApplyProgress_InterpolatesEndpointsAndMidpoint()
        {
            var lightGo = Track(new GameObject("TestTransitionLight"));
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;

            var transitionGo = Track(new GameObject("TestAtmosphereTransitioner"));
            var transitioner = transitionGo.AddComponent<Level1AtmosphereTransitioner>();
            transitioner.Initialize(light, Level1Sector.EntryTrench);
            transitioner.BeginDeterministicTransition(Level1Sector.EntryTrench, Level1Sector.ReactorConduit, 1.5f);

            SectorLightingPreset start = TacticalArenaLightingHelper.GetLevel1SectorPreset(Level1Sector.EntryTrench);
            SectorLightingPreset end = TacticalArenaLightingHelper.GetLevel1SectorPreset(Level1Sector.ReactorConduit);

            Assert.IsTrue(transitioner.IsTransitioning);
            Assert.AreEqual(start.FogDensity, RenderSettings.fogDensity, 0.00001f);
            Assert.AreEqual(start.DirectionalLightIntensity, light.intensity, 0.0001f);

            transitioner.ApplyProgress(0.5f);
            Assert.AreEqual(0.5f, transitioner.TransitionProgress, 0.0001f);
            Assert.AreEqual(Mathf.Lerp(start.FogDensity, end.FogDensity, 0.5f), RenderSettings.fogDensity, 0.00001f);
            Assert.AreEqual(Mathf.Lerp(start.DirectionalLightIntensity, end.DirectionalLightIntensity, 0.5f), light.intensity, 0.0001f);
            Assert.AreEqual(Color.Lerp(start.AmbientSkyColor, end.AmbientSkyColor, 0.5f).r, RenderSettings.ambientSkyColor.r, 0.001f);

            transitioner.ApplyProgress(1.0f);
            Assert.IsFalse(transitioner.IsTransitioning);
            Assert.AreEqual(end.FogDensity, RenderSettings.fogDensity, 0.00001f);
            Assert.AreEqual(end.DirectionalLightIntensity, light.intensity, 0.0001f);
        }

        [Test]
        public void AtmosphereTransitioner_ApplyProgress_ClampsOutOfRangeValues()
        {
            var transitionGo = Track(new GameObject("TestTransitionerClamp"));
            var transitioner = transitionGo.AddComponent<Level1AtmosphereTransitioner>();
            transitioner.BeginDeterministicTransition(Level1Sector.CargoYard, Level1Sector.OutdoorCourtyard, 2.0f);

            transitioner.ApplyProgress(-5f);
            Assert.AreEqual(0f, transitioner.TransitionProgress, 0.0001f);
            Assert.IsTrue(transitioner.IsTransitioning);

            transitioner.ApplyProgress(9f);
            Assert.AreEqual(1f, transitioner.TransitionProgress, 0.0001f);
            Assert.IsFalse(transitioner.IsTransitioning);
        }

        [Test]
        public void ProceduralTacticalTextures_DefaultResolutionAndFormatsAreValid()
        {
            ProceduralTacticalTextures set = Track(new ProceduralTacticalTextures(2026));
            Texture2D[] all =
            {
                set.HexGridTexture,
                set.BrushedGunmetalNormalMap,
                set.BrushedGunmetalSmoothnessMap,
                set.CircuitCamoTexture,
                set.LadderRungGripTexture,
                set.VaultBarricadeChevronTexture,
                set.HazardStripeTexture
            };

            foreach (Texture2D tex in all)
            {
                Assert.IsNotNull(tex);
                Assert.AreEqual(ProceduralTacticalTextures.DefaultResolution, tex.width, tex.name);
                Assert.AreEqual(ProceduralTacticalTextures.DefaultResolution, tex.height, tex.name);
                Assert.AreEqual(TextureFormat.RGBA32, tex.format, tex.name);
                Assert.AreEqual(TextureWrapMode.Repeat, tex.wrapMode, tex.name);
                Assert.AreEqual(FilterMode.Bilinear, tex.filterMode, tex.name);
                Assert.Greater(tex.mipmapCount, 1, tex.name);
            }
        }

        [Test]
        public void ProceduralTacticalTextures_GeneratorsClampResolutionBudgets()
        {
            Texture2D smallTex = Track(ProceduralTacticalTextures.GenerateVaultBarricadeChevronTexture(4, 123));
            Texture2D largeTex = Track(ProceduralTacticalTextures.GenerateHazardStripeTexture(4096));

            Assert.AreEqual(ProceduralTacticalTextures.MinResolution, smallTex.width);
            Assert.AreEqual(ProceduralTacticalTextures.MinResolution, smallTex.height);
            Assert.AreEqual(ProceduralTacticalTextures.MaxResolution, largeTex.width);
            Assert.AreEqual(ProceduralTacticalTextures.MaxResolution, largeTex.height);
        }

        [Test]
        public void ProceduralTacticalTextures_IsDeterministicForSameSeed()
        {
            Texture2D texA = Track(ProceduralTacticalTextures.GenerateVaultBarricadeChevronTexture(64, 1337));
            Texture2D texB = Track(ProceduralTacticalTextures.GenerateVaultBarricadeChevronTexture(64, 1337));

            Color32[] pixelsA = texA.GetPixels32();
            Color32[] pixelsB = texB.GetPixels32();
            Assert.AreEqual(pixelsA.Length, pixelsB.Length);
            for (int i = 0; i < pixelsA.Length; i++)
            {
                Assert.AreEqual(pixelsA[i], pixelsB[i], $"Pixel mismatch at index {i}.");
            }
        }

        [Test]
        public void ProceduralTacticalTextures_DisposeClearsReferencesAndIsIdempotent()
        {
            var set = new ProceduralTacticalTextures(99);
            set.Dispose();
            set.Dispose();

            Assert.IsTrue(set.IsDisposed);
            Assert.IsNull(set.HexGridTexture);
            Assert.IsNull(set.BrushedGunmetalNormalMap);
            Assert.IsNull(set.BrushedGunmetalSmoothnessMap);
            Assert.IsNull(set.CircuitCamoTexture);
            Assert.IsNull(set.LadderRungGripTexture);
            Assert.IsNull(set.VaultBarricadeChevronTexture);
            Assert.IsNull(set.HazardStripeTexture);
        }
    }
}
