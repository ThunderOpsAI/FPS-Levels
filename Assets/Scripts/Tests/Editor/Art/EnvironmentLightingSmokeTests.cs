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

        [Test]
        public void WebGLShaderStripper_DoesNotStripRequiredUrpLitKeywordsOrConflictWithUrpAsset()
        {
            string assetPath = Path.Combine(Application.dataPath, "Rendering", "WebGL_URP_Asset.asset");
            string stripperPath = Path.Combine(Application.dataPath, "Scripts", "Editor", "WebGLShaderVariantStripper.cs");

            Assert.IsTrue(File.Exists(assetPath), "WebGL_URP_Asset.asset must exist.");
            Assert.IsTrue(File.Exists(stripperPath), "WebGLShaderVariantStripper.cs must exist.");

            string pipelineYaml = File.ReadAllText(assetPath);
            StringAssert.Contains("m_ReflectionProbeBlending: 0", pipelineYaml);
            StringAssert.Contains("m_SupportsLightCookies: 0", pipelineYaml);
            StringAssert.Contains("m_EnableLODCrossFade: 0", pipelineYaml);

            string stripperSource = File.ReadAllText(stripperPath);
            StringAssert.DoesNotContain("\"EVALUATE_SH_VERTEX\"", stripperSource,
                "Stripping EVALUATE_SH_VERTEX conflicts with URP's Auto SH mode on WebGL and wipes URP/Lit ForwardLit to 0 variants.");
            StringAssert.DoesNotContain("\"EVALUATE_SH_MIXED\"", stripperSource,
                "Stripping EVALUATE_SH_MIXED conflicts with URP's SH mode on WebGL.");
            StringAssert.DoesNotContain("\"_REFLECTION_PROBE_BLENDING\"", stripperSource,
                "Let URP's built-in stripper handle _REFLECTION_PROBE_BLENDING via WebGL_URP_Asset.");
            StringAssert.DoesNotContain("\"_NORMALMAP\"", stripperSource,
                "Arena materials (M_ArenaModular, M_ArenaConcreteFloor, M_ArenaMetalTrim) require _NORMALMAP.");
            StringAssert.DoesNotContain("\"_METALLICSPECGLOSSMAP\"", stripperSource,
                "Arena materials (M_ArenaModular, M_ArenaConcreteFloor, M_ArenaMetalTrim) require _METALLICSPECGLOSSMAP.");
            StringAssert.Contains("surviving.Count == 0", stripperSource,
                "WebGLShaderVariantStripper must guard against stripping URP/Lit ForwardLit to 0 variants.");
        }
    }
}
