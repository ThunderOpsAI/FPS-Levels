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
    }
}
