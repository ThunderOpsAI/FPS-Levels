using System.Collections.Generic;
using FPS.Core.Match;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using VanguardBreach.Editor;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class MapGeneratorAndValidationTests
    {
        private MapBlueprint _blueprint;
        private Scene _generatedScene;

        [SetUp]
        public void SetUp()
        {
            _blueprint = MapSceneGenerator.CreateOrUpdateTestArenaBlueprint();
            _generatedScene = MapSceneGenerator.BuildSceneFromBlueprint(_blueprint, MapSceneGenerator.TestArenaScenePath, saveScene: true);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void Generator_BuildsExactSection4Hierarchy_AndPreservesPropsManual()
        {
            string[] requiredRoots = { "_Map", "_Geo", "_Props", "_Lighting", "_Traversal", "_Gameplay", "_Nav", "_Audio" };
            for (int i = 0; i < requiredRoots.Length; i++)
            {
                Assert.IsNotNull(GameObject.Find(requiredRoots[i]), $"Missing required Section 4 root '{requiredRoots[i]}'.");
            }

            Assert.IsNotNull(Object.FindFirstObjectByType<MapDefinition>(), "_Map must hold MapDefinition.");
            Assert.IsNotNull(Object.FindFirstObjectByType<NavMeshSurface>(), "_Nav must hold NavMeshSurface.");
            Assert.GreaterOrEqual(Object.FindObjectsByType<NavMeshLink>(FindObjectsSortMode.None).Length, 2, "_Traversal must contain NavMeshLinks.");

            GameObject gameplay = GameObject.Find("_Gameplay");
            Assert.IsNotNull(gameplay.transform.Find("Spawns/Core"));
            Assert.IsNotNull(gameplay.transform.Find("Spawns/Full"));
            Assert.IsNotNull(gameplay.transform.Find("Objectives/Core"));
            Assert.IsNotNull(gameplay.transform.Find("Objectives/Full"));
            Assert.IsNotNull(gameplay.transform.Find("Boundaries"));

            // Add a sentinel under _Props/Manual, save, regenerate, and confirm preservation.
            GameObject manual = GameObject.Find("_Props/Manual");
            Assert.IsNotNull(manual);
            var sentinel = new GameObject("ManualSentinelProp");
            sentinel.transform.SetParent(manual.transform, false);
            sentinel.transform.position = new Vector3(1f, 2f, 3f);
            EditorSceneManager.SaveScene(_generatedScene, MapSceneGenerator.TestArenaScenePath);

            MapSceneGenerator.BuildSceneFromBlueprint(_blueprint, MapSceneGenerator.TestArenaScenePath, saveScene: true);
            GameObject foundSentinel = GameObject.Find("_Props/Manual/ManualSentinelProp");
            Assert.IsNotNull(foundSentinel, "_Props/Manual and its children must be preserved across regeneration.");
            Assert.AreEqual(new Vector3(1f, 2f, 3f), foundSentinel.transform.position);
        }

        [Test]
        public void MapTest1_EverySpawnAndObjective_IsOnNavMesh()
        {
            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            Assert.IsNotNull(mapDef);

            MapLayout[] layouts = { MapLayout.Core, MapLayout.Full };
            for (int l = 0; l < layouts.Length; l++)
            {
                MapLayout layout = layouts[l];
                var points = new List<Vector3>();
                mapDef.CopyAlphaHomeSpawns(layout, points);
                mapDef.CopyBravoHomeSpawns(layout, points);
                mapDef.CopyAlphaFlipSpawns(layout, points);
                mapDef.CopyBravoFlipSpawns(layout, points);
                mapDef.CopyFfaSpawns(layout, points);

                for (int i = 0; i < points.Count; i++)
                {
                    bool onNav = NavMesh.SamplePosition(points[i], out _, 1.5f, NavMesh.AllAreas);
                    Assert.IsTrue(onNav, $"Layout {layout} spawn #{i} at {points[i]} is not on the NavMesh.");
                }

                var objs = new List<Vector3>();
                mapDef.CopyCapturePoints(layout, objs);
                Assert.GreaterOrEqual(objs.Count, 3, $"Layout {layout} must have 3 Domination objectives.");
                for (int o = 0; o < objs.Count; o++)
                {
                    bool onNav = NavMesh.SamplePosition(objs[o], out _, 2.5f, NavMesh.AllAreas);
                    Assert.IsTrue(onNav, $"Layout {layout} objective #{o} at {objs[o]} is not on the NavMesh.");
                }
            }
        }

        [Test]
        public void MapTest2_EveryObjective_ReachableFromBothHomes_Within8Percent()
        {
            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            var alphaSpawns = new List<Vector3>();
            var bravoSpawns = new List<Vector3>();
            var objectives = new List<Vector3>();
            mapDef.CopyAlphaHomeSpawns(MapLayout.Core, alphaSpawns);
            mapDef.CopyBravoHomeSpawns(MapLayout.Core, bravoSpawns);
            mapDef.CopyCapturePoints(MapLayout.Core, objectives);

            Vector3 alphaOrigin = AveragePoint(alphaSpawns);
            Vector3 bravoOrigin = AveragePoint(bravoSpawns);

            for (int i = 0; i < objectives.Count; i++)
            {
                float alphaLen = ComputeNavPathLength(alphaOrigin, objectives[i]);
                float bravoLen = ComputeNavPathLength(bravoOrigin, objectives[i]);

                Assert.Greater(alphaLen, 0f, $"Objective #{i} must be reachable from Alpha home.");
                Assert.Greater(bravoLen, 0f, $"Objective #{i} must be reachable from Bravo home.");

                float maxLen = Mathf.Max(alphaLen, bravoLen);
                float diffRatio = Mathf.Abs(alphaLen - bravoLen) / maxLen;
                Assert.LessOrEqual(diffRatio, 0.08f, $"Objective #{i} path asymmetry {diffRatio * 100f:F1}% exceeds 8% (Alpha={alphaLen:F1}m, Bravo={bravoLen:F1}m).");
            }
        }

        [Test]
        public void MapTest3_NoHomeSpawn_HasLineOfSightToEnemyHomeSpawn()
        {
            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            var alphaSpawns = new List<Vector3>();
            var bravoSpawns = new List<Vector3>();
            mapDef.CopyAlphaHomeSpawns(MapLayout.Core, alphaSpawns);
            mapDef.CopyBravoHomeSpawns(MapLayout.Core, bravoSpawns);

            for (int a = 0; a < alphaSpawns.Count; a++)
            {
                Vector3 aEye = alphaSpawns[a] + Vector3.up * 1.5f;
                for (int b = 0; b < bravoSpawns.Count; b++)
                {
                    Vector3 bEye = bravoSpawns[b] + Vector3.up * 1.5f;
                    bool blocked = Physics.Linecast(aEye, bEye, ~0, QueryTriggerInteraction.Ignore);
                    Assert.IsTrue(blocked, $"Alpha spawn {a} ({alphaSpawns[a]}) has unobstructed LOS to Bravo spawn {b} ({bravoSpawns[b]}).");
                }
            }
        }

        [Test]
        public void MapTest4_EveryWalkableTierAboveL0_HasAtLeastTwoIndependentWalkingRoutes()
        {
            // Verify blueprint ramps independently connect L0 -> L1 from distinct horizontal approaches.
            int distinctWalkingRoutesToL1 = 0;
            var rampBasePositions = new List<Vector3>();
            for (int i = 0; i < _blueprint.ramps.Count; i++)
            {
                MapRampDef r = _blueprint.ramps[i];
                Assert.LessOrEqual(r.SlopeDegrees, MapBlueprint.MaxRampSlopeDegrees + 0.01f, $"Ramp '{r.name}' exceeds 35 deg.");

                bool crossesTier = (r.start.y < 1.0f && r.end.y >= 3.5f) || (r.end.y < 1.0f && r.start.y >= 3.5f);
                if (!crossesTier) continue;

                Vector3 basePt = r.start.y < r.end.y ? r.start : r.end;
                bool independent = true;
                for (int j = 0; j < rampBasePositions.Count; j++)
                {
                    if (Vector3.Distance(basePt, rampBasePositions[j]) < 8.0f)
                    {
                        independent = false;
                        break;
                    }
                }

                if (independent)
                {
                    rampBasePositions.Add(basePt);
                    distinctWalkingRoutesToL1++;
                }
            }

            Assert.GreaterOrEqual(distinctWalkingRoutesToL1, 2, "L1 must have at least 2 independent walking routes from L0.");
        }

        [Test]
        public void MapTest5_SightlinesOver40m_OccurOnlyInNamedPowerPositions()
        {
            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            var l0Samples = new List<Vector3>();
            for (int x = -32; x <= 32; x += 16)
            {
                for (int z = -20; z <= 20; z += 10)
                {
                    Vector3 pt = new Vector3(x, 1.5f, z);
                    if (mapDef.IsPointInPowerPosition(pt)) continue;
                    if (Physics.CheckSphere(pt, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    l0Samples.Add(pt);
                }
            }

            for (int i = 0; i < l0Samples.Count; i++)
            {
                for (int j = i + 1; j < l0Samples.Count; j++)
                {
                    float dist = Vector3.Distance(l0Samples[i], l0Samples[j]);
                    if (dist <= 40.0f) continue;

                    bool blocked = Physics.Linecast(l0Samples[i], l0Samples[j], ~0, QueryTriggerInteraction.Ignore);
                    Assert.IsTrue(
                        blocked,
                        $"Unobstructed non-power-position sightline of {dist:F1}m found between {l0Samples[i]} and {l0Samples[j]}.");
                }
            }
        }

        [Test]
        public void MapTest6_FirstContactPathTime_IsMeasuredWithinRange()
        {
            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            var alphaSpawns = new List<Vector3>();
            var bravoSpawns = new List<Vector3>();
            mapDef.CopyAlphaHomeSpawns(MapLayout.Core, alphaSpawns);
            mapDef.CopyBravoHomeSpawns(MapLayout.Core, bravoSpawns);

            float homeToHomeMeters = ComputeNavPathLength(AveragePoint(alphaSpawns), AveragePoint(bravoSpawns));
            Assert.Greater(homeToHomeMeters, 0f, "Homes must be connected on NavMesh.");

            // Walked contact happens when two teams meet halfway at 7.0 m/s walk (or 9.5 m/s sprint).
            float contactWalkSec = (homeToHomeMeters * 0.5f) / 7.0f;
            float contactSprintSec = (homeToHomeMeters * 0.5f) / 9.5f;
            Debug.Log($"[MapTest6] MP_TestArena home-to-home={homeToHomeMeters:F1}m, contactWalk={contactWalkSec:F2}s, contactSprint={contactSprintSec:F2}s");

            Assert.GreaterOrEqual(contactWalkSec, 3.0f);
            Assert.LessOrEqual(contactWalkSec, 12.0f);
        }

        [Test]
        public void Phase1_Boundaries_KillVolumeAndSoftBoundaryTimeout()
        {
            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            var rtGo = new GameObject("Runtime");
            ArenaMatchRuntime runtime = rtGo.AddComponent<ArenaMatchRuntime>();
            runtime.InitializeForModeAndLayout(GameMode.TeamDeathmatch, MapLayout.Core, mapDef.MapId);
            ArenaMatchRuntime.LocalPlayerInvincible = false;

            // Outside soft boundary triggers warning, then kills after 5.0s.
            Vector3 outsidePos = new Vector3(120f, 0f, 0f);
            runtime.EvaluatePlayerBoundaries(mapDef, outsidePos, 0.1f);
            Assert.IsTrue(runtime.SoftBoundaryWarningActive);
            Assert.AreEqual(5.0f, runtime.SoftBoundaryRemainingSec, 0.01f);

            runtime.EvaluatePlayerBoundaries(mapDef, outsidePos, 2.5f);
            Assert.Greater(runtime.LocalHealth, 0f);

            // Re-entering clears warning.
            runtime.EvaluatePlayerBoundaries(mapDef, Vector3.zero, 0.1f);
            Assert.IsFalse(runtime.SoftBoundaryWarningActive);

            // Staying outside full 5.0s kills player.
            runtime.EvaluatePlayerBoundaries(mapDef, outsidePos, 0.1f);
            runtime.EvaluatePlayerBoundaries(mapDef, outsidePos, 5.1f);
            Assert.AreEqual(0f, runtime.LocalHealth, 0.001f);

            // Below kill volume kills immediately.
            runtime.InitializeForModeAndLayout(GameMode.TeamDeathmatch, MapLayout.Core, mapDef.MapId);
            runtime.EvaluatePlayerBoundaries(mapDef, new Vector3(0f, mapDef.KillVolumeY - 2f, 0f), 0.1f);
            Assert.AreEqual(0f, runtime.LocalHealth, 0.001f);
        }

        private static float ComputeNavPathLength(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out NavMeshHit startHit, 3.0f, NavMesh.AllAreas)
                || !NavMesh.SamplePosition(to, out NavMeshHit endHit, 3.0f, NavMesh.AllAreas))
            {
                return -1f;
            }

            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(startHit.position, endHit.position, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete)
            {
                return -1f;
            }

            float length = 0f;
            Vector3[] corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                length += Vector3.Distance(corners[i - 1], corners[i]);
            }
            return length;
        }

        private static Vector3 AveragePoint(List<Vector3> points)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < points.Count; i++)
            {
                sum += points[i];
            }
            return points.Count > 0 ? sum / points.Count : Vector3.zero;
        }
    }
}
