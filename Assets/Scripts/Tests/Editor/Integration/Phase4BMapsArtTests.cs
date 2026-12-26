using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanguardBreach.Editor;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class Phase4BMapsArtTests
    {
        private MapKitCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = Phase4BKitBuilder.BuildAllPhase4BKits();
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void KitCatalog_PreservesPhase4A_AndContainsAll20Phase4BPrefabs()
        {
            Assert.IsNotNull(_catalog);
            Assert.GreaterOrEqual(_catalog.Entries.Count, 57, "37 Phase 4A + 20 Phase 4B entries expected.");

            var required = new List<string>();
            required.AddRange(Phase4BKitBuilder.RelayPrefabIds);
            required.AddRange(Phase4BKitBuilder.SubstationPrefabIds);
            required.AddRange(Phase4BKitBuilder.CitadelPrefabIds);
            required.AddRange(CityCentreKitBuilder.ReusedExistingPrefabIds);

            for (int i = 0; i < required.Count; i++)
            {
                string id = required[i];
                Assert.IsTrue(_catalog.TryGetPrefab(id, out GameObject prefab), $"Missing prefabId '{id}' in MapKitCatalog.");
                Assert.IsNotNull(prefab);
            }
        }

        [Test]
        public void AllPhase4BPrefabs_HaveValidUrpLitMaterials()
        {
            var ids = new List<string>();
            ids.AddRange(Phase4BKitBuilder.RelayPrefabIds);
            ids.AddRange(Phase4BKitBuilder.SubstationPrefabIds);
            ids.AddRange(Phase4BKitBuilder.CitadelPrefabIds);

            foreach (string id in ids)
            {
                Assert.IsTrue(_catalog.TryGetPrefab(id, out GameObject prefab));
                MeshRenderer[] renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
                Assert.Greater(renderers.Length, 0, $"Prefab '{id}' has no MeshRenderer.");

                foreach (MeshRenderer mr in renderers)
                {
                    foreach (Material mat in mr.sharedMaterials)
                    {
                        Assert.IsNotNull(mat, $"Prefab '{id}' has null material.");
                        Assert.IsNotNull(mat.shader, $"Prefab '{id}' material '{mat.name}' has null shader.");
                        Assert.IsTrue(
                            mat.shader.name.Contains("Universal Render Pipeline") || mat.shader.name.Contains("VanguardBreach/URP"),
                            $"Prefab '{id}' material '{mat.name}' uses non-URP shader '{mat.shader.name}'.");
                    }
                }
            }
        }

        [TestCase("relay")]
        [TestCase("substation")]
        [TestCase("citadel")]
        public void Phase4BMap_BuildsAndPassesSection7Budgets_WithCoreCulling(string key)
        {
            MapBlueprint bp;
            string scenePath;
            switch (key)
            {
                case "relay":
                    bp = Phase3MapsBlueprintBuilder.CreateOrUpdateRelayArrayBlueprint();
                    scenePath = Phase3MapsBlueprintBuilder.RelayScenePath;
                    break;
                case "substation":
                    bp = Phase3MapsBlueprintBuilder.CreateOrUpdateSubstationCoreBlueprint();
                    scenePath = Phase3MapsBlueprintBuilder.SubstationScenePath;
                    break;
                default:
                    bp = Phase3MapsBlueprintBuilder.CreateOrUpdateCitadelNexusBlueprint();
                    scenePath = Phase3MapsBlueprintBuilder.CitadelScenePath;
                    break;
            }

            MapSceneGenerator.BuildSceneFromBlueprint(bp, scenePath, saveScene: true);
            CityCentreBudgetReport report = AllMapsBudgetAudit.RunAuditForScene(scenePath, openScene: false);
            Debug.Log($"[Phase4B {key}]\n{report}");
            Assert.IsTrue(report.Passes, report.ToString());
            Assert.Less(report.CoreActiveRenderers, report.FullActiveRenderers, $"{key}: Core layout must cull outer renderers.");
        }
    }
}
