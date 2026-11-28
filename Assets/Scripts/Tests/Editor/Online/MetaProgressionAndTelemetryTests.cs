using System.Collections.Generic;
using FPS.Online.Meta;
using NUnit.Framework;

namespace FPS.Tests.Online
{
    [TestFixture]
    public sealed class MetaProgressionAndTelemetryTests
    {
        [Test]
        public void OperatorUnlockGates_AndAccountLevelProgression_FollowSpecThresholds()
        {
            var progression = new PlayerProgressionService();

            // Level 1: Vanguard & Pulse unlocked, Phantom (Lvl 3) & Aegis (Lvl 5) locked.
            Assert.That(progression.AccountLevel, Is.EqualTo(1));
            Assert.That(progression.IsOperatorUnlocked(PlayerProgressionService.OperatorVanguard), Is.True);
            Assert.That(progression.IsOperatorUnlocked(PlayerProgressionService.OperatorPulse), Is.True);
            Assert.That(progression.IsOperatorUnlocked(PlayerProgressionService.OperatorPhantom), Is.False);
            Assert.That(progression.IsOperatorUnlocked(PlayerProgressionService.OperatorAegis), Is.False);

            // Reach Level 3 -> unlocks Phantom
            int lvl3Xp = PlayerProgressionService.GetCumulativeXpForLevel(3);
            IReadOnlyList<string> unlockedAt3 = progression.AddMatchXp(lvl3Xp);
            Assert.That(progression.AccountLevel, Is.EqualTo(3));
            Assert.That(unlockedAt3, Is.EquivalentTo(new[] { PlayerProgressionService.OperatorPhantom }));
            Assert.That(progression.IsOperatorUnlocked(PlayerProgressionService.OperatorPhantom), Is.True);
            Assert.That(progression.IsOperatorUnlocked(PlayerProgressionService.OperatorAegis), Is.False);

            // Reach Level 5 -> unlocks Aegis
            int deltaTo5 = PlayerProgressionService.GetCumulativeXpForLevel(5) - progression.AccountXp;
            IReadOnlyList<string> unlockedAt5 = progression.AddMatchXp(deltaTo5);
            Assert.That(progression.AccountLevel, Is.EqualTo(5));
            Assert.That(unlockedAt5, Is.EquivalentTo(new[] { PlayerProgressionService.OperatorAegis }));
            Assert.That(progression.IsOperatorUnlocked(PlayerProgressionService.OperatorAegis), Is.True);

            // Cap at Level 20
            progression.AddMatchXp(1000000);
            Assert.That(progression.AccountLevel, Is.EqualTo(PlayerProgressionService.MaxLevel));
        }

        [Test]
        public void ScrapWallet_ModUnlocks_AndWeaponMasteryTiers_EnforceLedgerRules()
        {
            var progression = new PlayerProgressionService(initialScrap: 200);

            // Cannot unlock mod costing more than balance.
            Assert.That(progression.TryUnlockMod("wpn_ar9_pulse", "sig_ar9_ricochet", 250), Is.False);
            Assert.That(progression.ScrapBalance, Is.EqualTo(200));

            // Valid unlock deducts Scrap; duplicate unlock fails cleanly.
            Assert.That(progression.TryUnlockMod("wpn_ar9_pulse", "sig_ar9_ricochet", 180), Is.True);
            Assert.That(progression.ScrapBalance, Is.EqualTo(20));
            Assert.That(progression.IsModUnlocked("wpn_ar9_pulse", "sig_ar9_ricochet"), Is.True);
            Assert.That(progression.TryUnlockMod("wpn_ar9_pulse", "sig_ar9_ricochet", 10), Is.False);

            // Weapon Mastery counters (25 / 75 / 200)
            Assert.That(progression.GetWeaponMasteryTier("wpn_ar9_pulse"), Is.EqualTo(WeaponMasteryTier.None));
            IReadOnlyList<WeaponMasteryTier> tier1 = progression.RecordWeaponKills("wpn_ar9_pulse", 25);
            Assert.That(tier1, Is.EquivalentTo(new[] { WeaponMasteryTier.CarbonMatte }));

            IReadOnlyList<WeaponMasteryTier> tier2 = progression.RecordWeaponKills("wpn_ar9_pulse", 50);
            Assert.That(tier2, Is.EquivalentTo(new[] { WeaponMasteryTier.CobaltCircuit }));

            IReadOnlyList<WeaponMasteryTier> tier3 = progression.RecordWeaponKills("wpn_ar9_pulse", 125);
            Assert.That(tier3, Is.EquivalentTo(new[] { WeaponMasteryTier.GodfallGold }));
            Assert.That(progression.GetWeaponMasteryTier("wpn_ar9_pulse"), Is.EqualTo(WeaponMasteryTier.GodfallGold));
        }

        [Test]
        public void EthicalMonetization_EntitlementsAndPostMatchOnlyDoubleScrapRewardedClaim()
        {
            var progression = new PlayerProgressionService();

            progression.GrantPurchaseEntitlement(PlayerProgressionService.ProductRemoveAds);
            progression.GrantPurchaseEntitlement(PlayerProgressionService.ProductVanguardCosmeticPack);
            Assert.That(progression.HasRemoveAds, Is.True);
            Assert.That(progression.HasVanguardCosmeticPack, Is.True);

            // Match payout: 4 kills (60 Scrap) + 2 assists (16 Scrap) + 20 participation = 96 Scrap.
            MatchPayoutSummary payout = progression.ApplyMatchPayout(
                "match_42", kills: 4, assists: 2, bonusHeadshotOrSignatureKills: 1, participationScrap: 20);
            Assert.That(payout.BaseScrapEarned, Is.EqualTo(96));
            Assert.That(progression.ScrapBalance, Is.EqualTo(96));

            // Mid-match claim or aborted ad must fail (ethical post-match-only rule).
            Assert.That(progression.TryClaimPostMatchDoubleScrap("match_42", isPostMatchSummaryScreen: false, rewardedAdCompleted: true), Is.EqualTo(0));
            Assert.That(progression.TryClaimPostMatchDoubleScrap("match_42", isPostMatchSummaryScreen: true, rewardedAdCompleted: false), Is.EqualTo(0));

            // Valid post-match rewarded ad completion doubles match Scrap once.
            int bonus = progression.TryClaimPostMatchDoubleScrap("match_42", isPostMatchSummaryScreen: true, rewardedAdCompleted: true);
            Assert.That(bonus, Is.EqualTo(96));
            Assert.That(progression.ScrapBalance, Is.EqualTo(192));

            // Duplicate claim for the same match is blocked.
            int duplicate = progression.TryClaimPostMatchDoubleScrap("match_42", isPostMatchSummaryScreen: true, rewardedAdCompleted: true);
            Assert.That(duplicate, Is.EqualTo(0));
            Assert.That(progression.ScrapBalance, Is.EqualTo(192));
        }

        [Test]
        public void MatchTelemetryBuffer_QueuesAllCoreEventsAndRetriesFailedFlush()
        {
            var buffer = new MatchTelemetryBuffer();

            buffer.TrackMatchStart("m1", "arena_foundry", isOfflineBotMatch: false, humanCount: 2, botCount: 6, timestampSec: 1.0);
            buffer.TrackBotBackfillTriggered("m1", botsAdded: 6, queueElapsedSec: 10.0, reason: "queue_timeout", timestampSec: 10.0);
            buffer.TrackHudCustomized("preset_1", modifiedControlsCount: 3, snapToGrid: true, timestampSec: 15.0);
            buffer.TrackFireModeToggled("AutoFire", "ManualFire", inMatch: true, timestampSec: 20.0);
            buffer.TrackMatchEnd("m1", winningTeam: 0, alphaScore: 40, bravoScore: 31, durationSec: 210.0, localKills: 14, localDeaths: 6, scrapEarned: 150, timestampSec: 220.0);
            buffer.QueueLeaderboardScore(MatchTelemetryBuffer.LeaderboardTdmWins, 1, timestampSec: 220.0);

            Assert.That(buffer.PendingEventCount, Is.EqualTo(5));
            Assert.That(buffer.PendingLeaderboardCount, Is.EqualTo(1));

            // Simulate partial failure: fail on 'hud_customized' during first flush.
            var flushedNames = new List<string>();
            int flushedCount = buffer.FlushAnalytics((name, parameters) =>
            {
                if (name == MatchTelemetryBuffer.EventHudCustomized)
                {
                    return false;
                }

                flushedNames.Add(name);
                return true;
            });

            Assert.That(flushedCount, Is.EqualTo(4));
            Assert.That(buffer.PendingEventCount, Is.EqualTo(1));
            Assert.That(buffer.PendingEvents[0].EventName, Is.EqualTo(MatchTelemetryBuffer.EventHudCustomized));

            // Second flush drains remaining event and leaderboard submission.
            int retryFlushed = buffer.FlushAnalytics((name, _) =>
            {
                flushedNames.Add(name);
                return true;
            });
            int lbFlushed = buffer.FlushLeaderboards((_, __) => true);

            Assert.That(retryFlushed, Is.EqualTo(1));
            Assert.That(lbFlushed, Is.EqualTo(1));
            Assert.That(buffer.PendingEventCount, Is.EqualTo(0));
            Assert.That(buffer.PendingLeaderboardCount, Is.EqualTo(0));
        }
    }
}
