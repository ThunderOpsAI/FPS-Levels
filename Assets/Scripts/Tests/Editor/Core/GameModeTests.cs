using FPS.Core.Match;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class GameModeTests
    {
        [Test]
        public void SharedArenaCatalogMapsStoryAndMultiplayerScenes()
        {
            var catalog = new SharedArenaCatalog();

            Assert.IsTrue(catalog.TryGet("arena_foundry", out ArenaCatalogEntry entry));
            Assert.AreEqual("Story01_BreachDrill", entry.StorySceneName);
            Assert.AreEqual("MainScene", entry.MultiplayerSceneName);
        }

        [Test]
        public void FreeForAllCompletesAtThirtyKills()
        {
            var engine = new FreeForAllMatchEngine();

            for (int i = 0; i < 30; i++)
            {
                engine.RecordElimination(0, i % 7 + 1);
            }

            Assert.IsTrue(engine.IsComplete);
            Assert.AreEqual(0, engine.WinnerSlot);
        }

        [Test]
        public void DominationAwardsControlledPointScore()
        {
            var engine = new DominationMatchEngine();
            engine.SetCaptureOwner(0, TeamId.Alpha);
            engine.SetCaptureOwner(1, TeamId.Alpha);

            // B6: +1 point per owned point every 2.0s on a fixed accumulator.
            engine.Tick(1f);
            Assert.AreEqual(0, engine.AlphaScore);
            Assert.AreEqual(0, engine.BravoScore);

            engine.Tick(1f);
            Assert.AreEqual(2, engine.AlphaScore);
            Assert.AreEqual(0, engine.BravoScore);
        }

        [Test]
        public void DominationCompletesAtThreeHundred()
        {
            var engine = new DominationMatchEngine();
            engine.SetCaptureOwner(0, TeamId.Alpha);

            for (int i = 0; i < 300; i++)
            {
                engine.Tick(DominationMatchEngine.ScoreTickIntervalSec);
            }

            Assert.IsTrue(engine.IsComplete);
            Assert.AreEqual(TeamId.Alpha, engine.WinnerTeam);
        }
    }
}
