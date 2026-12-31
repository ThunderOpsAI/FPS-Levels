using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace VanguardBreach.View.Art
{
    public enum ArenaLightingPreset
    {
        NeonFoundry = 0,
        OrbitalDock = 1
    }

    public enum Level1Sector
    {
        EntryTrench = 0,
        CargoYard = 1,
        ReactorConduit = 2,
        ExtractionOverlook = 3,
        OutdoorCourtyard = 4,
        ClimbTower = 5,
        ConduitBridge = 6
    }

    [Serializable]
    public readonly struct SectorLightingPreset
    {
        public readonly Level1Sector Sector;
        public readonly Color AmbientSkyColor;
        public readonly Color AmbientEquatorColor;
        public readonly Color AmbientGroundColor;
        public readonly Color FogColor;
        public readonly float FogDensity;
        public readonly Color DirectionalLightColor;
        public readonly float DirectionalLightIntensity;

        public SectorLightingPreset(
            Level1Sector sector,
            Color ambientSkyColor,
            Color ambientEquatorColor,
            Color ambientGroundColor,
            Color fogColor,
            float fogDensity,
            Color directionalLightColor,
            float directionalLightIntensity)
        {
            Sector = sector;
            AmbientSkyColor = ambientSkyColor;
            AmbientEquatorColor = ambientEquatorColor;
            AmbientGroundColor = ambientGroundColor;
            FogColor = fogColor;
            FogDensity = fogDensity;
            DirectionalLightColor = directionalLightColor;
            DirectionalLightIntensity = directionalLightIntensity;
        }
    }

    /// <summary>
    /// Procedural URP material and lighting helper for Vanguard Breach tactical arenas.
    /// Uses custom URP HLSL shaders with URP Lit fallback (never legacy Standard).
    /// </summary>
    public static class TacticalArenaLightingHelper
    {
        public const float MinFogDensity = 0.0005f;
        public const float MaxFogDensity = 0.0200f;
        public const float MinDirectionalIntensity = 0.25f;
        public const float MaxDirectionalIntensity = 2.50f;
        public const float MaxShadowStrengthAndroid = 0.85f;
        public const float SafeShadowBiasAndroid = 0.05f;
        public const float SafeShadowNormalBiasAndroid = 0.40f;
        public const float SafeShadowNearPlaneAndroid = 0.20f;

        public static readonly Color NeutralTrimColor = new Color(0.75f, 0.80f, 0.86f, 1.0f);
        public static readonly Color HazardEmissiveAmber = new Color(1.0f, 0.42f, 0.08f, 1.0f);
        public static readonly Color LaserGridHazardColor = new Color(1.0f, 0.22f, 0.14f, 1.0f);

        public static Material CreateArenaTrimMaterial(TeamAffiliation? team = null, float trimIntensity = 1.8f)
        {
            Shader shader = TacticalShaderIds.FindArenaTrimShader();
            var material = new Material(shader)
            {
                name = team.HasValue ? $"Mat_ArenaTrim_{team.Value}" : "Mat_ArenaTrim_Neutral"
            };

            Color trimColor = team.HasValue
                ? (team.Value == TeamAffiliation.Alpha
                    ? WeaponMasteryMaterialBuilder.AlphaCobaltColor
                    : WeaponMasteryMaterialBuilder.BravoCrimsonColor)
                : NeutralTrimColor;

            material.SetColor(TacticalShaderIds.BaseColor, new Color(0.12f, 0.14f, 0.18f, 1.0f));
            material.SetColor(TacticalShaderIds.GridColor, new Color(0.22f, 0.26f, 0.32f, 1.0f));
            material.SetColor(TacticalShaderIds.TeamColor, trimColor);
            material.SetFloat(TacticalShaderIds.TrimIntensity, Mathf.Max(0f, trimIntensity));
            material.SetFloat(TacticalShaderIds.GridScale, 4.0f);
            return material;
        }

        /// <summary>
        /// High-contrast safety-yellow/cyan industrial rung material for climbable ladders and scaffolding.
        /// Compatible with both URP Lit and URP Unlit shaders for mobile 60fps.
        /// </summary>
        public static Material CreateLadderGripMaterial(
            ProceduralTacticalTextures textures = null,
            bool useUnlit = false)
        {
            Shader shader = useUnlit
                ? TacticalShaderIds.FindUrpUnlitShader()
                : TacticalShaderIds.FindUrpLitShader();

            var material = new Material(shader)
            {
                name = useUnlit ? "Mat_Obstacle_LadderGrip_Unlit" : "Mat_Obstacle_LadderGrip"
            };

            material.SetColor(TacticalShaderIds.BaseColor, Color.white);
            if (!useUnlit)
            {
                material.SetFloat(TacticalShaderIds.Metallic, 0.35f);
                material.SetFloat(TacticalShaderIds.Smoothness, 0.55f);
            }

            if (textures != null && !textures.IsDisposed && textures.LadderRungGripTexture != null)
            {
                material.SetTexture(TacticalShaderIds.BaseMap, textures.LadderRungGripTexture);
            }

            return material;
        }

        /// <summary>
        /// Tactical chevron trim + composite/concrete albedo material for mantle/vaultable barricades.
        /// </summary>
        public static Material CreateVaultBarricadeMaterial(
            ProceduralTacticalTextures textures = null,
            Color? tintColor = null)
        {
            Shader shader = TacticalShaderIds.FindUrpLitShader();
            var material = new Material(shader)
            {
                name = "Mat_Obstacle_VaultBarricade"
            };

            material.SetColor(TacticalShaderIds.BaseColor, tintColor ?? Color.white);
            material.SetFloat(TacticalShaderIds.Metallic, 0.12f);
            material.SetFloat(TacticalShaderIds.Smoothness, 0.32f);

            if (textures != null && !textures.IsDisposed && textures.VaultBarricadeChevronTexture != null)
            {
                material.SetTexture(TacticalShaderIds.BaseMap, textures.VaultBarricadeChevronTexture);
            }

            return material;
        }

        /// <summary>
        /// URP Lit emissive hazard stripe material for electrified floors and warning trim.
        /// </summary>
        public static Material CreateHazardWarningMaterial(
            ProceduralTacticalTextures textures = null,
            float emissionIntensity = 1.6f,
            Color? emissionTint = null)
        {
            Shader shader = TacticalShaderIds.FindUrpLitShader();
            var material = new Material(shader)
            {
                name = "Mat_Obstacle_HazardWarning"
            };

            material.SetColor(TacticalShaderIds.BaseColor, Color.white);
            material.SetFloat(TacticalShaderIds.Metallic, 0.25f);
            material.SetFloat(TacticalShaderIds.Smoothness, 0.62f);

            Color emissive = (emissionTint ?? HazardEmissiveAmber) * Mathf.Max(0f, emissionIntensity);
            material.EnableKeyword("_EMISSION");
            material.SetColor(TacticalShaderIds.EmissionColor, emissive);

            if (textures != null && !textures.IsDisposed && textures.HazardStripeTexture != null)
            {
                material.SetTexture(TacticalShaderIds.BaseMap, textures.HazardStripeTexture);
                material.SetTexture(TacticalShaderIds.EmissionMap, textures.HazardStripeTexture);
            }

            return material;
        }

        /// <summary>
        /// Pulsing URP ArenaTrim material for laser-grid and electrified hazard borders.
        /// </summary>
        public static Material CreateHazardLaserGridTrimMaterial(
            float pulseSpeed = 3.2f,
            float trimIntensity = 2.6f,
            Color? hazardColor = null)
        {
            Shader shader = TacticalShaderIds.FindArenaTrimShader();
            var material = new Material(shader)
            {
                name = "Mat_Obstacle_HazardLaserGridTrim"
            };

            material.SetColor(TacticalShaderIds.BaseColor, new Color(0.08f, 0.06f, 0.07f, 1.0f));
            material.SetColor(TacticalShaderIds.GridColor, new Color(0.28f, 0.10f, 0.08f, 1.0f));
            material.SetColor(TacticalShaderIds.TeamColor, hazardColor ?? LaserGridHazardColor);
            material.SetFloat(TacticalShaderIds.TrimIntensity, Mathf.Max(0f, trimIntensity));
            material.SetFloat(TacticalShaderIds.GridScale, 6.0f);
            material.SetFloat(TacticalShaderIds.PulseSpeed, Mathf.Max(0.1f, pulseSpeed));
            return material;
        }

        public static float ClampFogDensity(float density)
        {
            if (float.IsNaN(density) || float.IsInfinity(density))
            {
                return MinFogDensity;
            }

            return Mathf.Clamp(density, MinFogDensity, MaxFogDensity);
        }

        public static float ClampDirectionalIntensity(float intensity)
        {
            if (float.IsNaN(intensity) || float.IsInfinity(intensity))
            {
                return MinDirectionalIntensity;
            }

            return Mathf.Clamp(intensity, MinDirectionalIntensity, MaxDirectionalIntensity);
        }

        public static SectorLightingPreset InterpolatePresets(
            in SectorLightingPreset a,
            in SectorLightingPreset b,
            float t)
        {
            float clamped = float.IsNaN(t) ? 1f : Mathf.Clamp01(t);
            return new SectorLightingPreset(
                clamped >= 0.5f ? b.Sector : a.Sector,
                Color.LerpUnclamped(a.AmbientSkyColor, b.AmbientSkyColor, clamped),
                Color.LerpUnclamped(a.AmbientEquatorColor, b.AmbientEquatorColor, clamped),
                Color.LerpUnclamped(a.AmbientGroundColor, b.AmbientGroundColor, clamped),
                Color.LerpUnclamped(a.FogColor, b.FogColor, clamped),
                ClampFogDensity(Mathf.LerpUnclamped(a.FogDensity, b.FogDensity, clamped)),
                Color.LerpUnclamped(a.DirectionalLightColor, b.DirectionalLightColor, clamped),
                ClampDirectionalIntensity(Mathf.LerpUnclamped(a.DirectionalLightIntensity, b.DirectionalLightIntensity, clamped)));
        }

        /// <summary>
        /// Enforces Android URP 60fps shadow and culling safety on arena lights.
        /// Non-directional bounce/fill lights never cast realtime shadows.
        /// </summary>
        public static void ApplySafeDirectionalLightSettings(Light light, bool allowSoftShadows = false)
        {
            if (light == null)
            {
                return;
            }

            if (light.type != LightType.Directional)
            {
                light.shadows = LightShadows.None;
                return;
            }

            if (light.shadows != LightShadows.None)
            {
                light.shadows = allowSoftShadows ? LightShadows.Soft : LightShadows.Hard;
                light.shadowStrength = Mathf.Clamp(light.shadowStrength, 0f, MaxShadowStrengthAndroid);
                light.shadowBias = SafeShadowBiasAndroid;
                light.shadowNormalBias = SafeShadowNormalBiasAndroid;
                light.shadowNearPlane = SafeShadowNearPlaneAndroid;
            }
        }

        public static void ApplySafeAmbientAndFog(in SectorLightingPreset preset)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = preset.AmbientSkyColor;
            RenderSettings.ambientEquatorColor = preset.AmbientEquatorColor;
            RenderSettings.ambientGroundColor = preset.AmbientGroundColor;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = preset.FogColor;
            RenderSettings.fogDensity = ClampFogDensity(preset.FogDensity);
        }

        public static SectorLightingPreset GetLevel1SectorPreset(Level1Sector sector)
        {
            switch (sector)
            {
                case Level1Sector.EntryTrench:
                    return new SectorLightingPreset(
                        Level1Sector.EntryTrench,
                        ambientSkyColor: new Color(0.42f, 0.51f, 0.64f, 1.0f),
                        ambientEquatorColor: new Color(0.24f, 0.29f, 0.36f, 1.0f),
                        ambientGroundColor: new Color(0.11f, 0.13f, 0.17f, 1.0f),
                        fogColor: new Color(0.11f, 0.15f, 0.22f, 1.0f),
                        fogDensity: 0.0042f,
                        directionalLightColor: new Color(0.96f, 0.98f, 1.0f, 1.0f),
                        directionalLightIntensity: 1.75f);

                case Level1Sector.CargoYard:
                    return new SectorLightingPreset(
                        Level1Sector.CargoYard,
                        ambientSkyColor: new Color(0.32f, 0.31f, 0.28f, 1.0f),
                        ambientEquatorColor: new Color(0.22f, 0.17f, 0.13f, 1.0f),
                        ambientGroundColor: new Color(0.09f, 0.08f, 0.07f, 1.0f),
                        fogColor: new Color(0.15f, 0.13f, 0.11f, 1.0f),
                        fogDensity: 0.0044f,
                        directionalLightColor: new Color(1.0f, 0.87f, 0.72f, 1.0f),
                        directionalLightIntensity: 1.50f);

                case Level1Sector.ClimbTower:
                    return new SectorLightingPreset(
                        Level1Sector.ClimbTower,
                        ambientSkyColor: new Color(0.28f, 0.40f, 0.56f, 1.0f),
                        ambientEquatorColor: new Color(0.17f, 0.24f, 0.34f, 1.0f),
                        ambientGroundColor: new Color(0.08f, 0.11f, 0.16f, 1.0f),
                        fogColor: new Color(0.09f, 0.15f, 0.24f, 1.0f),
                        fogDensity: 0.0048f,
                        directionalLightColor: new Color(0.84f, 0.94f, 1.0f, 1.0f),
                        directionalLightIntensity: 1.62f);

                case Level1Sector.ConduitBridge:
                    return new SectorLightingPreset(
                        Level1Sector.ConduitBridge,
                        ambientSkyColor: new Color(0.21f, 0.33f, 0.49f, 1.0f),
                        ambientEquatorColor: new Color(0.13f, 0.21f, 0.31f, 1.0f),
                        ambientGroundColor: new Color(0.06f, 0.09f, 0.14f, 1.0f),
                        fogColor: new Color(0.07f, 0.13f, 0.21f, 1.0f),
                        fogDensity: 0.0062f,
                        directionalLightColor: new Color(0.76f, 0.91f, 1.0f, 1.0f),
                        directionalLightIntensity: 1.38f);

                case Level1Sector.ReactorConduit:
                    return new SectorLightingPreset(
                        Level1Sector.ReactorConduit,
                        ambientSkyColor: new Color(0.12f, 0.31f, 0.38f, 1.0f),
                        ambientEquatorColor: new Color(0.08f, 0.19f, 0.24f, 1.0f),
                        ambientGroundColor: new Color(0.04f, 0.08f, 0.11f, 1.0f),
                        fogColor: new Color(0.05f, 0.14f, 0.19f, 1.0f),
                        fogDensity: 0.0078f,
                        directionalLightColor: new Color(0.72f, 0.97f, 1.0f, 1.0f),
                        directionalLightIntensity: 1.18f);

                case Level1Sector.OutdoorCourtyard:
                    return new SectorLightingPreset(
                        Level1Sector.OutdoorCourtyard,
                        ambientSkyColor: new Color(0.56f, 0.71f, 0.89f, 1.0f),
                        ambientEquatorColor: new Color(0.34f, 0.41f, 0.48f, 1.0f),
                        ambientGroundColor: new Color(0.15f, 0.16f, 0.19f, 1.0f),
                        fogColor: new Color(0.40f, 0.53f, 0.68f, 1.0f),
                        fogDensity: 0.0018f,
                        directionalLightColor: new Color(1.0f, 0.97f, 0.90f, 1.0f),
                        directionalLightIntensity: 1.85f);

                case Level1Sector.ExtractionOverlook:
                default:
                    return new SectorLightingPreset(
                        Level1Sector.ExtractionOverlook,
                        ambientSkyColor: new Color(0.34f, 0.41f, 0.53f, 1.0f),
                        ambientEquatorColor: new Color(0.21f, 0.23f, 0.29f, 1.0f),
                        ambientGroundColor: new Color(0.09f, 0.10f, 0.13f, 1.0f),
                        fogColor: new Color(0.14f, 0.17f, 0.24f, 1.0f),
                        fogDensity: 0.0030f,
                        directionalLightColor: new Color(1.0f, 0.93f, 0.82f, 1.0f),
                        directionalLightIntensity: 1.58f);
            }
        }

        public static Level1Sector MapStorySectorIndexToLighting(int zeroBasedSectorIndex)
        {
            switch (zeroBasedSectorIndex)
            {
                case 0: return Level1Sector.EntryTrench;
                case 1: return Level1Sector.CargoYard;
                case 2: return Level1Sector.ClimbTower;
                case 3: return Level1Sector.ConduitBridge;
                case 4: return Level1Sector.ReactorConduit;
                default: return Level1Sector.ExtractionOverlook;
            }
        }

        public static void ApplyLevel1SectorLighting(Level1Sector sector, Light directionalLight = null)
        {
            SectorLightingPreset preset = GetLevel1SectorPreset(sector);
            ApplySafeAmbientAndFog(in preset);

            if (directionalLight != null)
            {
                directionalLight.color = preset.DirectionalLightColor;
                directionalLight.intensity = ClampDirectionalIntensity(preset.DirectionalLightIntensity);
                ApplySafeDirectionalLightSettings(directionalLight);
            }
        }

        public static void ApplyArenaLightingPreset(ArenaLightingPreset preset, Light directionalLight = null)
        {
            SectorLightingPreset resolved;
            if (preset == ArenaLightingPreset.NeonFoundry)
            {
                resolved = new SectorLightingPreset(
                    Level1Sector.ConduitBridge,
                    ambientSkyColor: new Color(0.24f, 0.31f, 0.43f, 1.0f),
                    ambientEquatorColor: new Color(0.14f, 0.17f, 0.23f, 1.0f),
                    ambientGroundColor: new Color(0.06f, 0.07f, 0.10f, 1.0f),
                    fogColor: new Color(0.08f, 0.11f, 0.16f, 1.0f),
                    fogDensity: 0.0072f,
                    directionalLightColor: new Color(0.95f, 0.97f, 1.0f, 1.0f),
                    directionalLightIntensity: 1.38f);
            }
            else
            {
                resolved = new SectorLightingPreset(
                    Level1Sector.ExtractionOverlook,
                    ambientSkyColor: new Color(0.30f, 0.37f, 0.49f, 1.0f),
                    ambientEquatorColor: new Color(0.18f, 0.22f, 0.27f, 1.0f),
                    ambientGroundColor: new Color(0.08f, 0.09f, 0.12f, 1.0f),
                    fogColor: new Color(0.12f, 0.15f, 0.21f, 1.0f),
                    fogDensity: 0.0046f,
                    directionalLightColor: new Color(1.0f, 0.93f, 0.85f, 1.0f),
                    directionalLightIntensity: 1.52f);
            }

            ApplySafeAmbientAndFog(in resolved);

            if (directionalLight != null)
            {
                directionalLight.color = resolved.DirectionalLightColor;
                directionalLight.intensity = ClampDirectionalIntensity(resolved.DirectionalLightIntensity);
                ApplySafeDirectionalLightSettings(directionalLight);
            }
        }
    }
}
