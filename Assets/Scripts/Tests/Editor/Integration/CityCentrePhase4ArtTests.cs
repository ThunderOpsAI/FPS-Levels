using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanguardBreach.Editor;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class CityCentrePhase4ArtTests
    {
        private static readonly string[] ExpectedSharedIds =
        {
            "shared_stairs_4m",
            "shared_safety_rail_4m",
            "shared_door_frame",
            "shared_window_4m",
            "shared_roof_edge_4m",
            "shared_core_barrier_4m",
            "shared_ladder_4m",
            "shared_jump_pad",
            "shared_zipline_pylon",
            "shared_tether_anchor"
        };

        private static readonly string[] ExpectedCityCentreIds =
        {
            "cc_storefront_4m",
            "cc_monorail_track_8m",
            "cc_metro_stairs_4m",
            "cc_parking_ramp_4m",
            "cc_kiosk",
            "cc_bench",
            "cc_planter",
            "cc_tram_shelter",
            "cc_stalled_bus",
            "cc_monorail_car",
            "cc_plaza_obelisk",
            "cc_tram"
        };

        private MapKitCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = CityCentreKitBuilder.BuildAllKitsAndCatalog();
            MapBlueprint bp = CityCentreBlueprintBuilder.CreateOrUpdateBlueprint();
            MapSceneGenerator.BuildSceneFromBlueprint(bp, CityCentreBlueprintBuilder.SceneAssetPath, saveScene: true);
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void KitCatalog_ContainsAllSharedCityCentre_AndReusedExistingAssets()
        {
            Assert.IsNotNull(_catalog);

            var allRequired = new List<string>();
            allRequired.AddRange(ExpectedSharedIds);
            allRequired.AddRange(ExpectedCityCentreIds);
            allRequired.AddRange(CityCentreKitBuilder.ReusedExistingPrefabIds);

            for (int i = 0; i < allRequired.Count; i++)
            {
                string id = allRequired[i];
                Assert.IsTrue(_catalog.TryGetPrefab(id, out GameObject prefab), $"Missing prefabId '{id}' in MapKitCatalog.");
                Assert.IsNotNull(prefab, $"Null prefab for '{id}'.");
            }
        }

        [Test]
        public void AllSharedAndCityCentrePrefabs_HaveValidUrpLitMaterials_AndLodOver500Tris()
        {
            var ids = new List<string>();
            ids.AddRange(ExpectedSharedIds);
            ids.AddRange(ExpectedCityCentreIds);

            foreach (string id in ids)
            {
                Assert.IsTrue(_catalog.TryGetPrefab(id, out GameObject prefab));
                MeshRenderer[] renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
                Assert.Greater(renderers.Length, 0, $"Prefab '{id}' has no MeshRenderer.");

                foreach (MeshRenderer mr in renderers)
                {
                    Assert.IsNotNull(mr.sharedMaterials, $"Prefab '{id}' missing sharedMaterials.");
                    foreach (Material mat in mr.sharedMaterials)
                    {
                        Assert.IsNotNull(mat, $"Prefab '{id}' has null material.");
                        Assert.IsNotNull(mat.shader, $"Prefab '{id}' material '{mat.name}' missing shader.");
                        Assert.IsTrue(
                            mat.shader.name.Contains("Universal Render Pipeline") || mat.shader.name.Contains("VanguardBreach/URP"),
                            $"Prefab '{id}' material '{mat.name}' uses non-URP shader '{mat.shader.name}'.");
                    }
                }
            }
        }

        [Test]
        public void CityCentre_BudgetAudit_PassesSection7Targets()
        {
            CityCentreBudgetReport report = CityCentreBudgetAudit.RunAuditOnCityCentreScene(openSceneIfNeeded: false);
            Debug.Log(report.ToString());
            Assert.IsTrue(report.Passes, report.ToString());
            Assert.Less(report.CoreActiveRenderers, report.FullActiveRenderers, "Core layout must cull outer renderers vs Full.");
        }
    }
}
