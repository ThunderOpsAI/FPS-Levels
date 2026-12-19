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

            if ( EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL )
            {
                Debug.Log("[WebGLBuildSetup] Switching active build target to WebGL before building so WebGLShaderVariantStripper runs...");
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            }

            ApplyWebGLMemoryAndReleaseSettings();
            ConfigureWebGLTextureOverrides();

            string buildSubDir = Path.Combine(OutputDir, "Build");
            if (Directory.Exists(buildSubDir))
            {
                Directory.Delete(buildSubDir, recursive: true);
            }

            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = OutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.CleanBuildCache
            };

            EnsureUpToDateUrpPipelineAsset();

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                WriteVercelHeadersJson(Path.Combine(OutputDir, "vercel.json"));
                PatchResponsiveIndexHtml(Path.Combine(OutputDir, "index.html"));
                Debug.Log($"[WebGLBuildSetup] WebGL build succeeded ({summary.totalSize / (1024f * 1024f):F2} MB) -> {OutputDir}/ (deploy with: npx vercel --prod Builds/WebGL)");
            }
            else
            {
                Debug.LogError($"[WebGLBuildSetup] WebGL build failed: {summary.result} ({summary.totalErrors} errors)");
            }
        }

        private static void WriteVercelHeadersJson(string path)
        {
            const string json = @"{
    ""buildCommand"": """",
    ""headers"": [
        {
            ""source"": ""/Build/(.*)\\.wasm\\.(br|unityweb)"",
            ""headers"": [
                { ""key"": ""Content-Type"", ""value"": ""application/wasm"" },
                { ""key"": ""Content-Encoding"", ""value"": ""br"" }
            ]
        },
        {
            ""source"": ""/Build/(.*)\\.js\\.(br|unityweb)"",
            ""headers"": [
                { ""key"": ""Content-Type"", ""value"": ""application/javascript"" },
                { ""key"": ""Content-Encoding"", ""value"": ""br"" }
            ]
        },
        {
            ""source"": ""/Build/(.*)\\.data\\.(br|unityweb)"",
            ""headers"": [
                { ""key"": ""Content-Type"", ""value"": ""application/octet-stream"" },
                { ""key"": ""Content-Encoding"", ""value"": ""br"" }
            ]
        }
    ]
}
";
            File.WriteAllText(path, json);
        }

        [MenuItem("Tools/Vanguard/Apply WebGL OOM Fix Settings Only")]
        public static void ApplyWebGLMemoryAndReleaseSettings()
        {
            // Vercel already sends Content-Encoding: br via vercel.json, so disable DecompressionFallback
            // to avoid keeping the JS Brotli decompression copy in browser RAM.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;

            // Prevent fatal _emscripten_resize_heap OOM on startup when mounting data.unity3d:
            // pre-allocate 384 MB upfront instead of growing repeatedly from 32 MB in 20% steps.
            PlayerSettings.WebGL.initialMemorySize = 384;
            PlayerSettings.WebGL.maximumMemorySize = 2048;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;

            PlayerSettings.stripEngineCode = true;
            PlayerSettings.stripUnusedMeshComponents = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);

            AssetDatabase.SaveAssets();
            Debug.Log("[WebGLBuildSetup] Applied WebGL OOM fix settings (initialMemorySize=384MB, decompressionFallback=false, stripEngineCode=true).");
        }

        private static void ConfigureWebGLTextureOverrides()
        {
            const string gameReadyFolder = "Assets/Art/Weapons/3D weapon assets/_game_ready";
            if (!Directory.Exists(gameReadyFolder))
            {
                return;
            }

            string[] pngFiles = Directory.GetFiles(gameReadyFolder, "*.png", SearchOption.TopDirectoryOnly);
            int updated = 0;

            foreach (string rawPath in pngFiles)
            {
                string texPath = rawPath.Replace('\\', '/');
                TextureImporter importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                string fileName = Path.GetFileNameWithoutExtension(texPath);
                int maxWebSize = fileName.StartsWith("wpn_", System.StringComparison.OrdinalIgnoreCase) ? 1024 : 512;

                TextureImporterPlatformSettings webSettings = importer.GetPlatformTextureSettings("WebGL");
                bool wantCrunch = importer.textureType != TextureImporterType.NormalMap;
                if (!webSettings.overridden ||
                    webSettings.maxTextureSize != maxWebSize ||
                    webSettings.crunchedCompression != wantCrunch)
                {
                    webSettings.overridden = true;
                    webSettings.maxTextureSize = maxWebSize;
                    // AutomaticCompressed (DXT on desktop WebGL / ASTC fallback) with Crunch cuts resources.assets by ~65%
                    webSettings.format = TextureImporterFormat.Automatic;
                    webSettings.textureCompression = TextureImporterCompression.Compressed;
                    webSettings.crunchedCompression = wantCrunch;
                    webSettings.compressionQuality = 50;
                    importer.SetPlatformTextureSettings(webSettings);
                    importer.SaveAndReimport();
                    updated++;
                }
            }

            if (updated > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.Log($"[WebGLBuildSetup] Configured WebGL texture compression overrides on {updated} texture(s) in {gameReadyFolder}.");
            }
        }

        private static void PatchResponsiveIndexHtml(string indexPath)
        {
            if (!File.Exists(indexPath))
            {
                return;
            }

            string html = File.ReadAllText(indexPath);
            const string responsiveStyleId = "vanguard-responsive-viewport";
            if (!html.Contains(responsiveStyleId) && html.Contains("</head>"))
            {
                const string css = @"    <style id=""vanguard-responsive-viewport"">
      html, body { margin: 0; padding: 0; width: 100%; height: 100%; overflow: hidden; background: #0B1018; }
      #unity-container.unity-desktop { position: fixed; inset: 0; left: 0; top: 0; transform: none; width: 100vw; height: 100vh; display: flex; align-items: center; justify-content: center; background: #0B1018; }
      #unity-canvas { width: min(100vw, calc(100vh * 16 / 9)) !important; height: min(100vh, calc(100vw * 9 / 16)) !important; display: block; background: #0B1018; }
      #unity-footer { position: fixed; right: 12px; bottom: 8px; opacity: 0.72; z-index: 20; }
      #unity-logo-title-footer, #unity-build-title { display: none; }
    </style>
  </head>";
                html = html.Replace("  </head>", css);
            }

            html = html.Replace("canvas.style.width = \"960px\";", "canvas.style.width = \"100%\";");
            html = html.Replace("canvas.style.height = \"540px\";", "canvas.style.height = \"100%\";");
            File.WriteAllText(indexPath, html);
        }

        private static void EnsureUpToDateUrpPipelineAsset()
        {
            const string legacyPath = "Assets/Rendering/Default_PipelineAsset.asset";
            const string webGlRendererPath = "Assets/Rendering/WebGL_URP_Renderer.asset";
            const string webGlAssetPath = "Assets/Rendering/WebGL_URP_Asset.asset";
            const string postProcessProfilePath = "Assets/Rendering/PostProcessingProfile.asset";

            var legacyAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(legacyPath);
            if (legacyAsset != null)
            {
                EditorUtility.SetDirty(legacyAsset);
            }

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(webGlRendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, webGlRendererPath);
            }

            if (rendererData.postProcessData == null)
            {
                string postDataPath = AssetDatabase.GUIDToAssetPath("41439944d30ece34e96484bdb6645b55");
                if (!string.IsNullOrEmpty(postDataPath))
                {
                    rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(postDataPath);
                    EditorUtility.SetDirty(rendererData);
                }
            }

            var webGlAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(webGlAssetPath);
            if (webGlAsset == null)
            {
                webGlAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(webGlAsset, webGlAssetPath);
            }

            const string webGlVolumeProfilePath = "Assets/Rendering/WebGL_VolumeProfile.asset";
            var webGlVolumeProfile = EnsureWebGlVolumeProfile(postProcessProfilePath, webGlVolumeProfilePath);
            if (webGlVolumeProfile != null && webGlAsset.volumeProfile != webGlVolumeProfile)
            {
                webGlAsset.volumeProfile = webGlVolumeProfile;
                EditorUtility.SetDirty(webGlAsset);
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

        private static VolumeProfile EnsureWebGlVolumeProfile(string sourceProfilePath, string webGlProfilePath)
        {
            var sourceProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(sourceProfilePath);
            var webGlProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(webGlProfilePath);

            if (webGlProfile == null)
            {
                webGlProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(webGlProfile, webGlProfilePath);

                if (sourceProfile != null)
                {
                    foreach (VolumeComponent component in sourceProfile.components)
                    {
                        if (component == null || component is MotionBlur || component is FilmGrain)
                        {
                            continue;
                        }

                        var clone = UnityEngine.Object.Instantiate(component);
                        clone.name = component.name;
                        clone.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                        webGlProfile.components.Add(clone);
                        AssetDatabase.AddObjectToAsset(clone, webGlProfile);
                    }
                }

                EditorUtility.SetDirty(webGlProfile);
                return webGlProfile;
            }

            bool dirty = false;
            for (int i = webGlProfile.components.Count - 1; i >= 0; i--)
            {
                VolumeComponent component = webGlProfile.components[i];
                if (component is MotionBlur || component is FilmGrain)
                {
                    webGlProfile.components.RemoveAt(i);
                    UnityEngine.Object.DestroyImmediate(component, true);
                    dirty = true;
                }
            }

            if (dirty)
            {
                EditorUtility.SetDirty(webGlProfile);
            }

            return webGlProfile;
        }
    }
}
