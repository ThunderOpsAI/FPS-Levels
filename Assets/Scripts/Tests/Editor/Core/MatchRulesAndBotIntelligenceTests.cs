using FPS.Core.Match;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class MatchRulesAndBotIntelligenceTests
    {
        [Test]
        public void RespawnRuleEngine_SelectsSafeSpawnAwayFromEnemiesAndLineOfSight()
        {
            var candidates = new[]
            {
                new SpawnPointCandidate(0, TeamId.Alpha, new CoreVector3(0f, 0f, 0f), hasEnemyLineOfSight: true),
                new SpawnPointCandidate(1, TeamId.Alpha, new CoreVector3(10f, 0f, 0f), hasEnemyLineOfSight: false, secondsSinceLastUsed: 0.5f),
                new SpawnPointCandidate(2, TeamId.Alpha, new CoreVector3(30f, 0f, 0f), hasEnemyLineOfSight: false, secondsSinceLastUsed: 12f)
            };

            var enemies = new[] { new CoreVector3(2f, 0f, 0f) };
            int best = RespawnRuleEngine.SelectBestSpawnIndex(TeamId.Alpha, candidates, enemies);

            Assert.AreEqual(2, best);
            Assert.Greater(RespawnRuleEngine.ComputeSpawnShieldDuration(8f), RespawnRuleEngine.BaseSpawnShieldSec);
            Assert.AreEqual(RespawnRuleEngine.BaseSpawnShieldSec, RespawnRuleEngine.ComputeSpawnShieldDuration(25f));
            Assert.AreEqual(RespawnRuleEngine.SuddenDeathRespawnDelaySec, RespawnRuleEngine.ComputeRespawnDelay(MatchPhase.SuddenDeath));
        }

        [Test]
        public void MatchMomentumEvaluator_ActivatesCappedUtilityComebackOnlyForTrailingTeam()
        {
            TeamMomentumState leading = MatchMomentumEvaluator.Evaluate(TeamId.Alpha, 22, 10, MatchPhase.Active);
            TeamMomentumState trailing = MatchMomentumEvaluator.Evaluate(TeamId.Bravo, 22, 10, MatchPhase.Active);

            Assert.IsFalse(leading.IsComebackActive);
            Assert.AreEqual(1.0f, leading.TacticalCooldownRateMultiplier);
            Assert.IsTrue(trailing.IsComebackActive);
            Assert.Greater(trailing.TacticalCooldownRateMultiplier, 1.0f);
            Assert.LessOrEqual(trailing.TacticalCooldownRateMultiplier, 1.0f + MatchMomentumEvaluator.MaxTacticalBoost + 0.001f);
            Assert.LessOrEqual(trailing.UltimateChargeRateMultiplier, 1.0f + MatchMomentumEvaluator.MaxUltimateBoost + 0.001f);
        }

        [Test]
        public void KillstreakTracker_GrantsTacticalUtilityRewardsAtThresholdsAndTracksShutdown()
        {
            var tracker = new KillstreakTracker();

            Assert.AreEqual(KillstreakRewardType.None, tracker.RecordElimination(0, 4).EarnedReward);
            Assert.AreEqual(KillstreakRewardType.None, tracker.RecordElimination(0, 5).EarnedReward);
            Assert.AreEqual(KillstreakRewardType.TacticalCooldownRebate, tracker.RecordElimination(0, 6).EarnedReward);

            tracker.RecordElimination(0, 7);
            Assert.AreEqual(KillstreakRewardType.SquadRadarPulse, tracker.RecordElimination(0, 4).EarnedReward);

            tracker.RecordElimination(0, 5);
            Assert.AreEqual(KillstreakRewardType.ArmorResupply, tracker.RecordElimination(0, 6).EarnedReward);
            Assert.AreEqual(7, tracker.GetBestStreak(0));

            KillstreakUpdateResult shutdown = tracker.RecordElimination(4, 0);
            Assert.IsTrue(shutdown.EndedVictimStreak);
            Assert.AreEqual(7, shutdown.EndedVictimStreakCount);
            Assert.AreEqual(0, tracker.GetCurrentStreak(0));
        }

        [Test]
        public void SquadObjectiveTracker_CompletesAssignedContractDeterministically()
        {
            var tracker = new SquadObjectiveTracker();
            tracker.AssignObjective(TeamId.Alpha, new SquadObjectiveState("sq_test", "Hold Conduit", SquadObjectiveType.HoldCentralConduit, 20f));

            Assert.IsFalse(tracker.RecordProgress(TeamId.Alpha, SquadObjectiveType.HoldCentralConduit, 12f));
            Assert.IsTrue(tracker.RecordProgress(TeamId.Alpha, SquadObjectiveType.HoldCentralConduit, 10f));
            Assert.IsTrue(tracker.GetObjective(TeamId.Alpha).IsCompleted);
        }

        [Test]
        public void BotIntelligenceModels_BuildVariedSquadAndAdaptHiddenDifficultyWithoutRank()
        {
            var squad = BotRosterGenerator.BuildBalancedSquad(TeamId.Bravo, seed: 2);
            Assert.AreEqual(4, squad.Count);
            Assert.AreEqual(BotPersonality.Rusher, squad[0].Personality);
            Assert.AreEqual(BotPersonality.Flanker, squad[1].Personality);
            Assert.AreEqual(BotPersonality.Anchor, squad[2].Personality);
            Assert.AreEqual(BotPersonality.Support, squad[3].Personality);

            var tracker = new AdaptiveDifficultyTracker();
            for (int i = 0; i < 6; i++)
            {
                tracker.RecordMatchOutcome(wonMatch: true, kills: 14, deaths: 4, assists: 4);
            }

            Assert.Greater(tracker.CurrentHiddenScalar, 1.10f);
            Assert.AreEqual(BotDifficultyPreset.Veteran, tracker.RecommendPreset());

            BotSkillCurve curve = BotSkillCurve.FromPreset(BotDifficultyPreset.Veteran, tracker.CurrentHiddenScalar);
            float reaction = curve.SampleReactionTimeSec(0.5f);
            Assert.GreaterOrEqual(reaction, curve.ReactionTimeMinSec);
            Assert.LessOrEqual(reaction, curve.ReactionTimeMaxSec);
        }
    }
}
