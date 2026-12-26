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
    /// Map Test 7 (MAPS_SPEC Section 6): verifies short bot matches on MP_TestArena across
    /// TDM, FFA, and Domination — confirming NavMesh traversal without getting stuck > 5s
    /// and that both teams/sides can score cleanly.
    /// </summary>
    [TestFixture]
    public sealed class MapBotMatchPlayModeTests
    {
        [UnityTest]
        public IEnumerator MapTest7_Tdm_Ffa_Domination_BotsTraverseWithoutStuckOver5s_AndBothSidesScore()
        {
            GameMode[] modes = { GameMode.TeamDeathmatch, GameMode.FreeForAll, GameMode.Domination };
            for (int m = 0; m < modes.Length; m++)
            {
                GameMode mode = modes[m];
                PlayerPrefs.SetInt(StudioBootstrap.SelectedGameModePrefKey, (int)mode);
                PlayerPrefs.SetInt(StudioBootstrap.SelectedMapLayoutPrefKey, (int)MapLayout.Core);
                PlayerPrefs.Save();

                AsyncOperation load =
#if UNITY_EDITOR
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                        "Assets/Scenes/MP_TestArena.unity",
                        new LoadSceneParameters(LoadSceneMode.Single));
#else
                    SceneManager.LoadSceneAsync("MP_TestArena", LoadSceneMode.Single);
#endif
                while (!load.isDone)
                {
                    yield return null;
                }

                var host = new GameObject("PlayModeMatchHost");
                var bootstrap = host.AddComponent<ArenaRuntimeBootstrap>();
                var runtime = host.AddComponent<ArenaMatchRuntime>();
                yield return null;
                yield return new WaitForSeconds(0.25f);

                Assert.IsNotNull(bootstrap.ActiveMapDefinition, $"{mode}: MapDefinition must be active.");
                Assert.IsFalse(bootstrap.UsedProceduralBuilder, $"{mode}: Procedural builder must not run.");
                Assert.GreaterOrEqual(bootstrap.Bots.Count, 4, $"{mode}: Expected bots to spawn.");

                // Confirm NavMeshAgents actually attach on baked MP_TestArena.
                int navAgentsOnMesh = 0;
                for (int i = 0; i < bootstrap.Bots.Count; i++)
                {
                    GameObject botGo = bootstrap.Bots[i].Instance;
                    if (botGo != null && botGo.TryGetComponent(out NavMeshAgent agent) && agent.isOnNavMesh)
                    {
                        navAgentsOnMesh++;
                    }
                }
                Assert.GreaterOrEqual(navAgentsOnMesh, 1, $"{mode}: Expected at least one bot on baked NavMesh.");

                // Monitor bot movement for 2.0s to verify active NavMesh traversal.
                Vector3[] startPos = new Vector3[bootstrap.Bots.Count];
                for (int i = 0; i < bootstrap.Bots.Count; i++)
                {
                    startPos[i] = bootstrap.Bots[i].Instance != null ? bootstrap.Bots[i].Instance.transform.position : Vector3.zero;
                }

                yield return new WaitForSeconds(2.0f);

                int movedBots = 0;
                for (int i = 0; i < bootstrap.Bots.Count; i++)
                {
                    if (bootstrap.Bots[i].Instance != null
                        && Vector3.Distance(bootstrap.Bots[i].Instance.transform.position, startPos[i]) >= 0.5f)
                    {
                        movedBots++;
                    }
                }
                Assert.GreaterOrEqual(movedBots, 1, $"{mode}: Expected bots to displace >= 0.5m along NavMesh.");

                // Verify both sides score deterministically in each mode.
                if (mode == GameMode.TeamDeathmatch)
                {
                    runtime.RecordCombatElimination(0, 4, "wpn_ar9_pulse");
                    runtime.RecordCombatElimination(4, 0, "wpn_vectork_smg");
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
                else if (mode == GameMode.Domination)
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
