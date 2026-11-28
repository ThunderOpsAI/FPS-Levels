using UnityEngine;
using UnityEngine.Rendering;

namespace VanguardBreach.View.Art
{
    public enum ArenaLightingPreset
    {
        NeonFoundry = 0,
        OrbitalDock = 1
    }

    /// <summary>
    /// Procedural URP material and lighting helper for Vanguard Breach tactical arenas.
    /// Uses custom URP HLSL shaders with URP Lit fallback (never legacy Standard).
    /// </summary>
    public static class TacticalArenaLightingHelper
    {
        public static readonly Color NeutralTrimColor = new Color(0.75f, 0.80f, 0.86f, 1.0f);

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
