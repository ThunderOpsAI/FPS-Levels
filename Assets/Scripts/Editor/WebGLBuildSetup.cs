using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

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
    }
}
