using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace VanguardBreach.Editor
{
    /// <summary>
    /// WebGL builds only: strips shader keyword variants the game never uses
    /// (no baked lightmaps, no Forward+, no light layers, no cookies, no probe volumes, no debug views).
    /// Without this, URP/Lit ForwardLit alone expands to ~590k variants and the build takes hours.
    /// </summary>
    public class WebGLShaderVariantStripper : IPreprocessShaders
    {
        private static readonly string[] StrippedKeywords =
        {
            "LIGHTMAP_ON", "DIRLIGHTMAP_COMBINED", "DYNAMICLIGHTMAP_ON", "LIGHTMAP_SHADOW_MIXING",
            "SHADOWS_SHADOWMASK", "USE_LEGACY_LIGHTMAPS",
            "_FORWARD_PLUS", "_CLUSTER_LIGHT_LOOP", "_LIGHT_LAYERS", "_LIGHT_COOKIES",
            "_ADDITIONAL_LIGHT_SHADOWS", "_ADDITIONAL_LIGHTS_VERTEX",
            "_MAIN_LIGHT_SHADOWS_SCREEN", "_MAIN_LIGHT_SHADOWS_CASCADE",
            "_SHADOWS_SOFT", "_SHADOWS_SOFT_LOW", "_SHADOWS_SOFT_MEDIUM", "_SHADOWS_SOFT_HIGH",
            "_DBUFFER_MRT1", "_DBUFFER_MRT2", "_DBUFFER_MRT3",
            "_REFLECTION_PROBE_BLENDING", "_REFLECTION_PROBE_BOX_PROJECTION",
            "_REFLECTION_PROBE_ATLAS", "_SCREEN_SPACE_OCCLUSION", "_SCREEN_SPACE_IRRADIANCE",
            "PROBE_VOLUMES_L1", "PROBE_VOLUMES_L2", "PROBE_VOLUMES_OFF",
            "DEBUG_DISPLAY", "LOD_FADE_CROSSFADE", "EVALUATE_SH_MIXED", "EVALUATE_SH_VERTEX",
            "FOG_LINEAR", "FOG_EXP", "FOG_EXP2",
            "DOTS_INSTANCING_ON",
            "_GBUFFER_NORMALS_OCT", "_DEFERRED_ON", "_RENDER_PASS_ENABLED", "STEREO_INSTANCING_ON",
            "STEREO_MULTIVIEW_ON", "STEREO_CUBEMAP_RENDER_ON", "UNITY_SINGLE_PASS_STEREO"
        };

        private static bool _loggedLitForward;

        public int callbackOrder => 100;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL) return;

            int before = data.Count;
            var stripKeywords = new List<ShaderKeyword>(StrippedKeywords.Length * 2);
            foreach (string k in StrippedKeywords)
            {
                stripKeywords.Add(new ShaderKeyword(k));
                if (shader != null)
                {
                    LocalKeyword localKw = shader.keywordSpace.FindKeyword(k);
                    if (localKw.isValid)
                    {
                        stripKeywords.Add(new ShaderKeyword(shader, k));
                    }
                }
            }

            for (int i = data.Count - 1; i >= 0; i--)
            {
                ShaderKeywordSet set = data[i].shaderKeywordSet;
                for (int j = 0; j < stripKeywords.Count; j++)
                {
                    if (set.IsEnabled(stripKeywords[j]))
                    {
                        data.RemoveAt(i);
                        break;
                    }
                }
            }

            if (!_loggedLitForward && shader != null && shader.name == "Universal Render Pipeline/Lit" && snippet.passName == "ForwardLit")
            {
                _loggedLitForward = true;
                var remaining = new HashSet<string>();
                for (int i = 0; i < data.Count; i++)
                {
                    foreach (ShaderKeyword kw in data[i].shaderKeywordSet.GetShaderKeywords())
                    {
                        remaining.Add(kw.name);
                    }
                }
                Debug.Log($"[WebGLShaderVariantStripper] URP/Lit ForwardLit: {before} -> {data.Count}. Remaining keywords: {string.Join(", ", remaining)}");
            }
        }
    }
}
