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
        public static readonly Color NeutralTrimColor = new Color(0.75f, 0.80f, 0.86f, 1.0f);
        public static readonly Color HazardEmissiveAmber = new Color(1.0f, 0.42f, 0.08f, 1.0f);
        public static readonly Color LaserGridHazardColor = new Color(1.0f, 0.22f, 0.14f, 1.0f);
        private static readonly int PulseSpeedProp = Shader.PropertyToID("_PulseSpeed");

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
            material.SetFloat(PulseSpeedProp, Mathf.Max(0.1f, pulseSpeed));
            return material;
        }

        public static SectorLightingPreset GetLevel1SectorPreset(Level1Sector sector)
        {
            switch (sector)
            {
                case Level1Sector.EntryTrench:
                    return new SectorLightingPreset(
                        Level1Sector.EntryTrench,
                        ambientSkyColor: new Color(0.38f, 0.46f, 0.58f, 1.0f),
                        ambientEquatorColor: new Color(0.26f, 0.30f, 0.36f, 1.0f),
                        ambientGroundColor: new Color(0.14f, 0.16f, 0.20f, 1.0f),
                        fogColor: new Color(0.12f, 0.16f, 0.22f, 1.0f),
                        fogDensity: 0.0045f,
                        directionalLightColor: new Color(0.95f, 0.97f, 1.0f, 1.0f),
                        directionalLightIntensity: 1.65f);

                case Level1Sector.CargoYard:
                    return new SectorLightingPreset(
                        Level1Sector.CargoYard,
                        ambientSkyColor: new Color(0.28f, 0.27f, 0.24f, 1.0f),
                        ambientEquatorColor: new Color(0.22f, 0.18f, 0.14f, 1.0f),
                        ambientGroundColor: new Color(0.11f, 0.10f, 0.09f, 1.0f),
                        fogColor: new Color(0.16f, 0.14f, 0.12f, 1.0f),
                        fogDensity: 0.0045f,
                        directionalLightColor: new Color(1.0f, 0.90f, 0.78f, 1.0f),
                        directionalLightIntensity: 1.35f);

                case Level1Sector.ClimbTower:
                    return new SectorLightingPreset(
                        Level1Sector.ClimbTower,
                        ambientSkyColor: new Color(0.24f, 0.34f, 0.48f, 1.0f),
                        ambientEquatorColor: new Color(0.18f, 0.24f, 0.34f, 1.0f),
                        ambientGroundColor: new Color(0.10f, 0.13f, 0.19f, 1.0f),
                        fogColor: new Color(0.10f, 0.16f, 0.24f, 1.0f),
                        fogDensity: 0.0052f,
                        directionalLightColor: new Color(0.84f, 0.93f, 1.0f, 1.0f),
                        directionalLightIntensity: 1.50f);

                case Level1Sector.ConduitBridge:
                    return new SectorLightingPreset(
                        Level1Sector.ConduitBridge,
                        ambientSkyColor: new Color(0.18f, 0.28f, 0.42f, 1.0f),
                        ambientEquatorColor: new Color(0.14f, 0.22f, 0.32f, 1.0f),
                        ambientGroundColor: new Color(0.07f, 0.10f, 0.16f, 1.0f),
                        fogColor: new Color(0.08f, 0.14f, 0.22f, 1.0f),
                        fogDensity: 0.0068f,
                        directionalLightColor: new Color(0.76f, 0.90f, 1.0f, 1.0f),
                        directionalLightIntensity: 1.28f);

                case Level1Sector.ReactorConduit:
                    return new SectorLightingPreset(
                        Level1Sector.ReactorConduit,
                        ambientSkyColor: new Color(0.10f, 0.26f, 0.32f, 1.0f),
                        ambientEquatorColor: new Color(0.08f, 0.19f, 0.24f, 1.0f),
                        ambientGroundColor: new Color(0.05f, 0.09f, 0.12f, 1.0f),
                        fogColor: new Color(0.06f, 0.15f, 0.19f, 1.0f),
                        fogDensity: 0.0085f,
                        directionalLightColor: new Color(0.74f, 0.96f, 1.0f, 1.0f),
                        directionalLightIntensity: 1.05f);

                case Level1Sector.OutdoorCourtyard:
                    return new SectorLightingPreset(
                        Level1Sector.OutdoorCourtyard,
                        ambientSkyColor: new Color(0.54f, 0.68f, 0.85f, 1.0f),
                        ambientEquatorColor: new Color(0.36f, 0.42f, 0.48f, 1.0f),
                        ambientGroundColor: new Color(0.18f, 0.19f, 0.21f, 1.0f),
                        fogColor: new Color(0.42f, 0.54f, 0.68f, 1.0f),
                        fogDensity: 0.0018f,
                        directionalLightColor: new Color(1.0f, 0.97f, 0.90f, 1.0f),
                        directionalLightIntensity: 1.75f);

                case Level1Sector.ExtractionOverlook:
                default:
                    return new SectorLightingPreset(
                        Level1Sector.ExtractionOverlook,
                        ambientSkyColor: new Color(0.30f, 0.36f, 0.46f, 1.0f),
                        ambientEquatorColor: new Color(0.22f, 0.24f, 0.29f, 1.0f),
                        ambientGroundColor: new Color(0.12f, 0.12f, 0.15f, 1.0f),
                        fogColor: new Color(0.15f, 0.18f, 0.25f, 1.0f),
                        fogDensity: 0.0032f,
                        directionalLightColor: new Color(1.0f, 0.95f, 0.86f, 1.0f),
                        directionalLightIntensity: 1.45f);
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

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = preset.AmbientSkyColor;
            RenderSettings.ambientEquatorColor = preset.AmbientEquatorColor;
            RenderSettings.ambientGroundColor = preset.AmbientGroundColor;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = preset.FogColor;
            RenderSettings.fogDensity = preset.FogDensity;

            if (directionalLight != null)
            {
                directionalLight.color = preset.DirectionalLightColor;
                directionalLight.intensity = preset.DirectionalLightIntensity;
            }
        }

        public static void ApplyArenaLightingPreset(ArenaLightingPreset preset, Light directionalLight = null)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;

            if (preset == ArenaLightingPreset.NeonFoundry)
            {
                RenderSettings.ambientSkyColor = new Color(0.20f, 0.26f, 0.36f, 1.0f);
                RenderSettings.ambientEquatorColor = new Color(0.14f, 0.16f, 0.22f, 1.0f);
                RenderSettings.ambientGroundColor = new Color(0.08f, 0.09f, 0.12f, 1.0f);
                RenderSettings.fog = true;
                RenderSettings.fogColor = new Color(0.09f, 0.12f, 0.17f, 1.0f);
                RenderSettings.fogDensity = 0.008f;

                if (directionalLight != null)
                {
                    directionalLight.color = new Color(0.95f, 0.96f, 1.0f, 1.0f);
                    directionalLight.intensity = 1.25f;
                }
            }
            else
            {
                RenderSettings.ambientSkyColor = new Color(0.26f, 0.32f, 0.42f, 1.0f);
                RenderSettings.ambientEquatorColor = new Color(0.18f, 0.21f, 0.26f, 1.0f);
                RenderSettings.ambientGroundColor = new Color(0.10f, 0.11f, 0.14f, 1.0f);
                RenderSettings.fog = true;
                RenderSettings.fogColor = new Color(0.13f, 0.16f, 0.22f, 1.0f);
                RenderSettings.fogDensity = 0.005f;

                if (directionalLight != null)
                {
                    directionalLight.color = new Color(1.0f, 0.94f, 0.88f, 1.0f);
                    directionalLight.intensity = 1.4f;
                }
            }
        }
    }
}
