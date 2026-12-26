using System.Collections.Generic;
using FPS.Core.Match;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanguardBreach.Editor;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class Phase6OptimizationTests
    {
        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void DistantBotThrottle_Uses5HzBeyond45Meters()
        {
            Assert.AreEqual(45.0f, BotCombatant.DistantAiDistanceMeters, 0.01f);
            Assert.AreEqual(0.20f, BotCombatant.DistantAiIntervalSeconds, 0.001f);
            Assert.IsFalse(BotCombatant.ShouldThrottleAiAtDistance(20f));
            Assert.IsFalse(BotCombatant.ShouldThrottleAiAtDistance(45f));
            Assert.IsTrue(BotCombatant.ShouldThrottleAiAtDistance(46f));
        }

        [Test]
        public void All4Maps_HaveWarfront8v8Spawns_AndStaticOccluderFlagsWork()
        {
            for (int i = 0; i < Phase6OptimizationBuilder.MpScenes.Length; i++)
            {
                var entry = Phase6OptimizationBuilder.MpScenes[i];
                EditorSceneManager.OpenScene(entry.ScenePath, OpenSceneMode.Single);
                MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
                Assert.IsNotNull(mapDef, $"MapDefinition missing in {entry.Name}.");

                var a = new List<Vector3>();
                var b = new List<Vector3>();
                var af = new List<Vector3>();
                var bf = new List<Vector3>();
                var ffa = new List<Vector3>();
                mapDef.CopyAlphaHomeSpawns(MapLayout.Warfront, a);
                mapDef.CopyBravoHomeSpawns(MapLayout.Warfront, b);
                mapDef.CopyAlphaFlipSpawns(MapLayout.Warfront, af);
                mapDef.CopyBravoFlipSpawns(MapLayout.Warfront, bf);
                mapDef.CopyFfaSpawns(MapLayout.Warfront, ffa);

                Assert.GreaterOrEqual(a.Count, 12, $"{entry.Name} Warfront Alpha home spawns < 12.");
                Assert.GreaterOrEqual(b.Count, 12, $"{entry.Name} Warfront Bravo home spawns < 12.");
                Assert.GreaterOrEqual(af.Count, 12, $"{entry.Name} Warfront Alpha flip spawns < 12.");
                Assert.GreaterOrEqual(bf.Count, 12, $"{entry.Name} Warfront Bravo flip spawns < 12.");
                Assert.GreaterOrEqual(ffa.Count, 40, $"{entry.Name} Warfront FFA spawns < 40.");

                int marked = Phase6OptimizationBuilder.MarkStaticOccludersInActiveScene();
                Assert.Greater(marked, 0, $"{entry.Name} should have static occluders under _Geo/_Props.");
            }
        }
    }
}
