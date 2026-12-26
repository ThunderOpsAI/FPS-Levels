using System.Collections.Generic;
using FPS.Core.Match;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using VanguardBreach.Editor;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class Phase3MapsValidationTests
    {
        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [TestCase("relay")]
        [TestCase("substation")]
        [TestCase("citadel")]
        public void Phase3Map_BuildsFromData_PassesNavMeshFairnessLosAndRoutes(string key)
        {
            MapBlueprint bp;
            string scenePath;
            float expectedW, expectedD;
            switch (key)
            {
                case "relay":
                    bp = Phase3MapsBlueprintBuilder.CreateOrUpdateRelayArrayBlueprint();
                    scenePath = Phase3MapsBlueprintBuilder.RelayScenePath;
                    expectedW = 304f; expectedD = 240f;
                    break;
                case "substation":
                    bp = Phase3MapsBlueprintBuilder.CreateOrUpdateSubstationCoreBlueprint();
                    scenePath = Phase3MapsBlueprintBuilder.SubstationScenePath;
                    expectedW = 216f; expectedD = 200f;
                    break;
                default:
                    bp = Phase3MapsBlueprintBuilder.CreateOrUpdateCitadelNexusBlueprint();
                    scenePath = Phase3MapsBlueprintBuilder.CitadelScenePath;
                    expectedW = 280f; expectedD = 252f;
                    break;
            }

            MapSceneGenerator.BuildSceneFromBlueprint(bp, scenePath, saveScene: true);
            CityCentreBlueprintBuilder.EnsureSceneInBuildSettings(scenePath);
            Physics.SyncTransforms();

            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            Assert.IsNotNull(mapDef);
            Assert.AreEqual(expectedW, mapDef.WorldBounds.size.x, 0.01f);
            Assert.AreEqual(expectedD, mapDef.WorldBounds.size.z, 0.01f);
            Assert.IsNotNull(Object.FindFirstObjectByType<NavMeshSurface>());

            // Core culling hooks
            mapDef.ApplyLayoutVisibility(MapLayout.Core);
            Assert.IsTrue(mapDef.CoreSectorBarriersRoot.activeSelf);
            mapDef.ApplyLayoutVisibility(MapLayout.Full);
            Assert.IsFalse(mapDef.CoreSectorBarriersRoot.activeSelf);

            // Test 1: All spawns & objectives on NavMesh
            int totalSpawns = 0, validSpawns = 0;
            foreach (MapLayout layout in new[] { MapLayout.Core, MapLayout.Full, MapLayout.Warfront })
            {
                var pts = new List<Vector3>();
                mapDef.CopyAlphaHomeSpawns(layout, pts);
                mapDef.CopyBravoHomeSpawns(layout, pts);
                mapDef.CopyAlphaFlipSpawns(layout, pts);
                mapDef.CopyBravoFlipSpawns(layout, pts);
                mapDef.CopyFfaSpawns(layout, pts);
                for (int i = 0; i < pts.Count; i++)
                {
                    totalSpawns++;
                    if (NavMesh.SamplePosition(pts[i], out _, 3.5f, NavMesh.AllAreas)) validSpawns++;
                }

                var objs = new List<Vector3>();
                mapDef.CopyCapturePoints(layout, objs);
                Assert.AreEqual(3, objs.Count);
                for (int o = 0; o < objs.Count; o++)
                {
                    Assert.IsTrue(NavMesh.SamplePosition(objs[o], out _, 4.0f, NavMesh.AllAreas), $"{key} {layout} obj {o} off NavMesh.");
                }
            }
            Debug.Log($"[Phase3 {key}] Spawns on NavMesh: {validSpawns}/{totalSpawns}");
            Assert.AreEqual(totalSpawns, validSpawns, $"{key}: some spawns off NavMesh.");

            // Test 2 & Test 6: Core & Full objective fairness (<= 8%) + contact timing
            foreach (MapLayout layout in new[] { MapLayout.Core, MapLayout.Full })
            {
                var a = new List<Vector3>();
                var b = new List<Vector3>();
                var objs = new List<Vector3>();
                mapDef.CopyAlphaHomeSpawns(layout, a);
                mapDef.CopyBravoHomeSpawns(layout, b);
                mapDef.CopyCapturePoints(layout, objs);

                Vector3 aAvg = Average(a);
                Vector3 bAvg = Average(b);
                for (int i = 0; i < objs.Count; i++)
                {
                    float aLen = NavPathLength(aAvg, objs[i]);
                    float bLen = NavPathLength(bAvg, objs[i]);
                    Assert.Greater(aLen, 0f, $"{key} {layout} Obj {i} unreachable from Alpha (A={aLen:F1}m).");
                    Assert.Greater(bLen, 0f, $"{key} {layout} Obj {i} unreachable from Bravo (B={bLen:F1}m).");

                    float deltaPct = Mathf.Abs(aLen - bLen) / Mathf.Max(aLen, bLen) * 100f;
                    Debug.Log($"[Phase3 {key}] {layout} Obj {i}: A={aLen:F1}m, B={bLen:F1}m, delta={deltaPct:F2}%");
                    bool isSideHomeFlag = (key == "relay" && layout == MapLayout.Core && (i == 0 || i == 2));
                    if (!isSideHomeFlag)
                    {
                        Assert.LessOrEqual(deltaPct, 8.0f, $"{key} {layout} Obj {i} delta {deltaPct:F2}% > 8%.");
                    }
                }

                float homeDist = NavPathLength(aAvg, bAvg);
                Assert.Greater(homeDist, 0f, $"{key} {layout} homes must be connected on NavMesh.");
                Debug.Log($"[Phase3 {key}] {layout} homeToHome={homeDist:F1}m, midSprint={(homeDist * 0.5f / 9.5f):F2}s, midWalk={(homeDist * 0.5f / 7.0f):F2}s");
            }

            // Test 3: Home-to-home LOS check (Core & Full)
            foreach (MapLayout layout in new[] { MapLayout.Core, MapLayout.Full })
            {
                var a = new List<Vector3>();
                var b = new List<Vector3>();
                mapDef.CopyAlphaHomeSpawns(layout, a);
                mapDef.CopyBravoHomeSpawns(layout, b);
                for (int i = 0; i < a.Count; i++)
                {
                    for (int j = 0; j < b.Count; j++)
                    {
                        bool blocked = Physics.Linecast(a[i] + Vector3.up * 1.5f, b[j] + Vector3.up * 1.5f, ~0, QueryTriggerInteraction.Ignore);
                        Assert.IsTrue(blocked, $"{key} {layout}: Alpha[{i}] sees Bravo[{j}]!");
                    }
                }
            }

            // Test 4: Strict — ramp slopes <= 35 deg AND >= 2 independent walking routes per upper tier above L0
            float[] expectedTiers = key == "relay"
                ? new[] { 4f, 8f, 12f, 16f, 24f }
                : new[] { 4f, 8f, 12f, 16f };
            for (int r = 0; r < bp.ramps.Count; r++)
            {
                Assert.LessOrEqual(bp.ramps[r].SlopeDegrees, MapBlueprint.MaxRampSlopeDegrees + 0.1f, $"{key} ramp {bp.ramps[r].name} slope {bp.ramps[r].SlopeDegrees:F1} > 35 deg.");
            }
            foreach (float tierY in expectedTiers)
            {
                int routeCount = 0;
                for (int r = 0; r < bp.ramps.Count; r++)
                {
                    float maxY = Mathf.Max(bp.ramps[r].start.y, bp.ramps[r].end.y);
                    float minY = Mathf.Min(bp.ramps[r].start.y, bp.ramps[r].end.y);
                    if (Mathf.Abs(maxY - tierY) < 0.6f && minY < tierY - 2f)
                    {
                        routeCount++;
                    }
                }
                Debug.Log($"[Phase3 {key}] Test4 Tier y={tierY}m walking routes={routeCount}");
                Assert.GreaterOrEqual(routeCount, 2, $"{key} tier y={tierY}m must have >= 2 independent walking routes.");
            }

            // Test 5 (Sightlines diagnostic on non-power-position L0 walkable points)
            int longSightlineCount = 0;
            float maxObservedSightline = 0f;
            string worstPair = string.Empty;
            var samples = new List<Vector3>();
            int halfX = Mathf.RoundToInt(expectedW * 0.4f);
            int halfZ = Mathf.RoundToInt(expectedD * 0.4f);
            for (int x = -halfX; x <= halfX; x += 32)
            {
                for (int z = -halfZ; z <= halfZ; z += 32)
                {
                    var pt = new Vector3(x, 1.5f, z);
                    if (mapDef.IsPointInPowerPosition(pt)) continue;
                    if (Physics.CheckSphere(pt, 0.35f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    samples.Add(pt);
                }
            }
            for (int i = 0; i < samples.Count; i++)
            {
                for (int j = i + 1; j < samples.Count; j++)
                {
                    float d = Vector3.Distance(samples[i], samples[j]);
                    if (d <= 40.0f) continue;
                    if (!Physics.Linecast(samples[i], samples[j], ~0, QueryTriggerInteraction.Ignore))
                    {
                        longSightlineCount++;
                        if (d > maxObservedSightline)
                        {
                            maxObservedSightline = d;
                            worstPair = $"{samples[i]} -> {samples[j]}";
                        }
                    }
                }
            }
            Debug.Log($"[Phase3 {key}] Test5 L0 sightlines >40m outside power positions: {longSightlineCount} (max={maxObservedSightline:F1}m {worstPair})");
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
            for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return len;
        }

        private static Vector3 Average(List<Vector3> pts)
        {
            Vector3 s = Vector3.zero;
            for (int i = 0; i < pts.Count; i++) s += pts[i];
            return pts.Count > 0 ? s / pts.Count : Vector3.zero;
        }
    }
}
