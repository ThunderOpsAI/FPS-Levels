using System;
using System.Collections.Generic;
using UnityEngine;

namespace VanguardBreach.View.Art
{
    public enum MasterySkinTier
    {
        CarbonMatte = 0,
        CobaltCircuit = 1,
        GodfallGold = 2
    }

    public enum TeamAffiliation
    {
        Alpha = 0,
        Bravo = 1
    }

    [Serializable]
    public readonly struct OperatorVisualPreset
    {
        public readonly string OperatorId;
        public readonly Color BaseChassisColor;
        public readonly Color AccentColor;
        public readonly float Metallic;
        public readonly float Smoothness;

        public OperatorVisualPreset(
            string operatorId,
            Color baseChassisColor,
            Color accentColor,
            float metallic,
            float smoothness)
        {
            OperatorId = operatorId;
            BaseChassisColor = baseChassisColor;
            AccentColor = accentColor;
            Metallic = metallic;
            Smoothness = smoothness;
        }
    }

    /// <summary>
    /// Builds URP Material presets and MaterialPropertyBlocks for the 4 Vanguard Breach Operators,
    /// Alpha/Bravo team accents, Aegis HoloBarriers, and 3 Weapon Mastery Skin tiers.
    /// </summary>
    public static class WeaponMasteryMaterialBuilder
    {
        public const string VanguardId = "op_vanguard";
        public const string PhantomId = "op_phantom";
        public const string AegisId = "op_aegis";
        public const string PulseId = "op_pulse";
        public const string MarksmanId = "op_marksman";
        public const string BreacherId = "op_breacher";
        public const string InfiltratorId = "op_infiltrator";
        public const string ArcticId = "op_arctic";
        public const string MercenaryId = "op_mercenary";
        public const string CommanderId = "op_commander";

        public static readonly string[] AllOperatorIds =
        {
            VanguardId,
            PhantomId,
            AegisId,
            PulseId,
            MarksmanId,
            BreacherId,
            InfiltratorId,
            ArcticId,
            MercenaryId,
            CommanderId
        };

        public static readonly Color AlphaCobaltColor = new Color(0.176f, 0.612f, 0.859f, 1.0f);  // #2D9CDB
        public static readonly Color BravoCrimsonColor = new Color(0.902f, 0.251f, 0.224f, 1.0f); // #E64039 (Crimson Amber)

        private static readonly Dictionary<string, OperatorVisualPreset> OperatorPresets =
            new Dictionary<string, OperatorVisualPreset>(StringComparer.OrdinalIgnoreCase)
            {
                {
                    VanguardId,
                    new OperatorVisualPreset(
                        VanguardId,
                        new Color(0.19f, 0.22f, 0.27f, 1.0f),
                        new Color(0.176f, 0.612f, 0.859f, 1.0f),
                        metallic: 0.78f,
                        smoothness: 0.58f)
                },
                {
                    PhantomId,
                    new OperatorVisualPreset(
                        PhantomId,
                        new Color(0.11f, 0.12f, 0.16f, 1.0f),
                        new Color(0.56f, 0.31f, 0.92f, 1.0f),
                        metallic: 0.65f,
                        smoothness: 0.72f)
                },
                {
                    AegisId,
                    new OperatorVisualPreset(
                        AegisId,
                        new Color(0.27f, 0.28f, 0.25f, 1.0f),
                        new Color(0.95f, 0.62f, 0.14f, 1.0f),
                        metallic: 0.88f,
                        smoothness: 0.44f)
                },
                {
                    PulseId,
                    new OperatorVisualPreset(
                        PulseId,
                        new Color(0.82f, 0.85f, 0.88f, 1.0f),
                        new Color(0.15f, 0.84f, 0.67f, 1.0f),
                        metallic: 0.45f,
                        smoothness: 0.68f)
                },
                {
                    MarksmanId,
                    new OperatorVisualPreset(
                        MarksmanId,
                        new Color(0.21f, 0.27f, 0.22f, 1.0f),
                        new Color(0.22f, 0.74f, 0.97f, 1.0f),
                        metallic: 0.54f,
                        smoothness: 0.48f)
                },
                {
                    BreacherId,
                    new OperatorVisualPreset(
                        BreacherId,
                        new Color(0.32f, 0.21f, 0.17f, 1.0f),
                        new Color(0.98f, 0.45f, 0.09f, 1.0f),
                        metallic: 0.82f,
                        smoothness: 0.39f)
                },
                {
                    InfiltratorId,
                    new OperatorVisualPreset(
                        InfiltratorId,
                        new Color(0.08f, 0.15f, 0.19f, 1.0f),
                        new Color(0.02f, 0.71f, 0.83f, 1.0f),
                        metallic: 0.71f,
                        smoothness: 0.79f)
                },
                {
                    ArcticId,
                    new OperatorVisualPreset(
                        ArcticId,
                        new Color(0.74f, 0.82f, 0.89f, 1.0f),
                        new Color(0.40f, 0.91f, 0.98f, 1.0f),
                        metallic: 0.38f,
                        smoothness: 0.62f)
                },
                {
                    MercenaryId,
                    new OperatorVisualPreset(
                        MercenaryId,
                        new Color(0.28f, 0.24f, 0.22f, 1.0f),
                        new Color(0.94f, 0.27f, 0.27f, 1.0f),
                        metallic: 0.61f,
                        smoothness: 0.42f)
                },
                {
                    CommanderId,
                    new OperatorVisualPreset(
                        CommanderId,
                        new Color(0.15f, 0.18f, 0.25f, 1.0f),
                        new Color(0.92f, 0.70f, 0.03f, 1.0f),
                        metallic: 0.85f,
                        smoothness: 0.66f)
                }
            };

        public static OperatorVisualPreset GetOperatorPreset(string operatorId)
        {
            if (!string.IsNullOrEmpty(operatorId) && OperatorPresets.TryGetValue(operatorId, out OperatorVisualPreset preset))
            {
                return preset;
            }

            return OperatorPresets[VanguardId];
        }

        public static Color GetTeamAccentColor(TeamAffiliation team)
        {
            return team == TeamAffiliation.Alpha ? AlphaCobaltColor : BravoCrimsonColor;
        }

        public static Material CreateWeaponMaterial(
            string operatorId,
            MasterySkinTier tier,
            TeamAffiliation team = TeamAffiliation.Alpha,
            ProceduralTacticalTextures textures = null)
        {
            Shader shader = TacticalShaderIds.FindWeaponSurfaceShader();
            var material = new Material(shader)
            {
                name = $"Mat_{operatorId}_{tier}_{team}"
            };

            ResolveWeaponTierParameters(
                operatorId,
                tier,
                team,
                out Color baseColor,
                out Color accentColor,
                out float metallic,
                out float smoothness,
                out float accentIntensity);

            material.SetColor(TacticalShaderIds.BaseColor, baseColor);
            material.SetColor(TacticalShaderIds.AccentColor, accentColor);
            material.SetFloat(TacticalShaderIds.Metallic, metallic);
            material.SetFloat(TacticalShaderIds.Smoothness, smoothness);
            material.SetFloat(TacticalShaderIds.AccentIntensity, accentIntensity);
            material.SetFloat(TacticalShaderIds.HeatRatio, 0f);
            material.SetFloat(TacticalShaderIds.FrostAmount, 0f);
            material.SetFloat(TacticalShaderIds.BurnAmount, 0f);

            if (textures != null && !textures.IsDisposed)
            {
                if (textures.BrushedGunmetalNormalMap != null)
                {
                    material.SetTexture(TacticalShaderIds.BumpMap, textures.BrushedGunmetalNormalMap);
                }

                if (textures.CircuitCamoTexture != null)
                {
                    material.SetTexture(TacticalShaderIds.CamoMap, textures.CircuitCamoTexture);
                }
            }

            return material;
        }

        public static void ApplyWeaponPreset(
            MaterialPropertyBlock block,
            string operatorId,
            MasterySkinTier tier,
            TeamAffiliation team = TeamAffiliation.Alpha)
        {
            if (block == null)
            {
                throw new ArgumentNullException(nameof(block));
            }

            ResolveWeaponTierParameters(
                operatorId,
                tier,
                team,
                out Color baseColor,
                out Color accentColor,
                out float metallic,
                out float smoothness,
                out float accentIntensity);

            block.SetColor(TacticalShaderIds.BaseColor, baseColor);
            block.SetColor(TacticalShaderIds.AccentColor, accentColor);
            block.SetFloat(TacticalShaderIds.Metallic, metallic);
            block.SetFloat(TacticalShaderIds.Smoothness, smoothness);
            block.SetFloat(TacticalShaderIds.AccentIntensity, accentIntensity);
        }

        public static void ApplyWeaponStatusEffects(
            MaterialPropertyBlock block,
            float heatRatio,
            float frostAmount,
            float burnAmount)
        {
            if (block == null)
            {
                throw new ArgumentNullException(nameof(block));
            }

            block.SetFloat(TacticalShaderIds.HeatRatio, Mathf.Clamp01(heatRatio));
            block.SetFloat(TacticalShaderIds.FrostAmount, Mathf.Clamp01(frostAmount));
            block.SetFloat(TacticalShaderIds.BurnAmount, Mathf.Clamp01(burnAmount));
        }

        public static Material CreateHoloBarrierMaterial(
            TeamAffiliation team,
            ProceduralTacticalTextures textures = null)
        {
            Shader shader = TacticalShaderIds.FindHoloBarrierShader();
            var material = new Material(shader)
            {
                name = $"Mat_HoloBarrier_{team}"
            };

            material.SetColor(TacticalShaderIds.TeamColor, GetTeamAccentColor(team));
            material.SetFloat(TacticalShaderIds.HexScale, 6.0f);
            material.SetFloat(TacticalShaderIds.FresnelPower, 2.5f);
            material.SetFloat(TacticalShaderIds.BaseAlpha, 0.28f);
            material.SetFloat(TacticalShaderIds.HitPulse, 0.0f);

            if (textures != null && !textures.IsDisposed && textures.HexGridTexture != null)
            {
                material.SetTexture(TacticalShaderIds.HexMap, textures.HexGridTexture);
            }

            return material;
        }

        public static Material CreateOperatorSilhouetteMaterial(
            string operatorId,
            TeamAffiliation team)
        {
            OperatorVisualPreset preset = GetOperatorPreset(operatorId);
            Shader shader = TacticalShaderIds.FindSilhouetteHighlightShader();
            var material = new Material(shader)
            {
                name = $"Mat_Silhouette_{preset.OperatorId}_{team}"
            };

            material.SetColor(TacticalShaderIds.BaseColor, preset.BaseChassisColor);
            material.SetColor(TacticalShaderIds.TeamAccent, GetTeamAccentColor(team));
            material.SetFloat(TacticalShaderIds.RimPower, 3.0f);
            material.SetFloat(TacticalShaderIds.RimIntensity, 1.4f);
            material.SetFloat(TacticalShaderIds.SonarReveal, 0.0f);

            return material;
        }

        public static void ResolveWeaponTierParameters(
            string operatorId,
            MasterySkinTier tier,
            TeamAffiliation team,
            out Color baseColor,
            out Color accentColor,
            out float metallic,
            out float smoothness,
            out float accentIntensity)
        {
            OperatorVisualPreset preset = GetOperatorPreset(operatorId);
            Color teamColor = GetTeamAccentColor(team);

            switch (tier)
            {
                case MasterySkinTier.CarbonMatte:
                    baseColor = Color.Lerp(preset.BaseChassisColor, new Color(0.08f, 0.09f, 0.10f, 1.0f), 0.55f);
                    accentColor = Color.Lerp(preset.AccentColor, teamColor, 0.35f);
                    metallic = Mathf.Clamp01(preset.Metallic * 0.55f);
                    smoothness = Mathf.Clamp01(preset.Smoothness * 0.60f);
                    accentIntensity = 0.65f;
                    break;

                case MasterySkinTier.CobaltCircuit:
                    baseColor = Color.Lerp(preset.BaseChassisColor, new Color(0.10f, 0.24f, 0.42f, 1.0f), 0.50f);
                    accentColor = Color.Lerp(AlphaCobaltColor, preset.AccentColor, 0.30f);
                    metallic = Mathf.Clamp01(Mathf.Max(preset.Metallic, 0.72f));
                    smoothness = Mathf.Clamp01(Mathf.Max(preset.Smoothness, 0.68f));
                    accentIntensity = 1.65f;
                    break;

                case MasterySkinTier.GodfallGold:
                    Color godfallGold = new Color(0.92f, 0.72f, 0.22f, 1.0f);
                    baseColor = Color.Lerp(preset.BaseChassisColor, godfallGold, 0.68f);
                    accentColor = Color.Lerp(new Color(1.0f, 0.86f, 0.42f, 1.0f), preset.AccentColor, 0.25f);
                    metallic = 0.94f;
                    smoothness = 0.86f;
                    accentIntensity = 2.25f;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(tier), tier, null);
            }
        }
    }
}
