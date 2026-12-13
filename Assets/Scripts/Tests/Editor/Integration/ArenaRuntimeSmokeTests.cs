using FPS.Core.Match;
using FPS.Core.Story;
using NUnit.Framework;
using UnityEngine;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class ArenaRuntimeSmokeTests
    {
        [Test]
        public void ArenaRuntime_CreatesRuntimeComponentsAndNoCompileDependencies()
        {
            var gameObject = new GameObject("ArenaRuntimeTest");
            try
            {
                ArenaRuntimeBootstrap arena = gameObject.AddComponent<ArenaRuntimeBootstrap>();
                ArenaMatchRuntime match = gameObject.AddComponent<ArenaMatchRuntime>();

                Assert.IsNotNull(arena);
                Assert.IsNotNull(match);
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void ArenaFirstPersonController_RequiresCharacterController()
        {
            var gameObject = new GameObject("FirstPersonTest");
            try
            {
                ArenaFirstPersonController controller = gameObject.AddComponent<ArenaFirstPersonController>();
                Assert.IsNotNull(controller);
                Assert.IsNotNull(gameObject.GetComponent<CharacterController>());
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void BotCombatant_InitializesAliveAndTeam()
        {
            var gameObject = new GameObject("BotTest");
            try
            {
                var bot = gameObject.AddComponent<BotCombatant>();
                bot.Initialize(FPS.Core.Match.TeamId.Bravo, Vector3.zero);

                Assert.IsTrue(bot.IsAlive);
                Assert.AreEqual(FPS.Core.Match.TeamId.Bravo, bot.Team);

                bot.ApplyDamage(100f, true);
                Assert.IsFalse(bot.IsAlive);
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void ArenaLevelBuilder_LevelOneSinglePlayer_BuildsFourXFacilityWithObstaclesAndSixCheckpoints()
        {
            ArenaLevelBuilder.BuildOutput built = ArenaLevelBuilder.Build(
                LevelOneLayoutBlueprint.HalfSizeMeters,
                GameMode.Story,
                storyMissionIndex: 0);

            GameObject levelRoot = GameObject.Find("Arena_Level1_4x_Geometry");
            GameObject dirLight = GameObject.Find("Arena_DirectionalLight");
            try
            {
                Assert.IsNotNull(levelRoot);
                GameObject floor = GameObject.Find("L1_Floor");
                Assert.IsNotNull(floor);
                Assert.IsNotNull(floor.GetComponent<BoxCollider>(), "L1_Floor must have an active BoxCollider so players do not fall through the map.");
                Assert.IsTrue(floor.GetComponent<BoxCollider>().enabled);
                Assert.AreEqual(6, built.StoryCheckpoints.Count);
                Assert.AreEqual(6, built.StoryAmbushPositions.Count);
                Assert.GreaterOrEqual(ArenaLadder.ActiveLadders.Count, 2);
                Assert.GreaterOrEqual(ArenaMantleLedge.ActiveLedges.Count, 1);
                Assert.GreaterOrEqual(ArenaVaultBarricade.ActiveVaults.Count, 2);
                Assert.GreaterOrEqual(ArenaHazardZone.ActiveHazards.Count, 2);
                Assert.IsNotNull(Object.FindFirstObjectByType<ArenaMovingPlatform>());
            }
            finally
            {
                if (levelRoot != null) Object.DestroyImmediate(levelRoot);
                if (dirLight != null) Object.DestroyImmediate(dirLight);
            }
        }
    }
}
