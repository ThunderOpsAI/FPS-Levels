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

        [Test]
        public void Level1SinglePlayer_SectorSplitsAndTraversalObstacles_AreTrackedAndSummarized()
        {
            var buffer = new MatchTelemetryBuffer();
            const string missionId = "sp_level1_4x_01";

            // Record per-sector split timestamps for sectors 1..6.
            TelemetryEventRecord split1 = buffer.TrackSectorSplit(missionId, 1, 18.5);
            TelemetryEventRecord split2 = buffer.TrackSectorSplit(missionId, 2, 41.0);
            buffer.TrackSectorSplit(missionId, 3, 66.5);
            buffer.TrackSectorSplit(missionId, 4, 95.0);
            buffer.TrackSectorSplit(missionId, 5, 128.0);
            buffer.TrackSectorSplit(missionId, 6, 162.5);

            Assert.That(split1.EventName, Is.EqualTo(MatchTelemetryBuffer.EventSectorSplit));
            Assert.That(split1.Parameters["sector_index"], Is.EqualTo(1));
            Assert.That((double)split1.Parameters["sector_elapsed_sec"], Is.EqualTo(18.5).Within(0.001));
            Assert.That((double)split2.Parameters["sector_elapsed_sec"], Is.EqualTo(22.5).Within(0.001));

            // Record traversal obstacles: 3 climbs (1 failed), 2 vaults, 4 jump-gap clears, 1 hazard hit.
            buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.Climb, sectorIndex: 1, succeeded: true, timestampSec: 5.0);
            buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.Climb, sectorIndex: 2, succeeded: true, timestampSec: 25.0);
            buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.Climb, sectorIndex: 2, succeeded: false, timestampSec: 27.0);
            buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.VaultOrMantle, sectorIndex: 3, succeeded: true, timestampSec: 50.0);
            buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.VaultOrMantle, sectorIndex: 4, succeeded: true, timestampSec: 80.0);
            buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.JumpGapClear, sectorIndex: 4, succeeded: true, timestampSec: 88.0);
            buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.JumpGapClear, sectorIndex: 5, succeeded: true, timestampSec: 105.0);
            buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.JumpGapClear, sectorIndex: 5, succeeded: true, timestampSec: 118.0);
            buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.JumpGapClear, sectorIndex: 6, succeeded: true, timestampSec: 145.0);
            buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.HazardHit, sectorIndex: 6, succeeded: false, timestampSec: 150.0);

            SinglePlayerTraversalTelemetry snapshot = buffer.GetMissionTraversalSnapshot(missionId);
            Assert.That(snapshot.SectorsCompleted, Is.EqualTo(6));
            Assert.That(snapshot.SectorSplitTimestampsSec[1], Is.EqualTo(18.5).Within(0.001));
            Assert.That(snapshot.SectorSplitTimestampsSec[6], Is.EqualTo(162.5).Within(0.001));
            Assert.That(snapshot.Climbs, Is.EqualTo(2));
            Assert.That(snapshot.VaultsOrMantles, Is.EqualTo(2));
            Assert.That(snapshot.JumpGapClears, Is.EqualTo(4));
            Assert.That(snapshot.HazardHits, Is.EqualTo(1));
            Assert.That(snapshot.TotalObstaclesCleared, Is.EqualTo(8));

            TelemetryEventRecord summary = buffer.TrackMissionTraversalSummary(missionId, totalDurationSec: 162.5, timestampSec: 162.5);
            Assert.That(summary.EventName, Is.EqualTo(MatchTelemetryBuffer.EventMissionTraversalSummary));
            Assert.That(summary.Parameters["sectors_completed"], Is.EqualTo(6));
            Assert.That(summary.Parameters["climbs"], Is.EqualTo(2));
            Assert.That(summary.Parameters["vaults_or_mantles"], Is.EqualTo(2));
            Assert.That(summary.Parameters["jump_gap_clears"], Is.EqualTo(4));
            Assert.That(summary.Parameters["hazard_hits"], Is.EqualTo(1));
            Assert.That(summary.Parameters["total_obstacles_cleared"], Is.EqualTo(8));
        }

        [Test]
        public void Level1SinglePlayer_TraversalMasteryBonus_CalculatesCleanRunAndHazardPenalties()
        {
            // Clean run across 6 sectors with 10 obstacles:
            // XP = 6*40 (240) + 10*15 (150) + 150 clean = 540 XP
            // Scrap = 6*8 (48) + 10*3 (30) + 30 clean = 108 Scrap
            TraversalMasteryBonus cleanBonus = PlayerProgressionService.CalculateTraversalMasteryBonus(
                sectorsCompleted: 6,
                climbs: 3,
                vaultsOrMantles: 3,
                jumpGapClears: 4,
                hazardHits: 0);

            Assert.That(cleanBonus.CleanRunBonusAwarded, Is.True);
            Assert.That(cleanBonus.BonusXp, Is.EqualTo(540));
            Assert.That(cleanBonus.BonusScrap, Is.EqualTo(108));

            // Hazard-hit run across 6 sectors with 8 obstacles and 2 hazard hits:
            // XP = 6*40 (240) + 8*15 (120) - 2*20 (40) = 320 XP
            // Scrap = 6*8 (48) + 8*3 (24) - 2*4 (8) = 64 Scrap
            TraversalMasteryBonus hazardBonus = PlayerProgressionService.CalculateTraversalMasteryBonus(
                sectorsCompleted: 6,
                climbs: 2,
                vaultsOrMantles: 2,
                jumpGapClears: 4,
                hazardHits: 2);

            Assert.That(hazardBonus.CleanRunBonusAwarded, Is.False);
            Assert.That(hazardBonus.BonusXp, Is.EqualTo(320));
            Assert.That(hazardBonus.BonusScrap, Is.EqualTo(64));

            // Excessive hazards clamp bonus to 0.
            TraversalMasteryBonus clampedBonus = PlayerProgressionService.CalculateTraversalMasteryBonus(
                sectorsCompleted: 1,
                climbs: 0,
                vaultsOrMantles: 0,
                jumpGapClears: 0,
                hazardHits: 10);

            Assert.That(clampedBonus.BonusXp, Is.EqualTo(0));
            Assert.That(clampedBonus.BonusScrap, Is.EqualTo(0));

            // Apply telemetry snapshot directly to PlayerProgressionService (offline progression).
            var buffer = new MatchTelemetryBuffer();
            const string missionId = "sp_level1_clean";
            for (int s = 1; s <= 6; s++)
            {
                buffer.TrackSectorSplit(missionId, s, s * 20.0);
            }

            for (int i = 0; i < 4; i++)
            {
                buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.Climb, sectorIndex: 1);
                buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.VaultOrMantle, sectorIndex: 2);
            }

            buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.JumpGapClear, sectorIndex: 3);
            buffer.TrackTraversalObstacle(missionId, TraversalObstacleType.JumpGapClear, sectorIndex: 4);

            var progression = new PlayerProgressionService();
            TraversalMasteryPayoutSummary payout =
                progression.ApplySinglePlayerTraversalMastery(buffer.GetMissionTraversalSnapshot(missionId));

            Assert.That(payout.CleanRunBonusAwarded, Is.True);
            Assert.That(payout.BonusXpEarned, Is.EqualTo(540));
            Assert.That(payout.BonusScrapEarned, Is.EqualTo(108));
            Assert.That(progression.AccountXp, Is.EqualTo(540));
            Assert.That(progression.AccountLevel, Is.EqualTo(2));
            Assert.That(progression.ScrapBalance, Is.EqualTo(108));
        }
    }
}
