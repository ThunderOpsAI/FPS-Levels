using System.Collections.Generic;
using FPS.Core.Match;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class Level2WorldBuilderTests
    {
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
        public void BuildLevel2_CreatesAllSectorsActorsAndResupplyTerminalsInsideBounds()
        {
            ArenaLevelBuilder.BuildOutput output = ArenaLevelBuilder.Build(90f, GameMode.Story, storyMissionIndex: 1);

            // Act 1 sectors
            Assert.IsNotNull(GameObject.Find("L2_OrbitalTransitDock"));
            Assert.IsNotNull(GameObject.Find("L2_Sector0_InsertionPier"));
            Assert.IsNotNull(GameObject.Find("L2_Sector1_WestRelayYard"));
            Assert.IsNotNull(GameObject.Find("L2_Sector2_SouthPowerSubstation"));
            Assert.IsNotNull(GameObject.Find("L2_Sector3_NorthCommsBlockhouse"));
            Assert.IsNotNull(GameObject.Find("L2_Sector4_EastCargoDock"));
            Assert.IsNotNull(GameObject.Find("L2_CentralOverpassAndLift"));

            // Act 1 -> Act 2 boundary, Act 2 Concourse & Exterior Transport Ship Pad
            Assert.IsNotNull(GameObject.Find("L2_Act2_SecurityBulkhead"));
            Assert.IsNotNull(GameObject.Find("L2_Sector5_CommandConcourse"));
            Assert.IsNotNull(GameObject.Find("L2_LaunchClamp_W"));
            Assert.IsNotNull(GameObject.Find("L2_LaunchClamp_E"));
            Assert.IsNotNull(GameObject.Find("L2_Resupply_CommandConcourse"));
            Assert.IsNotNull(GameObject.Find("L2_Sector6_ExteriorLandingPad"));
            Assert.IsNotNull(GameObject.Find("L2_OuterPerimeterGate"));
            Assert.IsNotNull(GameObject.Find("L2_ResistanceTransportShip"));
            Assert.IsNotNull(GameObject.Find("L2_Obj_ExtractionLift"));

            // Output actor counts & initial lock states
            Assert.AreEqual(3, output.Level2PowerCores.Count, "Expected 3 destructible Power Cores.");
            Assert.AreEqual(3, output.Level2Interactables.Count, "Expected Relay Jammer, Intel Server, and Convoy Beacon.");
            Assert.AreEqual(4, output.Level2ResupplyTerminals.Count, "Expected 4 Act 1 sector Resupply Terminals.");
            Assert.AreEqual(2, output.Level2LaunchClamps.Count, "Expected 2 Act 2 Orbital Launch Clamps.");
            Assert.IsNotNull(output.Level2Act2BulkheadDoor, "Expected Act 2 Security Bulkhead door.");
            Assert.IsTrue(output.Level2Act2BulkheadDoor.IsSealed, "Act 2 Security Bulkhead must start sealed.");
            Assert.IsNotNull(output.Level2OuterGateDoor, "Expected Outer Perimeter Gate door.");
            Assert.IsTrue(output.Level2OuterGateDoor.IsSealed, "Outer Perimeter Gate must start sealed.");
            Assert.IsNotNull(output.Level2Act2ResupplyTerminal, "Expected Act 2 Resupply Terminal.");
            Assert.IsFalse(output.Level2Act2ResupplyTerminal.IsUnlocked, "Act 2 Resupply Terminal must start locked.");
            Assert.IsNotNull(output.Level2ResistanceTransportShip, "Expected procedural Resistance Transport Ship.");
            Assert.IsNotNull(output.Level2ExtractionLift, "Expected Transport Ship Extraction interactable.");
            Assert.IsFalse(output.Level2ExtractionLift.IsInteractable, "Extraction boarding ramp must start locked.");
            Assert.Greater(output.Level2ExtractionLift.transform.position.z, 185f, "Extraction interactable must sit on exterior landing pad.");

            foreach (Level2InteractableObjectiveActor clamp in output.Level2LaunchClamps)
            {
                Assert.IsNotNull(clamp);
                Assert.AreEqual(Level2InteractableKind.LaunchClamp, clamp.Kind);
                Assert.IsFalse(clamp.IsInteractable, "Launch Clamps must start locked until Act 1 completes.");
            }

            // Destructible cover & explosive barrels
            int explosiveCount = 0;
            int coverCount = 0;
            foreach (Level2DestructiblePropActor prop in output.Level2DestructibleProps)
            {
                Assert.IsNotNull(prop);
                if (prop.IsExplosive) explosiveCount++;
                else coverCount++;
            }
            Assert.Greater(coverCount, 0, "Expected destructible cover props.");
            Assert.Greater(explosiveCount, 0, "Expected explosive hazard barrel props.");

            // Check all Level 2 renderers & colliders stay strictly inside [-92, 92] x [-72, 232]
            GameObject root = GameObject.Find("L2_OrbitalTransitDock");
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                Vector3 pos = r.transform.position;
                Assert.GreaterOrEqual(pos.x, -92f, $"Renderer '{r.name}' escaped West boundary.");
                Assert.LessOrEqual(pos.x, 92f, $"Renderer '{r.name}' escaped East boundary.");
                Assert.GreaterOrEqual(pos.z, -72f, $"Renderer '{r.name}' escaped South boundary.");
                Assert.LessOrEqual(pos.z, 232f, $"Renderer '{r.name}' escaped North boundary.");
            }

            foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
            {
                Vector3 pos = c.transform.position;
                Assert.GreaterOrEqual(pos.x, -92f, $"Collider '{c.name}' escaped West boundary.");
                Assert.LessOrEqual(pos.x, 92f, $"Collider '{c.name}' escaped East boundary.");
                Assert.GreaterOrEqual(pos.z, -72f, $"Collider '{c.name}' escaped South boundary.");
                Assert.LessOrEqual(pos.z, 232f, $"Collider '{c.name}' escaped North boundary.");
            }
        }

        [Test]
        public void Level2Actors_PowerCoreDamageResupplyUnlockAndDestructibleProps_WorkProperly()
        {
            ArenaLevelBuilder.BuildOutput output = ArenaLevelBuilder.Build(90f, GameMode.Story, storyMissionIndex: 1);

            bool coreDestroyed = false;
            Level2DestructibleCoreActor core = output.Level2PowerCores[0];
            core.SetDestroyedCallback(_ => coreDestroyed = true);
            core.ApplyDamage(50f);
            Assert.IsFalse(coreDestroyed);
            core.ApplyDamage(120f);
            Assert.IsTrue(coreDestroyed);
            Assert.IsTrue(core.IsDestroyed);

            bool resupplyUsed = false;
            Level2ResupplyTerminalActor terminal = output.Level2ResupplyTerminals[0];
            terminal.SetUseCallback(_ => resupplyUsed = true);
            Assert.IsFalse(terminal.TryUse(), "Locked terminal must refuse use.");
            terminal.Unlock();
            Assert.IsTrue(terminal.TryUse());
            Assert.IsTrue(resupplyUsed);

            Level2DestructiblePropActor barrel = null;
            for (int i = 0; i < output.Level2DestructibleProps.Count; i++)
            {
                if (output.Level2DestructibleProps[i].IsExplosive)
                {
                    barrel = output.Level2DestructibleProps[i];
                    break;
                }
            }
            Assert.IsNotNull(barrel, "Expected at least one explosive hazard barrel.");
            bool barrelDestroyed = false;
            barrel.SetDestroyedCallback(_ => barrelDestroyed = true);
            barrel.ApplyDamage(barrel.MaxHealth + 10f);
            Assert.IsTrue(barrel.IsDestroyed);
            Assert.IsTrue(barrelDestroyed);
        }

        [Test]
        public void Level2EncounterDirector_EnforcesMaxEightBotsAndExpandedBounds()
        {
            var director = new Level2EncounterDirector();
            var spawns = new List<Vector3>();
            var roles = new List<string>();

            // Act 2 wave with 6 live bots -> strictly spawns at most 2 (total = 8)
            int act2Spawned = director.SpawnAct2ConcourseWave(
                new Vector3(0f, 0f, 128f),
                waveIndex: 0,
                currentLiveEnemies: 6,
                (pos, spec) =>
                {
                    spawns.Add(pos);
                    roles.Add(spec.RoleLabel);
                });
            Assert.AreEqual(2, act2Spawned);
            Assert.AreEqual("DockEnforcer", roles[0], "Act 2 wave lead slot must be Heavy Enforcer (DockEnforcer).");

            // At cap (8 live bots) -> spawns 0
            Assert.AreEqual(0, director.SpawnAct2ConcourseWave(new Vector3(0f, 0f, 128f), 1, Level2EncounterDirector.MaxActiveLiveBots, (_, __) => Assert.Fail()));
            Assert.AreEqual(0, director.SpawnExtractionHoldWave(new Vector3(0f, 0.16f, 192.5f), 1, Level2EncounterDirector.MaxActiveLiveBots, (_, __) => Assert.Fail()));

            // Exterior Extraction Hold wave with 3 live bots -> spawns at most 5 (total = 8)
            int holdSpawned = director.SpawnExtractionHoldWave(
                new Vector3(0f, 0.16f, 192.5f),
                waveIndex: 0,
                currentLiveEnemies: 3,
                (pos, _) => spawns.Add(pos));
            Assert.AreEqual(5, holdSpawned);

            // Out-of-bounds anchor clamps cleanly to [-84, 84] x [-64, 224]
            director.SpawnWaveAroundAnchor(new Vector3(200f, 0f, 500f), 4, 0, 0, (pos, _) => spawns.Add(pos));
            director.SpawnWaveAroundAnchor(new Vector3(-200f, 0f, -200f), 4, 0, 0, (pos, _) => spawns.Add(pos));

            foreach (Vector3 p in spawns)
            {
                Assert.GreaterOrEqual(p.x, -84f, $"Spawn escaped West clamp: {p}");
                Assert.LessOrEqual(p.x, 84f, $"Spawn escaped East clamp: {p}");
                Assert.GreaterOrEqual(p.z, -64f, $"Spawn escaped South clamp: {p}");
                Assert.LessOrEqual(p.z, 224f, $"Spawn escaped North clamp: {p}");
            }
        }

        [Test]
        public void BuildLevel3Stub_CreatesPlayableIronSpireArena()
        {
            ArenaLevelBuilder.BuildOutput output = ArenaLevelBuilder.Build(48f, GameMode.Story, storyMissionIndex: 2);

            Assert.IsNotNull(GameObject.Find("L3_IronSpire_Basin"));
            Assert.IsNotNull(GameObject.Find("L3_Floor"));
            Assert.GreaterOrEqual(output.AlphaSpawns.Count, 1);
            Assert.GreaterOrEqual(output.BravoSpawns.Count, 1);
        }
    }
}
