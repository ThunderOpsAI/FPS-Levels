using FPS.Core.Match;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration.Editor
{
    public sealed class Level1ArmourySiegeIntegrationTests
    {
        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void ArenaDoor_CloseAndSeal_LocksDoorAndResetsCleanly()
        {
            var go = new GameObject("TestDoor");
            var door = go.AddComponent<ArenaDoor>();
            var left = new GameObject("LeftLeaf").transform;
            var right = new GameObject("RightLeaf").transform;
            left.SetParent(go.transform, false);
            right.SetParent(go.transform, false);
            door.Initialize(left, right, null);

            int sealedEvents = 0;
            door.OnSealed += _ => sealedEvents++;
            door.CanBeSealed = true;

            Assert.AreEqual("[F] SEAL BLAST DOOR", door.GetPromptText());
            door.ToggleManual();
            Assert.IsTrue(door.IsSealed);
            Assert.AreEqual(1, sealedEvents);
            Assert.AreEqual("BLAST DOOR SEALED", door.GetPromptText());

            // Calling ToggleManual or CloseAndSeal again while sealed must be a no-op
            door.ToggleManual();
            door.CloseAndSeal();
            Assert.AreEqual(1, sealedEvents);

            door.ResetSealState();
            Assert.IsFalse(door.IsSealed);
            Assert.IsFalse(door.CanBeSealed);
            Assert.AreEqual("[F] OPEN DOOR", door.GetPromptText());
        }

        [Test]
        public void Level1EncounterDirector_ComputeOnslaughtSpawnBudget_EnforcesEightBotCap()
        {
            Assert.AreEqual(6, Level1EncounterDirector.ComputeOnslaughtSpawnBudget(liveAllies: 2, liveEnemies: 0));
            Assert.AreEqual(3, Level1EncounterDirector.ComputeOnslaughtSpawnBudget(liveAllies: 2, liveEnemies: 3));
            Assert.AreEqual(0, Level1EncounterDirector.ComputeOnslaughtSpawnBudget(liveAllies: 2, liveEnemies: 6));
            Assert.AreEqual(0, Level1EncounterDirector.ComputeOnslaughtSpawnBudget(liveAllies: 4, liveEnemies: 4));
            Assert.AreEqual(2, Level1EncounterDirector.ComputeOnslaughtSpawnBudget(liveAllies: 6, liveEnemies: 0));
        }

        [Test]
        public void Level1BuildOutput_ExposesArmouryCenterAndTwoArmouryDoors()
        {
            ArenaLevelBuilder.BuildOutput built = ArenaLevelBuilder.Build(72f, GameMode.Story, storyMissionIndex: 0);

            Assert.AreEqual(new Vector3(54f, 0f, 58f), built.ArmouryCenter);
            Assert.AreEqual(2, built.ArmouryDoors.Count);
            Assert.IsNotNull(built.ArmouryDoors[0]);
            Assert.IsNotNull(built.ArmouryDoors[1]);
        }

        [Test]
        public void ArenaFirstPersonController_PistolOnlyAndLiveLoadoutSwap_WorkInPlace()
        {
            var go = new GameObject("TestPlayer");
            go.AddComponent<CharacterController>();
            var controller = go.AddComponent<ArenaFirstPersonController>();

            controller.SetPistolOnlyMode(true);
            Assert.IsTrue(controller.PistolOnlyMode);
            Assert.AreEqual(ArenaFirstPersonController.SidearmWeaponId, controller.ActiveWeaponId);

            controller.ApplyRuntimeLoadout(
                "wpn_ar9_pulse",
                "wpn_magnum_sidearm",
                "melee_combat_knife",
                "grd_frag",
                "tac_stim");
            Assert.IsFalse(controller.PistolOnlyMode);
            Assert.AreEqual("wpn_ar9_pulse", controller.ActiveWeaponId);
        }

        [Test]
        public void Level1BuildOutput_IncludesFourExtraWalkableBuildingsWithinBounds()
        {
            ArenaLevelBuilder.Build(72f, GameMode.Story, storyMissionIndex: 0);

            string[] requiredBuildings =
            {
                "L1_Bld_GuardhouseCheckpoint",
                "L1_Bld_MaintenanceShed",
                "L1_Bld_CommsRelayShack",
                "L1_Bld_MedBayBunker"
            };

            foreach (string name in requiredBuildings)
            {
                GameObject bld = GameObject.Find(name);
                Assert.IsNotNull(bld, $"Missing required Level 1 building: {name}");

                Vector3 pos = bld.transform.position;
                Assert.LessOrEqual(Mathf.Abs(pos.x), 72f, $"{name} X position out of arena bounds");
                Assert.LessOrEqual(Mathf.Abs(pos.z), 72f, $"{name} Z position out of arena bounds");

                Collider[] colliders = bld.GetComponentsInChildren<Collider>(true);
                Renderer[] renderers = bld.GetComponentsInChildren<Renderer>(true);
                Assert.Greater(colliders.Length, 0, $"{name} must have colliders");
                Assert.Greater(renderers.Length, 0, $"{name} must have renderers");
            }
        }
    }
}
