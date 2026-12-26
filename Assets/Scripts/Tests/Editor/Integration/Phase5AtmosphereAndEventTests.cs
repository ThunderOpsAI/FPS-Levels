using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanguardBreach.Editor;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class Phase5AtmosphereAndEventTests
    {
        private static readonly string[] MapIds =
        {
            "arena_city_centre",
            "arena_relay",
            "arena_substation",
            "arena_citadel"
        };

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void All4Maps_HaveDistinctMoodsFogColors_AndTimedEvents()
        {
            var eventTypes = new HashSet<MapTimedEventType>();
            var fogColors = new HashSet<string>();

            foreach (string id in MapIds)
            {
                MapAtmosphereProfile p = MapAtmosphereAndEventController.GetProfileForMap(id);
                Assert.AreEqual(id, p.mapId);
                Assert.AreEqual(220f, p.cameraFarClip, 0.01f);
                Assert.GreaterOrEqual(p.eventWarningSec, 5f, $"{id} warning lead must be >= 5s.");
                Assert.IsTrue(eventTypes.Add(p.eventType), $"Duplicate eventType for {id}.");
                Assert.IsTrue(fogColors.Add(ColorUtility.ToHtmlStringRGB(p.fogColor)), $"Duplicate fogColor for {id}.");
            }
        }

        [TestCase("arena_city_centre")]
        [TestCase("arena_relay")]
        [TestCase("arena_substation")]
        [TestCase("arena_citadel")]
        public void TimedEventStateMachine_WarnsAt5Seconds_Activates_AndResets(string mapId)
        {
            var go = new GameObject("TestEventCtrl");
            var ctrl = go.AddComponent<MapAtmosphereAndEventController>();
            ctrl.Initialize(mapId, applySceneAtmosphere: false);

            Assert.AreEqual(MapTimedEventState.Idle, ctrl.State);
            Assert.AreEqual(0, ctrl.EventCount);

            float interval = ctrl.Profile.eventIntervalSec;
            float warnLead = ctrl.Profile.eventWarningSec;

            // Advance into warning window
            ctrl.Tick(interval - warnLead + 0.5f);
            Assert.AreEqual(MapTimedEventState.Warning, ctrl.State);
            Assert.Greater(ctrl.WarningSecondsRemaining, 0f);
            StringAssert.Contains("IN ", ctrl.CurrentEventLabel);

            // Advance into active window
            ctrl.Tick(warnLead);
            Assert.AreEqual(MapTimedEventState.Active, ctrl.State);
            Assert.AreEqual(1, ctrl.EventCount);
            if (mapId == "arena_substation")
            {
                Assert.IsTrue(ctrl.IsTunnelHazardActive);
            }

            // Advance past active window -> back to Idle
            ctrl.Tick(ctrl.Profile.eventActiveSec + 1f);
            Assert.AreEqual(MapTimedEventState.Idle, ctrl.State);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void MinimapWorldToNormalized_ProjectsAndClampsCorrectly()
        {
            var bounds = new Bounds(Vector3.zero, new Vector3(280f, 32f, 228f));
            Vector2 center = MapMinimapOverlay.WorldToNormalized(Vector3.zero, bounds);
            Assert.AreEqual(0.5f, center.x, 0.001f);
            Assert.AreEqual(0.5f, center.y, 0.001f);

            Vector2 clamped = MapMinimapOverlay.WorldToNormalized(new Vector3(500f, 0f, -500f), bounds);
            Assert.AreEqual(1f, clamped.x, 0.001f);
            Assert.AreEqual(0f, clamped.y, 0.001f);
        }

        [Test]
        public void ApplyPhase5Atmosphere_KeepsSingleDirectionalSun_And220mFarClip()
        {
            for (int i = 0; i < Phase5AtmosphereBuilder.AllMaps.Length; i++)
            {
                var m = Phase5AtmosphereBuilder.AllMaps[i];
                Phase5AtmosphereBuilder.ApplyToScene(m.MapId, m.ScenePath, saveScene: true);

                MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
                Assert.IsNotNull(mapDef);
                Assert.AreEqual(220f, mapDef.CameraFarClip, 0.01f);

                Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                int dirCount = 0;
                for (int l = 0; l < lights.Length; l++)
                {
                    if (lights[l] != null && lights[l].type == LightType.Directional) dirCount++;
                }
                Assert.LessOrEqual(dirCount, 1, $"{m.MapId} must have at most 1 directional sun light.");
            }
        }
    }
}
