using System.Collections.Generic;
using FPS.Core.Match;
using FPS.Core.Story;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class Level3WorldBuilderTests
    {
        private const float MinBoundX = -130f;
        private const float MaxBoundX = 130f;
        private const float MinBoundZ = -100f;
        private const float MaxBoundZ = 100f;
        private const float BoundsEpsilon = 0.05f;

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void BuildLevel3_CreatesAllFiveZonesAndValidActorsWithinBounds()
        {
            ArenaLevelBuilder.BuildOutput output = ArenaLevelBuilder.Build(130f, GameMode.Story, storyMissionIndex: 2);

            GameObject basinRoot = GameObject.Find("L3_IronSpire_Basin");
            Assert.IsNotNull(basinRoot, "Expected L3_IronSpire_Basin root.");
            Assert.IsNotNull(GameObject.Find("L3_Floor"), "Expected L3_Floor.");

            // Explicitly verify all 5 story zone roots exist
            string[] expectedZones =
            {
                "CrashSite",
                "TheNarrows",
                "CollapsedViaduct",
                "SubstationBastion",
                "ConvoyGate"
            };
            Assert.AreEqual(5, output.Level3ZoneRoots.Count, "Expected 5 Level 3 zone roots in BuildOutput.");

            foreach (string zoneName in expectedZones)
            {
                GameObject zone = GameObject.Find(zoneName);
                Assert.IsNotNull(zone, $"Expected zone root '{zoneName}'.");

                Collider[] zoneColliders = zone.GetComponentsInChildren<Collider>(true);
                Assert.Greater(zoneColliders.Length, 0, $"Zone '{zoneName}' must contain colliders.");

                foreach (Collider col in zoneColliders)
                {
                    if (col == null) continue;
                    AssertBoundsInsideBasin(col.bounds, $"Zone '{zoneName}' collider '{col.name}'");
                }
            }

            // Floor & perimeter walls must span 260m x 200m and have colliders + renderers
            GameObject floor = GameObject.Find("L3_Floor");
            Assert.IsNotNull(floor.GetComponent<Collider>(), "L3_Floor must have a collider.");
            Assert.IsNotNull(floor.GetComponent<Renderer>(), "L3_Floor must have a renderer.");
            Assert.AreEqual(260f, floor.transform.localScale.x, 0.01f, "Expected 260m width.");
            Assert.AreEqual(200f, floor.transform.localScale.z, 0.01f, "Expected 200m depth.");

            string[] walls = { "L3_Wall_West", "L3_Wall_East", "L3_Wall_South", "L3_Wall_North" };
            foreach (string wallName in walls)
            {
                GameObject wall = GameObject.Find(wallName);
                Assert.IsNotNull(wall, $"Expected perimeter wall '{wallName}'.");
                Assert.IsNotNull(wall.GetComponent<Collider>(), $"Wall '{wallName}' must have a collider.");
                Assert.IsNotNull(wall.GetComponent<Renderer>(), $"Wall '{wallName}' must have a renderer.");
            }

            // Verify every collider inside the entire basin stays within [-130, 130] x [-100, 100]
            foreach (Collider col in basinRoot.GetComponentsInChildren<Collider>(true))
            {
                if (col == null) continue;
                AssertBoundsInsideBasin(col.bounds, $"Basin collider '{col.name}'");
            }

            // Objective actors
            Assert.AreEqual(2, output.Level3Generators.Count, "Expected Generator Alpha and Generator Beta.");
            foreach (Level3GeneratorActor gen in output.Level3Generators)
            {
                Assert.IsNotNull(gen);
                Assert.IsNotNull(gen.GetComponent<Collider>(), $"Generator '{gen.name}' must have a collider.");
                Assert.IsNotNull(gen.GetComponentInChildren<Renderer>(true), $"Generator '{gen.name}' must have a renderer.");
                Assert.AreEqual(100f, gen.Health, 0.01f);
            }

            Assert.IsNotNull(output.Level3BeaconTerminal, "Expected central Reinforcement Beacon terminal.");
            Assert.IsTrue(output.Level3BeaconTerminal.IsInteractable);
            Assert.IsNotNull(output.Level3ArmouryTerminal, "Expected Armoury Resupply Terminal in TheNarrows.");
            Assert.IsNotNull(output.Level3ConvoyGate, "Expected Zone 5 Convoy Gate actor.");
            Assert.IsFalse(output.Level3ConvoyGate.IsUnlocked, "Convoy Gate must start locked.");
            Assert.IsNotNull(output.Level3ConvoyGate.Door, "Convoy Gate must wrap an ArenaDoor.");
            Assert.IsTrue(output.Level3ConvoyGate.Door.IsSealed, "Convoy Gate ArenaDoor must start sealed.");

            Assert.GreaterOrEqual(output.AlphaSpawns.Count, 1);
            Assert.GreaterOrEqual(output.BravoSpawns.Count, 1);
        }

        [Test]
        public void Level3Actors_GeneratorDamageAndConvoyGateUnlock_WorkProperly()
        {
            ArenaLevelBuilder.BuildOutput output = ArenaLevelBuilder.Build(130f, GameMode.Story, storyMissionIndex: 2);

            Level3GeneratorActor alpha = output.Level3Generators[0];
            bool destroyed = false;
            float totalDamage = 0f;
            alpha.SetCallbacks((_, dmg) => totalDamage += dmg, _ => destroyed = true);

            alpha.ApplyDamage(45f);
            Assert.AreEqual(45f, totalDamage, 0.01f);
            Assert.AreEqual(55f, alpha.Health, 0.01f);
            Assert.IsFalse(destroyed);

            alpha.ApplyDamage(40f); // drops to 15% (critical)
            Assert.IsFalse(destroyed);
            alpha.ApplyDamage(20f); // drops to 0%
            Assert.IsTrue(destroyed);
            Assert.IsTrue(alpha.IsDestroyed);

            alpha.RestoreHealth(80f);
            Assert.IsFalse(alpha.IsDestroyed);
            Assert.AreEqual(80f, alpha.Health, 0.01f);

            // Convoy Gate starts locked, unlocks cleanly, fires exit callback once
            Level3ConvoyGateActor gate = output.Level3ConvoyGate;
            Assert.IsFalse(gate.TryTriggerExit());
            bool exitFired = false;
            gate.SetExitCallback(_ => exitFired = true);
            gate.UnlockAndOpen();
            Assert.IsTrue(gate.IsUnlocked);
            Assert.IsTrue(gate.TryTriggerExit());
            Assert.IsTrue(exitFired);
            Assert.IsFalse(gate.TryTriggerExit(), "Exit callback must only fire once.");
        }

        [Test]
        public void Level3EncounterDirector_NeverExceedsMaxActiveLiveBots()
        {
            var director = new Level3EncounterDirector();
            var spawned = new List<Vector3>();

            // Wave 3 asks for up to 8 with 0 live -> spawns 8
            int w3 = director.SpawnBastionWave(
                3,
                new Vector3(73f, 0f, 36f),
                new Vector3(73f, 0f, -36f),
                currentLiveEnemies: 0,
                (pos, _) => spawned.Add(pos));
            Assert.AreEqual(Level3EncounterDirector.MaxActiveLiveBots, w3);

            // Already at cap (8 live) -> spawns 0
            int capped = director.SpawnBastionWave(
                3,
                new Vector3(73f, 0f, 36f),
                new Vector3(73f, 0f, -36f),
                currentLiveEnemies: 8,
                (pos, _) => spawned.Add(pos));
            Assert.AreEqual(0, capped);

            // 6 live -> caps at 2 more
            int partial = director.SpawnBastionWave(
                2,
                new Vector3(73f, 0f, 36f),
                new Vector3(73f, 0f, -36f),
                currentLiveEnemies: 6,
                (pos, _) => spawned.Add(pos));
            Assert.AreEqual(2, partial);

            // Every spawned coordinate stays within clamped bounds
            foreach (Vector3 p in spawned)
            {
                Assert.GreaterOrEqual(p.x, Level3EncounterDirector.MinSpawnX);
                Assert.LessOrEqual(p.x, Level3EncounterDirector.MaxSpawnX);
                Assert.GreaterOrEqual(p.z, Level3EncounterDirector.MinSpawnZ);
                Assert.LessOrEqual(p.z, Level3EncounterDirector.MaxSpawnZ);
            }
        }

        private static void AssertBoundsInsideBasin(Bounds b, string label)
        {
            Assert.GreaterOrEqual(b.min.x, MinBoundX - BoundsEpsilon, $"{label} min.x ({b.min.x:F2}) escaped West bound ({MinBoundX}).");
            Assert.LessOrEqual(b.max.x, MaxBoundX + BoundsEpsilon, $"{label} max.x ({b.max.x:F2}) escaped East bound ({MaxBoundX}).");
            Assert.GreaterOrEqual(b.min.z, MinBoundZ - BoundsEpsilon, $"{label} min.z ({b.min.z:F2}) escaped South bound ({MinBoundZ}).");
            Assert.LessOrEqual(b.max.z, MaxBoundZ + BoundsEpsilon, $"{label} max.z ({b.max.z:F2}) escaped North bound ({MaxBoundZ}).");
        }
    }
}
