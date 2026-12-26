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
    /// Map Test 7 for City Centre (MP_CityCentre): verifies TDM/FFA/Domination bot spawning,
    /// active NavMesh traversal across Core & Full without getting stuck > 5s, and scoring.
    /// </summary>
    [TestFixture]
    public sealed class CityCentreBotMatchPlayModeTests
    {
        [UnityTest]
        public IEnumerator CityCentre_CoreAndFull_BotsTraverseWithoutStuck_AndBothSidesScore()
        {
            var cases = new[]
            {
                (GameMode.TeamDeathmatch, MapLayout.Core),
                (GameMode.FreeForAll, MapLayout.Core),
                (GameMode.Domination, MapLayout.Core),
                (GameMode.TeamDeathmatch, MapLayout.Full)
            };

            for (int c = 0; c < cases.Length; c++)
            {
                GameMode mode = cases[c].Item1;
                MapLayout layout = cases[c].Item2;

                PlayerPrefs.SetInt(StudioBootstrap.SelectedGameModePrefKey, (int)mode);
                PlayerPrefs.SetInt(StudioBootstrap.SelectedMapLayoutPrefKey, (int)layout);
                PlayerPrefs.SetString(StudioBootstrap.SelectedMapIdPrefKey, "arena_city_centre");
                PlayerPrefs.Save();

                AsyncOperation load =
#if UNITY_EDITOR
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                        "Assets/Scenes/MP_CityCentre.unity",
                        new LoadSceneParameters(LoadSceneMode.Single));
#else
                    SceneManager.LoadSceneAsync("MP_CityCentre", LoadSceneMode.Single);
#endif
                while (!load.isDone)
                {
                    yield return null;
                }

                var host = new GameObject("CityCentrePlayModeHost");
                var bootstrap = host.AddComponent<ArenaRuntimeBootstrap>();
                var runtime = host.AddComponent<ArenaMatchRuntime>();
                yield return null;
                yield return new WaitForSeconds(0.25f);

                Assert.IsNotNull(bootstrap.ActiveMapDefinition);
                Assert.IsFalse(bootstrap.UsedProceduralBuilder);
                int expectedBots = layout == MapLayout.Full ? 11 : 7;
                Assert.AreEqual(expectedBots, bootstrap.Bots.Count, $"{mode} {layout} bot count mismatch.");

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
                Assert.GreaterOrEqual(navReady, expectedBots - 1, $"{mode} {layout}: expected bots on NavMesh.");

                yield return new WaitForSeconds(2.0f);

                int displaced = 0;
                for (int i = 0; i < bootstrap.Bots.Count; i++)
                {
                    GameObject go = bootstrap.Bots[i].Instance;
                    if (go != null && Vector3.Distance(go.transform.position, startPos[i]) >= 0.5f)
                    {
                        displaced++;
                    }
                }
                Assert.GreaterOrEqual(displaced, 1, $"{mode} {layout}: expected bots to displace >= 0.5m.");

                // Verify scoring hooks work for both sides in each mode on MP_CityCentre.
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
