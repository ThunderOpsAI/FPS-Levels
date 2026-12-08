using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VanguardBreach.Editor
{
    /// <summary>
    /// Builds Boot.unity and MainScene.unity for WebGL into Builds/WebGL/
    /// with Brotli compression and clean code stripping for Vercel hosting.
    /// </summary>
    public static class WebGLBuildSetup
    {
        private static readonly string[] Scenes =
        {
            "Assets/Scenes/Boot.unity",
            "Assets/Scenes/MainScene.unity"
        };

        private const string OutputDir = "Builds/WebGL";

        [MenuItem("Tools/Vanguard/Build WebGL for Vercel")]
        public static void BuildWebGLForVercel()
        {
            if (!Directory.Exists(OutputDir))
            {
                Directory.CreateDirectory(OutputDir);
            }

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);

            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = OutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            EnsureUpToDateUrpPipelineAsset();

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[WebGLBuildSetup] WebGL build succeeded ({summary.totalSize / (1024f * 1024f):F2} MB) -> {OutputDir}/");
            }
            else
            {
                Debug.LogError($"[WebGLBuildSetup] WebGL build failed: {summary.result} ({summary.totalErrors} errors)");
            }
        }

        private static void EnsureUpToDateUrpPipelineAsset()
        {
            const string legacyPath = "Assets/Rendering/Default_PipelineAsset.asset";
            const string webGlRendererPath = "Assets/Rendering/WebGL_URP_Renderer.asset";
            const string webGlAssetPath = "Assets/Rendering/WebGL_URP_Asset.asset";

            var legacyAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(legacyPath);
            if (legacyAsset != null)
            {
                EditorUtility.SetDirty(legacyAsset);
            }

            var webGlAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(webGlAssetPath);
            if (webGlAsset == null)
            {
                var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(webGlRendererPath);
                if (rendererData == null)
                {
                    rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(rendererData, webGlRendererPath);
                }

                webGlAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(webGlAsset, webGlAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = webGlAsset;

            int currentLevel = QualitySettings.GetQualityLevel();
            string[] qualityNames = QualitySettings.names;
            for (int i = 0; i < qualityNames.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                if (QualitySettings.renderPipeline == legacyAsset || QualitySettings.renderPipeline == null)
                {
                    QualitySettings.renderPipeline = webGlAsset;
                }
            }
            QualitySettings.SetQualityLevel(currentLevel, false);

            const string webGlGlobalSettingsPath = "Assets/UniversalRenderPipelineGlobalSettings_WebGL.asset";
            var globalSettings = AssetDatabase.LoadAssetAtPath<RenderPipelineGlobalSettings>(webGlGlobalSettingsPath);
            if (globalSettings == null)
            {
                var globalSettingsType = typeof(UniversalRenderPipeline).Assembly.GetType(
                    "UnityEngine.Rendering.Universal.UniversalRenderPipelineGlobalSettings");
                if (globalSettingsType != null)
                {
                    globalSettings = ScriptableObject.CreateInstance(globalSettingsType) as RenderPipelineGlobalSettings;
                    if (globalSettings != null)
                    {
                        AssetDatabase.CreateAsset(globalSettings, webGlGlobalSettingsPath);
                    }
                }
            }
            if (globalSettings != null)
            {
                EditorGraphicsSettings.SetRenderPipelineGlobalSettingsAsset<UniversalRenderPipeline>(globalSettings);
            }

            AssetDatabase.SaveAssets();
        }
    }
}
