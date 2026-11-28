using System.Collections.Generic;
using FPS.Core.Match;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class TdmMatchEngineTests
    {
        private static TdmMatchEngine CreatePopulatedEngine()
        {
            var engine = new TdmMatchEngine("match_test", "arena_foundry");
            for (int i = 0; i < 4; i++)
            {
                engine.AssignSlot(i, TeamId.Alpha, CombatantType.Human, $"a_{i}", $"Alpha{i}", "op_vanguard", "wpn_ar9_pulse");
                engine.AssignSlot(i + 4, TeamId.Bravo, CombatantType.Bot, $"b_{i}", $"Bravo{i}", "op_aegis", "wpn_breacher12_shotgun");
            }

            engine.StartMatch();
            return engine;
        }

        [Test]
        public void Match_WinsAtFortyEliminations_AndPaysOutXpAndScrap()
        {
            TdmMatchEngine engine = CreatePopulatedEngine();

            for (int i = 0; i < 40; i++)
            {
                int victimSlot = 4 + (i % 4);
                engine.RecordElimination(0, victimSlot, "wpn_ar9_pulse", isHeadshot: i == 0);
                engine.Tick(3.0f);
            }

            Assert.AreEqual(MatchPhase.Completed, engine.Phase);
            Assert.AreEqual(TeamId.Alpha, engine.WinnerTeam);
            Assert.AreEqual(40, engine.AlphaScore);

            MatchRewardPayout payout = engine.CalculateRewardPayout(0);
            Assert.IsTrue(payout.WonMatch);
            Assert.AreEqual(40 * 100 + 25, payout.CombatXp);
            Assert.AreEqual(TdmMatchEngine.WinBonusXpAmount, payout.WinBonusXp);
            Assert.AreEqual(40 * 15, payout.CombatScrap);
            Assert.AreEqual(TdmMatchEngine.WinBonusScrapAmount, payout.WinBonusScrap);
        }

        [Test]
        public void Match_SuddenDeathTiebreaker_ResolvesOnNextKillOrAssistTiebreak()
        {
            TdmMatchEngine engine = CreatePopulatedEngine();
            engine.RecordElimination(0, 4, "wpn_ar9_pulse");
            engine.RecordElimination(4, 0, "wpn_breacher12_shotgun");

            engine.Tick(300.0f);
            Assert.AreEqual(MatchPhase.SuddenDeath, engine.Phase);
            Assert.AreEqual(30.0f, engine.RemainingSeconds, 0.001f);

            engine.RecordElimination(5, 1, "wpn_breacher12_shotgun");
            Assert.AreEqual(MatchPhase.Completed, engine.Phase);
            Assert.AreEqual(TeamId.Bravo, engine.WinnerTeam);
        }

        [Test]
        public void Match_SuddenDeathExpiry_BreaksTieByCumulativeAssistsThenDamage()
        {
            TdmMatchEngine engine = CreatePopulatedEngine();

            engine.RecordDamage(1, 4, 30f);
            engine.RecordElimination(0, 4, "wpn_ar9_pulse");
            engine.RecordElimination(4, 0, "wpn_breacher12_shotgun");

            engine.Tick(300.0f);
            Assert.AreEqual(MatchPhase.SuddenDeath, engine.Phase);

            engine.Tick(30.0f);
            Assert.AreEqual(MatchPhase.Completed, engine.Phase);
            Assert.AreEqual(TeamId.Alpha, engine.WinnerTeam);
        }

        [Test]
        public void RespawnAndAssist_RequiresThreeSecondsAnd25PercentDamageWithinFiveSeconds()
        {
            TdmMatchEngine engine = CreatePopulatedEngine();

            // Slot 1 deals 25 dmg (25% of 100 HP) -> qualifies for assist
            engine.RecordDamage(1, 4, 25f);
            // Slot 2 deals 20 dmg (20%) -> does not qualify
            engine.RecordDamage(2, 4, 20f);
            // Slot 3 deals 40 dmg, then 5.1s elapse -> expired out of 5s window
            engine.RecordDamage(3, 5, 40f);

            engine.Tick(2.0f);
            KillFeedEntry entry = engine.RecordElimination(0, 4, "wpn_ar9_pulse", isHeadshot: true);

            Assert.IsNotNull(entry);
            Assert.IsFalse(engine.Slots[4].IsAlive);
            Assert.AreEqual(3.0f, engine.Slots[4].RespawnTimerSec, 0.001f);
            Assert.AreEqual(1, engine.Slots[1].Assists);
            Assert.AreEqual(0, engine.Slots[2].Assists);

            engine.Tick(2.9f);
            Assert.IsFalse(engine.Slots[4].IsAlive);

            engine.Tick(0.1f);
            Assert.IsTrue(engine.Slots[4].IsAlive);
            Assert.AreEqual(0f, engine.Slots[4].RespawnTimerSec, 0.001f);

            // Expired damage on slot 5 after >5s total elapsed
            engine.Tick(3.5f);
            engine.RecordElimination(0, 5, "wpn_ar9_pulse");
            Assert.AreEqual(0, engine.Slots[3].Assists);
        }

        [Test]
        public void KillFeed_CapsAtRingBufferCapacity()
        {
            TdmMatchEngine engine = CreatePopulatedEngine();

            for (int i = 0; i < 12; i++)
            {
                int victimSlot = 4 + (i % 4);
                engine.RecordElimination(0, victimSlot, "wpn_ar9_pulse");
                engine.Tick(3.0f);
            }

            IReadOnlyList<KillFeedEntry> feed = engine.GetRecentKillFeed();
            Assert.AreEqual(TdmMatchEngine.DefaultKillFeedCapacity, feed.Count);
        }
    }
}
