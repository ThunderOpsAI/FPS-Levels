using System.Collections.Generic;
using FPS.Online.Matchmaking;
using FPS.Online.Session;
using NUnit.Framework;

namespace FPS.Tests.Online
{
    [TestFixture]
    public sealed class NetworkMatchSessionTests
    {
        private static (BotBackfillCoordinator Coordinator, NetworkMatchSession Session) CreateActive4v4Session(
            int scoreLimit = 40,
            double durationSec = 300.0)
        {
            var coordinator = new BotBackfillCoordinator();
            coordinator.StartQueue(10.0);
            coordinator.TryJoinHumanInQueue("alpha_1", "AlphaOne");
            coordinator.TryJoinHumanInQueue("bravo_1", "BravoOne");
            coordinator.TickQueue(10.0);

            var session = new NetworkMatchSession("match_test_01", "arena_foundry", scoreLimit, durationSec);
            session.SyncSlotsFromCoordinator(coordinator);
            session.StartMatch();
            // Advance past initial 1.5s spawn shield.
            session.Tick(1.6);
            return (coordinator, session);
        }

        [Test]
        public void HitValidation_BlocksFriendlyFireAndSpawnShield_AndAwardsKillAndAssist()
        {
            var (_, session) = CreateActive4v4Session();

            // Friendly fire (slot 0 -> slot 1, both Alpha) is rejected.
            HitConfirmationResult ff = session.ProcessHitClaim(
                new HitClaimRequest(1, 0, 1, "wpn_ar9_pulse", 50f));
            Assert.That(ff.Accepted, Is.False);
            Assert.That(ff.RejectionReason, Is.EqualTo("FriendlyFireBlocked"));

            // Slot 1 deals 30 damage (30% >= 25% assist threshold) to slot 4 (Bravo).
            HitConfirmationResult assistHit = session.ProcessHitClaim(
                new HitClaimRequest(2, 1, 4, "wpn_ar9_pulse", 30f));
            Assert.That(assistHit.Accepted, Is.True);
            Assert.That(assistHit.Killed, Is.False);

            // Slot 0 finishes slot 4 with 70 damage headshot.
            HitConfirmationResult killHit = session.ProcessHitClaim(
                new HitClaimRequest(3, 0, 4, "wpn_ar9_pulse", 70f, isHeadshot: true));
            Assert.That(killHit.Accepted, Is.True);
            Assert.That(killHit.Killed, Is.True);
            Assert.That(killHit.AssistSlots, Is.EquivalentTo(new[] { 1 }));

            ScoreboardSnapshot snap = session.BuildScoreboardSnapshot();
            Assert.That(snap.AlphaScore, Is.EqualTo(1));
            Assert.That(snap.BravoScore, Is.EqualTo(0));
            Assert.That(snap.Slots[0].Kills, Is.EqualTo(1));
            Assert.That(snap.Slots[1].Assists, Is.EqualTo(1));
            Assert.That(snap.Slots[4].Deaths, Is.EqualTo(1));
            Assert.That(snap.Slots[4].IsAlive, Is.False);

            // Respawn after 3.0s grants 1.5s spawn shield.
            session.Tick(3.0);
            ScoreboardSnapshot afterRespawn = session.BuildScoreboardSnapshot();
            Assert.That(afterRespawn.Slots[4].IsAlive, Is.True);

            HitConfirmationResult shieldedHit = session.ProcessHitClaim(
                new HitClaimRequest(4, 0, 4, "wpn_ar9_pulse", 40f));
            Assert.That(shieldedHit.Accepted, Is.False);
            Assert.That(shieldedHit.RejectionReason, Is.EqualTo("VictimSpawnShieldActive"));
        }

        [Test]
        public void ScoreboardDelta_AndKillFeedStream_EmitOnlyChangedSlotsAndNewEntries()
        {
            var (_, session) = CreateActive4v4Session();
            int initialRev = session.CurrentRevision;

            session.ProcessHitClaim(new HitClaimRequest(1, 0, 4, "wpn_longbow_rail", 125f, isHeadshot: true, isSignatureKill: true));

            ScoreboardDelta delta = session.ComputeDeltaSince(initialRev);
            Assert.That(delta.AlphaScore, Is.EqualTo(1));
            Assert.That(delta.ChangedSlots.Count, Is.EqualTo(2));

            IReadOnlyList<KillFeedEntry> feed = session.GetKillFeedSince(0);
            Assert.That(feed.Count, Is.EqualTo(1));
            Assert.That(feed[0].KillerSlot, Is.EqualTo(0));
            Assert.That(feed[0].VictimSlot, Is.EqualTo(4));
            Assert.That(feed[0].IsHeadshot, Is.True);
            Assert.That(feed[0].IsSignatureKill, Is.True);
        }

        [Test]
        public void MatchWinAndSuddenDeathTiebreaker_ResolveDeterministically()
        {
            // Case 1: Score limit win
            var (_, scoreWinSession) = CreateActive4v4Session(scoreLimit: 2, durationSec: 300.0);
            scoreWinSession.ProcessHitClaim(new HitClaimRequest(1, 0, 4, "wpn_longbow_rail", 125f));
            scoreWinSession.ProcessHitClaim(new HitClaimRequest(2, 1, 5, "wpn_longbow_rail", 125f));
            Assert.That(scoreWinSession.Phase, Is.EqualTo(MatchSessionPhase.Completed));
            Assert.That(scoreWinSession.WinningTeam, Is.EqualTo(BotBackfillCoordinator.TeamAlpha));

            // Case 2: Tied at 0:00 -> Sudden Death -> next kill wins immediately
            var (_, sdSession) = CreateActive4v4Session(scoreLimit: 40, durationSec: 10.0);
            sdSession.Tick(10.0);
            Assert.That(sdSession.Phase, Is.EqualTo(MatchSessionPhase.SuddenDeath));

            sdSession.ProcessHitClaim(new HitClaimRequest(1, 4, 0, "wpn_breacher12_shotgun", 120f));
            Assert.That(sdSession.Phase, Is.EqualTo(MatchSessionPhase.Completed));
            Assert.That(sdSession.WinningTeam, Is.EqualTo(BotBackfillCoordinator.TeamBravo));
        }

        [Test]
        public void FarthestSafeSpawnSelector_AvoidsEnemySightlinesAndMaximizesEnemyDistance()
        {
            var (_, session) = CreateActive4v4Session();

            var candidates = new List<SpawnPointCandidate>
            {
                new SpawnPointCandidate("sp_close_los", BotBackfillCoordinator.TeamAlpha, new NetVector3(5f, 0f, 0f), hasEnemyLineOfSight: true),
                new SpawnPointCandidate("sp_far_los", BotBackfillCoordinator.TeamAlpha, new NetVector3(90f, 0f, 0f), hasEnemyLineOfSight: true),
                new SpawnPointCandidate("sp_mid_safe", BotBackfillCoordinator.TeamAlpha, new NetVector3(35f, 0f, 0f), hasEnemyLineOfSight: false),
                new SpawnPointCandidate("sp_far_safe", BotBackfillCoordinator.TeamAlpha, new NetVector3(80f, 0f, 0f), hasEnemyLineOfSight: false)
            };

            var positions = new Dictionary<int, NetVector3>
            {
                { 4, new NetVector3(0f, 0f, 0f) },
                { 5, new NetVector3(10f, 0f, 0f) }
            };

            SpawnPointCandidate chosen = session.SelectFarthestSafeSpawn(0, candidates, positions);
            Assert.That(chosen.SpawnId, Is.EqualTo("sp_far_safe"));
        }
    }
}
