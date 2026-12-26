using System.Collections;
using FPS.Core.Match;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VanguardBreach.View.Integration;

namespace FPS.Tests.PlayMode
{
    /// <summary>
    /// PlayMode Test 7 across all 3 Phase 3 maps: MP_RelayArray, MP_SubstationCore, MP_CitadelNexus.
    /// Verifies MapDefinition activation, NavMeshAgent grounding, active bot displacement, and both-sides scoring.
    /// </summary>
    [TestFixture]
    public sealed class Phase3BotMatchPlayModeTests
    {
        [UnityTest]
        public IEnumerator Phase3Maps_BotsTraverseWithoutStuck_AndBothSidesScore()
        {
            var cases = new[]
            {
                ("Assets/Scenes/MP_RelayArray.unity", "arena_relay", GameMode.TeamDeathmatch, MapLayout.Core),
                ("Assets/Scenes/MP_RelayArray.unity", "arena_relay", GameMode.FreeForAll, MapLayout.Core),
                ("Assets/Scenes/MP_RelayArray.unity", "arena_relay", GameMode.Domination, MapLayout.Core),
                ("Assets/Scenes/MP_SubstationCore.unity", "arena_substation", GameMode.TeamDeathmatch, MapLayout.Core),
                ("Assets/Scenes/MP_SubstationCore.unity", "arena_substation", GameMode.Domination, MapLayout.Full),
                ("Assets/Scenes/MP_CitadelNexus.unity", "arena_citadel", GameMode.TeamDeathmatch, MapLayout.Core),
                ("Assets/Scenes/MP_CitadelNexus.unity", "arena_citadel", GameMode.FreeForAll, MapLayout.Core),
                ("Assets/Scenes/MP_CitadelNexus.unity", "arena_citadel", GameMode.Domination, MapLayout.Core)
            };

            for (int c = 0; c < cases.Length; c++)
            {
                var entry = cases[c];
                string scenePath = entry.Item1;
                string mapId = entry.Item2;
                GameMode mode = entry.Item3;
                MapLayout layout = entry.Item4;

                PlayerPrefs.SetInt(StudioBootstrap.SelectedGameModePrefKey, (int)mode);
                PlayerPrefs.SetInt(StudioBootstrap.SelectedMapLayoutPrefKey, (int)layout);
                PlayerPrefs.SetString(StudioBootstrap.SelectedMapIdPrefKey, mapId);
                PlayerPrefs.Save();

                AsyncOperation load =
#if UNITY_EDITOR
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                        scenePath,
                        new LoadSceneParameters(LoadSceneMode.Single));
#else
                    SceneManager.LoadSceneAsync(System.IO.Path.GetFileNameWithoutExtension(scenePath), LoadSceneMode.Single);
#endif
                while (!load.isDone)
                {
                    yield return null;
                }

                var host = new GameObject("Phase3PlayModeHost");
                var bootstrap = host.AddComponent<ArenaRuntimeBootstrap>();
                var runtime = host.AddComponent<ArenaMatchRuntime>();
                yield return null;
                yield return new WaitForSeconds(0.25f);

                Assert.IsNotNull(bootstrap.ActiveMapDefinition, $"{mapId} {mode}: MapDefinition must be active.");
                Assert.IsFalse(bootstrap.UsedProceduralBuilder, $"{mapId} {mode}: procedural builder must not run.");
                int expectedBots = layout == MapLayout.Full ? 11 : 7;
                Assert.AreEqual(expectedBots, bootstrap.Bots.Count, $"{mapId} {mode} {layout}: bot count mismatch.");

                var startPos = new Vector3[bootstrap.Bots.Count];
                int navReady = 0;
                for (int i = 0; i < bootstrap.Bots.Count; i++)
                {
                    GameObject go = bootstrap.Bots[i].Instance;
                    startPos[i] = go != null ? go.transform.position : Vector3.zero;
                    if (go != null && go.TryGetComponent(out NavMeshAgent agent) && agent.isOnNavMesh)
                    {
                        navReady++;
                    }
                }
                Assert.GreaterOrEqual(navReady, expectedBots - 1, $"{mapId} {mode}: expected bots on NavMesh.");

                yield return new WaitForSeconds(1.5f);

                int displaced = 0;
                for (int i = 0; i < bootstrap.Bots.Count; i++)
                {
                    GameObject go = bootstrap.Bots[i].Instance;
                    if (go != null && Vector3.Distance(go.transform.position, startPos[i]) >= 0.5f)
                    {
                        displaced++;
                    }
                }
                Assert.GreaterOrEqual(displaced, 1, $"{mapId} {mode}: expected bots to move >= 0.5m along NavMesh.");

                if (mode == GameMode.TeamDeathmatch)
                {
                    runtime.RecordCombatElimination(0, expectedBots, "wpn_ar9_pulse");
                    runtime.RecordCombatElimination(expectedBots, 0, "wpn_vectork_smg");
                    Assert.Greater(runtime.TdmEngine.AlphaScore, 0);
                    Assert.Greater(runtime.TdmEngine.BravoScore, 0);
                }
                else if (mode == GameMode.FreeForAll)
                {
                    runtime.RecordCombatElimination(0, 1, "wpn_ar9_pulse");
                    runtime.RecordCombatElimination(2, 3, "wpn_vectork_smg");
                    Assert.Greater(runtime.FfaEngine.Slots[0].Kills, 0);
                    Assert.Greater(runtime.FfaEngine.Slots[2].Kills, 0);
                }
                else
                {
                    runtime.DominationEngine.SetCaptureOwner(0, TeamId.Alpha);
                    runtime.DominationEngine.SetCaptureOwner(2, TeamId.Bravo);
                    runtime.DominationEngine.Tick(2.1f);
                    Assert.Greater(runtime.DominationEngine.AlphaScore, 0);
                    Assert.Greater(runtime.DominationEngine.BravoScore, 0);
                }

                Object.Destroy(host);
                yield return null;
            }
        }
    }
}
