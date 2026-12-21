using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace VanguardBreach.Editor
{
    /// <summary>
    /// WebGL builds only: strips unused shader passes and keyword combinations.
    /// Keep_URP_Lit in Resources/ + Mat_VanguardArmor otherwise expand URP/Lit's 14 local
    /// shader_feature keywords into 71,000+ GLSL ES 3.0 variants (~1.7 GB unpacked at WebGL boot,
    /// triggering instant _emscripten_resize_heap > 2048 MB OOM right after PhysX init).
    /// </summary>
    public class WebGLShaderVariantStripper : IPreprocessShaders
    {
        private static readonly string[] StrippedGlobalAndMultiCompileKeywords =
        {
            // Baked lightmaps (LIGHTMAP_ON, DIRLIGHTMAP_COMBINED) are preserved for MainScene.unity
            "DYNAMICLIGHTMAP_ON", "LIGHTMAP_SHADOW_MIXING",
            "SHADOWS_SHADOWMASK", "USE_LEGACY_LIGHTMAPS",

            // Forward-only single directional light + per-object lights, no Forward+, layers, cookies, decals, APV, SSAO
            "_FORWARD_PLUS", "_CLUSTER_LIGHT_LOOP", "_LIGHT_LAYERS", "_LIGHT_COOKIES",
            "_ADDITIONAL_LIGHT_SHADOWS", "_ADDITIONAL_LIGHTS_VERTEX",
            "_MAIN_LIGHT_SHADOWS_SCREEN", "_MAIN_LIGHT_SHADOWS_CASCADE",
            "_SHADOWS_SOFT", "_SHADOWS_SOFT_LOW", "_SHADOWS_SOFT_MEDIUM", "_SHADOWS_SOFT_HIGH",
            "_DBUFFER_MRT1", "_DBUFFER_MRT2", "_DBUFFER_MRT3",
            "_REFLECTION_PROBE_BOX_PROJECTION",
            "_REFLECTION_PROBE_ATLAS", "_SCREEN_SPACE_OCCLUSION", "_SCREEN_SPACE_IRRADIANCE",
            "PROBE_VOLUMES_L1", "PROBE_VOLUMES_L2", "PROBE_VOLUMES_OFF",
            // Do NOT strip EVALUATE_SH_MIXED / EVALUATE_SH_VERTEX or _REFLECTION_PROBE_BLENDING here:
            // URP's own ShaderScriptableStripper (order 0) selects the SH mode for WebGL_URP_Asset (m_ShEvalMode=Auto);
            // stripping them at order 100 wipes URP/Lit ForwardLit to 0 variants, making all walls/floors/roofs invisible.
            "DEBUG_DISPLAY", "LOD_FADE_CROSSFADE",

            // Procedural arena uses RenderSettings.fogMode = Linear (ArenaLevelBuilder) and ExponentialSquared (Level 1 sectors)
            "FOG_EXP",

            // No DOTS / XR / Deferred / Native RenderPass on WebGL
            "DOTS_INSTANCING_ON",
            "_GBUFFER_NORMALS_OCT", "_DEFERRED_ON", "_RENDER_PASS_ENABLED",
            "STEREO_INSTANCING_ON", "STEREO_MULTIVIEW_ON", "STEREO_CUBEMAP_RENDER_ON", "UNITY_SINGLE_PASS_STEREO"
        };

        // URP/Lit local shader_feature keywords never used by Mat_VanguardArmor, ArenaLevelBuilder, or TacticalArenaLightingHelper.
        // Stripping these reduces URP/Lit from 2^14 (16,384) material combinations to 2^1 (_EMISSION on/off) = ~32 variants total!
        private static readonly string[] StrippedUrpLitUnusedFeatures =
        {
            "_PARALLAXMAP",
            "_DETAIL_MULX2",
            "_DETAIL_SCALED",
            "_SURFACE_TYPE_TRANSPARENT",
            "_ALPHATEST_ON",
            "_ALPHAPREMULTIPLY_ON",
            "_ALPHAMODULATE_ON",
            "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A",
            "_OCCLUSIONMAP",
            "_SPECULARHIGHLIGHTS_OFF",
            "_ENVIRONMENTREFLECTIONS_OFF",
            "_SPECULAR_SETUP",
            "_RECEIVE_SHADOWS_OFF",
            "_CLEARCOAT",
            "_CLEARCOATMAP",
            "_ADD_PRECOMPUTED_VELOCITY",
            "EDITOR_VISUALIZATION"
        };

        private static readonly HashSet<string> StrippedPassNames = new HashSet<string>
        {
            "GBuffer",
            "DepthNormals",
            "DepthNormalsOnly",
            "Meta",
            "MotionVectors",
            "Universal2D",
            "SceneSelectionPass",
            "Picking"
        };

        public int callbackOrder => 100;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (data == null || data.Count == 0)
            {
                return;
            }

            // Use data[0].buildTarget instead of EditorUserBuildSettings.activeBuildTarget so stripping
            // ALWAYS runs even when building WebGL while Android is the active Editor target!
            if (data[0].buildTarget != BuildTarget.WebGL)
            {
                return;
            }

            string shaderName = shader != null ? shader.name : string.Empty;

            // Strip deferred, motion-vector, lightmap-meta, depth-normals, and 2D passes never rendered by WebGL_URP_Renderer
            if (!string.IsNullOrEmpty(snippet.passName) && StrippedPassNames.Contains(snippet.passName))
            {
                data.Clear();
                return;
            }

            // Strip unused URP terrain/xr/debug/post shaders completely when unused on WebGL
            if (shaderName.Contains("Terrain") ||
                shaderName.Contains("SpeedTree") ||
                shaderName.Contains("XR/") ||
                shaderName.Contains("Debug") ||
                shaderName.Contains("ProbeVolume") ||
                shaderName.Contains("StencilDeferred") ||
                shaderName.Contains("CameraMotionVectors") ||
                shaderName.Contains("DBuffer") ||
                shaderName.Contains("DepthOfField") ||
                shaderName.Contains("MotionBlur") ||
                shaderName.Contains("PaniniProjection") ||
                shaderName.Contains("LensFlare"))
            {
                data.Clear();
                return;
            }

            int before = data.Count;
            bool isUrpLit = shaderName == "Universal Render Pipeline/Lit" ||
                            shaderName == "Universal Render Pipeline/Simple Lit";

            var globalStripKeywords = new List<ShaderKeyword>(StrippedGlobalAndMultiCompileKeywords.Length * 2);
            AddKeywords(shader, StrippedGlobalAndMultiCompileKeywords, globalStripKeywords);

            var localStripKeywords = new List<ShaderKeyword>(StrippedUrpLitUnusedFeatures.Length * 2);
            if (isUrpLit)
            {
                AddKeywords(shader, StrippedUrpLitUnusedFeatures, localStripKeywords);
            }

            var surviving = new List<ShaderCompilerData>(data.Count);
            for (int i = 0; i < data.Count; i++)
            {
                ShaderKeywordSet set = data[i].shaderKeywordSet;
                if (!HasAnyKeyword(set, globalStripKeywords) && !HasAnyKeyword(set, localStripKeywords))
                {
                    surviving.Add(data[i]);
                }
            }

            // Safety guard: never allow global keyword stripping to wipe URP/Lit ForwardLit to 0 variants
            // (which renders every wall, floor, roof, and deck completely invisible in WebGL).
            if (isUrpLit && surviving.Count == 0 && before > 0 && snippet.passName == "ForwardLit")
            {
                for (int i = 0; i < data.Count; i++)
                {
                    if (!HasAnyKeyword(data[i].shaderKeywordSet, localStripKeywords))
                    {
                        surviving.Add(data[i]);
                    }
                }

                Debug.LogWarning(
                    $"[WebGLShaderVariantStripper] Global keyword filter would have stripped {shaderName} ({snippet.passName}/{snippet.shaderType}) from {before} to 0 variants! " +
                    $"Preserved {surviving.Count} variant(s) using local-feature stripping only.");
            }

            data.Clear();
            for (int i = 0; i < surviving.Count; i++)
            {
                data.Add(surviving[i]);
            }

            if (isUrpLit && before > 32)
            {
                Debug.Log($"[WebGLShaderVariantStripper] {shaderName} ({snippet.passName}/{snippet.shaderType}): {before} -> {data.Count} variants.");
            }
        }

        private static bool HasAnyKeyword(ShaderKeywordSet set, List<ShaderKeyword> keywords)
        {
            for (int j = 0; j < keywords.Count; j++)
            {
                if (set.IsEnabled(keywords[j]))
                {
                    return true;
                }
            }

            return false;
        }

        private static void AddKeywords(Shader shader, string[] names, List<ShaderKeyword> target)
        {
            for (int i = 0; i < names.Length; i++)
            {
                string k = names[i];
                target.Add(new ShaderKeyword(k));
                if (shader != null)
                {
                    LocalKeyword localKw = shader.keywordSpace.FindKeyword(k);
                    if (localKw.isValid)
                    {
                        target.Add(new ShaderKeyword(shader, k));
                    }
                }
            }
        }
    }
}
