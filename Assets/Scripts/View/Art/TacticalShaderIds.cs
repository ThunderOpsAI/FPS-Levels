using UnityEngine;

namespace VanguardBreach.View.Art
{
    /// <summary>
    /// Cached shader property IDs and safe URP shader lookup utilities.
    /// Never falls back to legacy built-in Standard shaders.
    /// </summary>
    public static class TacticalShaderIds
    {
        public const string WeaponSurfaceShaderName = "VanguardBreach/URP/WeaponSurface";
        public const string HoloBarrierShaderName = "VanguardBreach/URP/HoloBarrier";
        public const string SilhouetteHighlightShaderName = "VanguardBreach/URP/SilhouetteHighlight";
        public const string ArenaTrimShaderName = "VanguardBreach/URP/ArenaTrim";
        public const string UrpLitFallbackShaderName = "Universal Render Pipeline/Lit";
        public const string UrpUnlitFallbackShaderName = "Universal Render Pipeline/Unlit";

        // Common / Weapon Surface Properties
        public static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        public static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public static readonly int Metallic = Shader.PropertyToID("_Metallic");
        public static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        public static readonly int BumpMap = Shader.PropertyToID("_BumpMap");
        public static readonly int BumpScale = Shader.PropertyToID("_BumpScale");
        public static readonly int CamoMap = Shader.PropertyToID("_CamoMap");
        public static readonly int AccentColor = Shader.PropertyToID("_AccentColor");
        public static readonly int AccentIntensity = Shader.PropertyToID("_AccentIntensity");
        public static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");
        public static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        public static readonly int HeatRatio = Shader.PropertyToID("_HeatRatio");
        public static readonly int FrostAmount = Shader.PropertyToID("_FrostAmount");
        public static readonly int BurnAmount = Shader.PropertyToID("_BurnAmount");

        // Holo Barrier Properties
        public static readonly int HexMap = Shader.PropertyToID("_HexMap");
        public static readonly int HexScale = Shader.PropertyToID("_HexScale");
        public static readonly int TeamColor = Shader.PropertyToID("_TeamColor");
        public static readonly int FresnelPower = Shader.PropertyToID("_FresnelPower");
        public static readonly int BaseAlpha = Shader.PropertyToID("_BaseAlpha");
        public static readonly int HitPulse = Shader.PropertyToID("_HitPulse");
        public static readonly int HitOrigin = Shader.PropertyToID("_HitOrigin");
        public static readonly int PulseSpeed = Shader.PropertyToID("_PulseSpeed");

        // Silhouette & Sonar Properties
        public static readonly int TeamAccent = Shader.PropertyToID("_TeamAccent");
        public static readonly int RimPower = Shader.PropertyToID("_RimPower");
        public static readonly int RimIntensity = Shader.PropertyToID("_RimIntensity");
        public static readonly int SonarReveal = Shader.PropertyToID("_SonarReveal");
        public static readonly int SonarOrigin = Shader.PropertyToID("_SonarOrigin");
        public static readonly int SonarScanFrequency = Shader.PropertyToID("_SonarScanFrequency");

        // Arena Trim Properties
        public static readonly int GridColor = Shader.PropertyToID("_GridColor");
        public static readonly int TrimIntensity = Shader.PropertyToID("_TrimIntensity");
        public static readonly int GridScale = Shader.PropertyToID("_GridScale");

        // Shared URP Lit / Environment Surface Properties
        public static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");
        public static readonly int MetallicGlossMap = Shader.PropertyToID("_MetallicGlossMap");
        public static readonly int OcclusionMap = Shader.PropertyToID("_OcclusionMap");
        public static readonly int OcclusionStrength = Shader.PropertyToID("_OcclusionStrength");
        public static readonly int SpecColor = Shader.PropertyToID("_SpecColor");
        public static readonly int SmoothnessTextureChannel = Shader.PropertyToID("_SmoothnessTextureChannel");
        public static readonly int Cutoff = Shader.PropertyToID("_Cutoff");
        public static readonly int Surface = Shader.PropertyToID("_Surface");
        public static readonly int Blend = Shader.PropertyToID("_Blend");
        public static readonly int Cull = Shader.PropertyToID("_Cull");
        public static readonly int ZWrite = Shader.PropertyToID("_ZWrite");
        public static readonly int EnvironmentReflections = Shader.PropertyToID("_EnvironmentReflections");
        public static readonly int ReceiveShadows = Shader.PropertyToID("_ReceiveShadows");
        public static readonly int FogColor = Shader.PropertyToID("_FogColor");
        public static readonly int FogDensity = Shader.PropertyToID("_FogDensity");

        public static Shader FindWeaponSurfaceShader()
        {
            return FindUrpShaderOrFallback(WeaponSurfaceShaderName, useUnlitFallback: false);
        }

        public static Shader FindHoloBarrierShader()
        {
            return FindUrpShaderOrFallback(HoloBarrierShaderName, useUnlitFallback: true);
        }

        public static Shader FindSilhouetteHighlightShader()
        {
            return FindUrpShaderOrFallback(SilhouetteHighlightShaderName, useUnlitFallback: false);
        }

        public static Shader FindArenaTrimShader()
        {
            return FindUrpShaderOrFallback(ArenaTrimShaderName, useUnlitFallback: false);
        }

        public static Shader FindUrpLitShader()
        {
            return FindUrpShaderOrFallback(UrpLitFallbackShaderName, useUnlitFallback: false);
        }

        public static Shader FindUrpUnlitShader()
        {
            return FindUrpShaderOrFallback(UrpUnlitFallbackShaderName, useUnlitFallback: true);
        }

        public static Shader FindUrpShaderOrFallback(string primaryShaderName, bool useUnlitFallback = false)
        {
            if (!string.IsNullOrEmpty(primaryShaderName))
            {
                Shader primary = Shader.Find(primaryShaderName);
                if (IsValidShader(primary))
                {
                    return primary;
                }
            }

            string fallbackName = useUnlitFallback ? UrpUnlitFallbackShaderName : UrpLitFallbackShaderName;
            Shader fallback = Shader.Find(fallbackName);
            if (IsValidShader(fallback))
            {
                return fallback;
            }

            return Shader.Find(UrpLitFallbackShaderName);
        }

        public static bool IsValidShader(Shader shader)
        {
            return shader != null && shader.name != "Hidden/InternalErrorShader";
        }
    }
}
