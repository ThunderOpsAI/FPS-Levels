using System.Collections.Generic;
using FPS.Core.Match;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using VanguardBreach.Editor;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class CityCentreMapValidationTests
    {
        private MapBlueprint _blueprint;
        private Scene _scene;

        [SetUp]
        public void SetUp()
        {
            _blueprint = CityCentreBlueprintBuilder.CreateOrUpdateBlueprint();
            _scene = MapSceneGenerator.BuildSceneFromBlueprint(_blueprint, CityCentreBlueprintBuilder.SceneAssetPath, saveScene: true);
            CityCentreBlueprintBuilder.EnsureSceneInBuildSettings(CityCentreBlueprintBuilder.SceneAssetPath);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void CityCentre_FootprintZonesHierarchyBuildSettings_AndCoreCulling()
        {
            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            Assert.IsNotNull(mapDef);
            Assert.AreEqual("arena_city_centre", mapDef.MapId);
            Assert.AreEqual(280f, mapDef.WorldBounds.size.x, 0.01f);
            Assert.AreEqual(228f, mapDef.WorldBounds.size.z, 0.01f);
            Assert.AreEqual(14, mapDef.Zones.Count, "12 named zones + 2 power position zones expected.");
            Assert.IsNotNull(Object.FindFirstObjectByType<NavMeshSurface>());

            // Core layout disables outer renderers and enables Core sector barriers.
            mapDef.ApplyLayoutVisibility(MapLayout.Core);
            Assert.IsTrue(mapDef.CoreSectorBarriersRoot.activeSelf);
            Assert.IsFalse(mapDef.CoreDisabledRenderersRoot.activeSelf);

            mapDef.ApplyLayoutVisibility(MapLayout.Full);
            Assert.IsFalse(mapDef.CoreSectorBarriersRoot.activeSelf);
            Assert.IsTrue(mapDef.CoreDisabledRenderersRoot.activeSelf);

            // Verify MP_CityCentre is registered in EditorBuildSettings alongside Boot & MainScene.
            bool foundCity = false, foundBoot = false, foundMain = false;
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s.path == CityCentreBlueprintBuilder.SceneAssetPath && s.enabled) foundCity = true;
                if (s.path == "Assets/Scenes/Boot.unity" && s.enabled) foundBoot = true;
                if (s.path == "Assets/Scenes/MainScene.unity" && s.enabled) foundMain = true;
            }
            Assert.IsTrue(foundCity && foundBoot && foundMain, "Boot, MainScene, and MP_CityCentre must all be enabled in Build Settings.");
        }

        [Test]
        public void CityCentre_Test1_AllSpawnsAndObjectives_OnNavMesh()
        {
            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            MapLayout[] layouts = { MapLayout.Core, MapLayout.Full, MapLayout.Warfront };
            int totalSpawnsChecked = 0;
            int totalSpawnsValid = 0;
            var misses = new List<string>();

            foreach (MapLayout layout in layouts)
            {
                var pts = new List<Vector3>();
                mapDef.CopyAlphaHomeSpawns(layout, pts);
                mapDef.CopyBravoHomeSpawns(layout, pts);
                mapDef.CopyAlphaFlipSpawns(layout, pts);
                mapDef.CopyBravoFlipSpawns(layout, pts);
                mapDef.CopyFfaSpawns(layout, pts);

                for (int i = 0; i < pts.Count; i++)
                {
                    totalSpawnsChecked++;
                    if (NavMesh.SamplePosition(pts[i], out _, 3.0f, NavMesh.AllAreas))
                    {
                        totalSpawnsValid++;
                    }
                    else
                    {
                        misses.Add($"{layout}[{i}]={pts[i]}");
                    }
                }

                var objs = new List<Vector3>();
                mapDef.CopyCapturePoints(layout, objs);
                Assert.AreEqual(3, objs.Count);
                for (int o = 0; o < objs.Count; o++)
                {
                    Assert.IsTrue(NavMesh.SamplePosition(objs[o], out _, 3.5f, NavMesh.AllAreas), $"{layout} objective {o} at {objs[o]} off NavMesh.");
                }
            }

            Debug.Log($"[CityCentre Test1] Spawns on NavMesh: {totalSpawnsValid}/{totalSpawnsChecked}. Misses={misses.Count}");
            Assert.AreEqual(0, misses.Count, "Spawns off NavMesh: " + string.Join(", ", misses));
        }

        [Test]
        public void CityCentre_Test2_ObjectivesReachableWithin8Percent_CoreAndFull()
        {
            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            mapDef.ApplyLayoutVisibility(MapLayout.Full);

            foreach (MapLayout layout in new[] { MapLayout.Core, MapLayout.Full })
            {
                var alpha = new List<Vector3>();
                var bravo = new List<Vector3>();
                var objs = new List<Vector3>();
                mapDef.CopyAlphaHomeSpawns(layout, alpha);
                mapDef.CopyBravoHomeSpawns(layout, bravo);
                mapDef.CopyCapturePoints(layout, objs);

                Vector3 aPos = Average(alpha);
                Vector3 bPos = Average(bravo);
                for (int i = 0; i < objs.Count; i++)
                {
                    float aLen = NavPathLength(aPos, objs[i]);
                    float bLen = NavPathLength(bPos, objs[i]);
                    Assert.Greater(aLen, 0f, $"{layout} Obj {i} unreachable from Alpha.");
                    Assert.Greater(bLen, 0f, $"{layout} Obj {i} unreachable from Bravo.");

                    float diffPct = (Mathf.Abs(aLen - bLen) / Mathf.Max(aLen, bLen)) * 100f;
                    Debug.Log($"[CityCentre Test2] {layout} Obj {i}: Alpha={aLen:F1}m, Bravo={bLen:F1}m, delta={diffPct:F2}%");
                    Assert.LessOrEqual(diffPct, 8.0f, $"{layout} Obj {i} path delta {diffPct:F2}% exceeds 8%.");
                }
            }
        }

        [Test]
        public void CityCentre_Test3_NoHomeSpawnSeesEnemyHomeSpawn()
        {
            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            foreach (MapLayout layout in new[] { MapLayout.Core, MapLayout.Full })
            {
                var alpha = new List<Vector3>();
                var bravo = new List<Vector3>();
                mapDef.CopyAlphaHomeSpawns(layout, alpha);
                mapDef.CopyBravoHomeSpawns(layout, bravo);

                for (int a = 0; a < alpha.Count; a++)
                {
                    for (int b = 0; b < bravo.Count; b++)
                    {
                        bool blocked = Physics.Linecast(alpha[a] + Vector3.up * 1.5f, bravo[b] + Vector3.up * 1.5f, ~0, QueryTriggerInteraction.Ignore);
                        Assert.IsTrue(blocked, $"{layout}: Alpha[{a}] sees Bravo[{b}]!");
                    }
                }
            }
        }

        [Test]
        public void CityCentre_Test4_EveryUpperTierHasAtLeastTwoWalkingRoutes()
        {
            float[] tiers = { 4f, 8f, 12f, 16f };
            foreach (float tierY in tiers)
            {
                int routeCount = 0;
                for (int i = 0; i < _blueprint.ramps.Count; i++)
                {
                    MapRampDef r = _blueprint.ramps[i];
                    Assert.LessOrEqual(r.SlopeDegrees, MapBlueprint.MaxRampSlopeDegrees + 0.05f, $"Ramp {r.name} exceeds 35 deg ({r.SlopeDegrees:F1}).");
                    float maxY = Mathf.Max(r.start.y, r.end.y);
                    float minY = Mathf.Min(r.start.y, r.end.y);
                    if (Mathf.Abs(maxY - tierY) < 0.6f && minY < tierY - 2f)
                    {
                        routeCount++;
                    }
                }

                Debug.Log($"[CityCentre Test4] Tier y={tierY}m walking routes={routeCount}");
                Assert.GreaterOrEqual(routeCount, 2, $"Tier y={tierY}m must have >= 2 independent walking routes.");
            }
        }

        [Test]
        public void CityCentre_Test6_MeasureFirstContactTimes_CoreAndFull()
        {
            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            mapDef.ApplyLayoutVisibility(MapLayout.Full);

            foreach (MapLayout layout in new[] { MapLayout.Core, MapLayout.Full })
            {
                var alpha = new List<Vector3>();
                var bravo = new List<Vector3>();
                mapDef.CopyAlphaHomeSpawns(layout, alpha);
                mapDef.CopyBravoHomeSpawns(layout, bravo);

                float dist = NavPathLength(Average(alpha), Average(bravo));
                float midWalk = (dist * 0.5f) / 7.0f;
                float midSprint = (dist * 0.5f) / 9.5f;
                Debug.Log($"[CityCentre Test6] {layout}: homeToHome={dist:F1}m, midContactWalk={midWalk:F2}s, midContactSprint={midSprint:F2}s");
                Assert.Greater(dist, 0f);
            }
        }

        private static float NavPathLength(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out NavMeshHit s, 4f, NavMesh.AllAreas)
                || !NavMesh.SamplePosition(to, out NavMeshHit e, 4f, NavMesh.AllAreas))
            {
                return -1f;
            }

            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(s.position, e.position, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete)
            {
                return -1f;
            }

            float len = 0f;
            for (int i = 1; i < path.corners.Length; i++)
            {
                len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            }
            return len;
        }

        private static Vector3 Average(List<Vector3> pts)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < pts.Count; i++) sum += pts[i];
            return pts.Count > 0 ? sum / pts.Count : Vector3.zero;
        }
    }
}
