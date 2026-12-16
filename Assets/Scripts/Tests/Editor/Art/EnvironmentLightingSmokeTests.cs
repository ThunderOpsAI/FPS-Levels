using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace VanguardBreach.Tests.Editor.Art
{
    public sealed class EnvironmentLightingSmokeTests
    {
        [Test]
        public void AndroidPipeline_UsesMobileFriendlyRealtimeLightingBudget()
        {
            string assetPath = Path.Combine(
                Application.dataPath,
                "Rendering",
                "WebGL_URP_Asset.asset");

            Assert.IsTrue(File.Exists(assetPath), "The active default URP asset must exist.");

            string pipelineYaml = File.ReadAllText(assetPath);
            StringAssert.Contains("m_MainLightShadowmapResolution: 1024", pipelineYaml);
            StringAssert.Contains("m_AdditionalLightsPerObjectLimit: 2", pipelineYaml);
            StringAssert.Contains("m_AdditionalLightShadowsSupported: 0", pipelineYaml);
            StringAssert.Contains("m_ShadowDistance: 35", pipelineYaml);
            StringAssert.Contains("m_SoftShadowsSupported: 0", pipelineYaml);
            StringAssert.Contains("m_UseSRPBatcher: 1", pipelineYaml);
        }

        [Test]
        public void ProjectQualitySettings_ReferenceThePipelineBeingBudgeted()
        {
            string settingsPath = Path.GetFullPath(Path.Combine(
                Application.dataPath,
                "..",
                "ProjectSettings",
                "QualitySettings.asset"));

            Assert.IsTrue(File.Exists(settingsPath), "QualitySettings.asset must exist.");

            string settingsYaml = File.ReadAllText(settingsPath);
            StringAssert.Contains("guid: 0a0a0cc154359a849add3e503f8a56ec", settingsYaml);
        }
    }
}
