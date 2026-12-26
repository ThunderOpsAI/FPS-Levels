using FPS.Core.Match;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class Phase0CoreMatchTests
    {
        [Test]
        public void SharedArenaCatalog_KeepsFoundryTrainingAndAddsCityCentre()
        {
            var catalog = new SharedArenaCatalog();

            Assert.IsTrue(catalog.TryGet("arena_foundry", out ArenaCatalogEntry foundry));
            Assert.IsTrue(foundry.IsTraining);
            Assert.AreEqual("MainScene", foundry.MultiplayerSceneName);

            Assert.IsTrue(catalog.TryGet("arena_city_centre", out ArenaCatalogEntry cityCentre));
            Assert.AreEqual("City Centre", cityCentre.DisplayName);
            Assert.AreEqual("MP_CityCentre", cityCentre.MultiplayerSceneName);
        }

        [Test]
        public void GameModeConfig_MatchesSection1LayoutsScoreLimitsAndClocks()
        {
            GameModeConfig coreTdm = GameModeConfig.ForModeAndLayout(GameMode.TeamDeathmatch, MapLayout.Core);
            Assert.AreEqual(8, coreTdm.PlayerCount);
            Assert.AreEqual(4, coreTdm.TeamSize);
            Assert.AreEqual(40, coreTdm.ScoreLimit);
            Assert.AreEqual(360f, coreTdm.MatchDurationSec, 0.001f);

            GameModeConfig coreFfa = GameModeConfig.ForModeAndLayout(GameMode.FreeForAll, MapLayout.Core);
            Assert.AreEqual(8, coreFfa.PlayerCount);
            Assert.AreEqual(1, coreFfa.TeamSize);
            Assert.AreEqual(30, coreFfa.ScoreLimit);
            Assert.AreEqual(600f, coreFfa.MatchDurationSec, 0.001f);

            GameModeConfig coreDom = GameModeConfig.ForModeAndLayout(GameMode.Domination, MapLayout.Core);
            Assert.AreEqual(8, coreDom.PlayerCount);
            Assert.AreEqual(4, coreDom.TeamSize);
            Assert.AreEqual(300, coreDom.ScoreLimit);
            Assert.AreEqual(600f, coreDom.MatchDurationSec, 0.001f);

            GameModeConfig fullTdm = GameModeConfig.ForModeAndLayout(GameMode.TeamDeathmatch, MapLayout.Full);
            Assert.AreEqual(12, fullTdm.PlayerCount);
            Assert.AreEqual(6, fullTdm.TeamSize);
            Assert.AreEqual(60, fullTdm.ScoreLimit);
            Assert.AreEqual(600f, fullTdm.MatchDurationSec, 0.001f);

            GameModeConfig fullFfa = GameModeConfig.ForModeAndLayout(GameMode.FreeForAll, MapLayout.Full);
            Assert.AreEqual(12, fullFfa.PlayerCount);
            Assert.AreEqual(35, fullFfa.ScoreLimit);
            Assert.AreEqual(600f, fullFfa.MatchDurationSec, 0.001f);

            GameModeConfig fullDom = GameModeConfig.ForModeAndLayout(GameMode.Domination, MapLayout.Full);
            Assert.AreEqual(12, fullDom.PlayerCount);
            Assert.AreEqual(6, fullDom.TeamSize);
            Assert.AreEqual(300, fullDom.ScoreLimit);
            Assert.AreEqual(600f, fullDom.MatchDurationSec, 0.001f);

            GameModeConfig wfTdm = GameModeConfig.ForModeAndLayout(GameMode.TeamDeathmatch, MapLayout.Warfront);
            Assert.AreEqual(16, wfTdm.PlayerCount);
            Assert.AreEqual(8, wfTdm.TeamSize);
            Assert.AreEqual(80, wfTdm.ScoreLimit);
            Assert.AreEqual(720f, wfTdm.MatchDurationSec, 0.001f);

            GameModeConfig wfDom = GameModeConfig.ForModeAndLayout(GameMode.Domination, MapLayout.Warfront);
            Assert.AreEqual(16, wfDom.PlayerCount);
            Assert.AreEqual(8, wfDom.TeamSize);
            Assert.AreEqual(400, wfDom.ScoreLimit);
            Assert.AreEqual(720f, wfDom.MatchDurationSec, 0.001f);

            Assert.IsFalse(GameModeConfig.IsLayoutSupportedForMode(GameMode.FreeForAll, MapLayout.Warfront));
        }

        [Test]
        public void Engines_SupportDynamicSlotCounts_AndBothTeamsAndFfaBotsScore()
        {
            var tdmFull = new TdmMatchEngine("tdm_full", "arena_city_centre", MapLayout.Full);
            Assert.AreEqual(12, tdmFull.SlotCount);
            Assert.AreEqual(6, tdmFull.TeamSize);
            tdmFull.StartMatch(GameModeConfig.ForModeAndLayout(GameMode.TeamDeathmatch, MapLayout.Full));
            Assert.AreEqual(60, tdmFull.ScoreLimit);
            Assert.AreEqual(600f, tdmFull.RemainingSeconds, 0.001f);

            tdmFull.RecordElimination(0, 11, "wpn_ar9_pulse");
            tdmFull.RecordElimination(11, 0, "wpn_vectork_smg");
            Assert.AreEqual(1, tdmFull.AlphaScore);
            Assert.AreEqual(1, tdmFull.BravoScore);
            Assert.AreEqual(1, tdmFull.Slots[11].Kills);
            Assert.AreEqual(1, tdmFull.Slots[0].Deaths);

            var tdmWarfront = new TdmMatchEngine("tdm_wf", "arena_city_centre", MapLayout.Warfront);
            Assert.AreEqual(16, tdmWarfront.SlotCount);
            Assert.AreEqual(8, tdmWarfront.TeamSize);

            var ffaFull = new FreeForAllMatchEngine(MapLayout.Full);
            Assert.AreEqual(12, ffaFull.SlotCount);
            Assert.AreEqual(35, ffaFull.Config.ScoreLimit);
            ffaFull.RecordDamage(9, 4, 40f);
            ffaFull.RecordElimination(9, 4);
            Assert.AreEqual(40f, ffaFull.Slots[9].DamageDealt, 0.001f);
            Assert.AreEqual(1, ffaFull.Slots[9].Kills);
            Assert.AreEqual(1, ffaFull.Slots[4].Deaths);

            var domWarfront = new DominationMatchEngine(MapLayout.Warfront);
            Assert.AreEqual(16, domWarfront.SlotCount);
            Assert.AreEqual(400, domWarfront.Config.ScoreLimit);
        }

        [Test]
        public void Domination_Fixed2SecAccumulator_DoesNotScorePerFrame()
        {
            var engine = new DominationMatchEngine(MapLayout.Core);
            engine.SetCaptureOwner(0, TeamId.Alpha);

            // Simulate 60 frames = 1.0s: zero points yet.
            for (int f = 0; f < 60; f++)
            {
                engine.Tick(1f / 60f);
            }
            Assert.AreEqual(0, engine.AlphaScore);

            // Simulate 60 more frames = 2.0s total: +1 point.
            for (int f = 0; f < 60; f++)
            {
                engine.Tick(1f / 60f);
            }
            Assert.AreEqual(1, engine.AlphaScore);

            // Simulate 4.0s jump: +2 points (3 total).
            engine.Tick(4.0f);
            Assert.AreEqual(3, engine.AlphaScore);
        }

        [Test]
        public void Domination_CaptureRules_8sBase_2xMultiBodyCap_AndContestedPause()
        {
            var engine = new DominationMatchEngine(MapLayout.Core);

            // 1 Alpha body takes 8.0s.
            engine.UpdatePointPresence(0, alphaCount: 1, bravoCount: 0, deltaTimeSec: 4.0f);
            Assert.IsNull(engine.Owners[0]);
            Assert.AreEqual(0.5f, engine.CaptureProgress[0], 0.001f);

            // Contested pauses progress completely.
            engine.UpdatePointPresence(0, alphaCount: 2, bravoCount: 1, deltaTimeSec: 10.0f);
            Assert.IsTrue(engine.Contested[0]);
            Assert.AreEqual(0.5f, engine.CaptureProgress[0], 0.001f);
            Assert.IsNull(engine.Owners[0]);

            // Finish capture with 1 Alpha body (4.0s remaining).
            engine.UpdatePointPresence(0, alphaCount: 1, bravoCount: 0, deltaTimeSec: 4.0f);
            Assert.IsFalse(engine.Contested[0]);
            Assert.AreEqual(TeamId.Alpha, engine.Owners[0]);

            // 3+ Bravo bodies cap at 2x speed (4.0s total to flip; neutralizes at 2.0s).
            engine.UpdatePointPresence(0, alphaCount: 0, bravoCount: 5, deltaTimeSec: 2.0f);
            Assert.AreEqual(0.5f, engine.CaptureProgress[0], 0.001f);
            Assert.IsNull(engine.Owners[0], "Enemy ownership should neutralize halfway through capture.");

            // Verify 5 bodies is capped to the same rate as 3 bodies (2x max -> needs 2.0s more, not <1.5s).
            engine.UpdatePointPresence(0, alphaCount: 0, bravoCount: 5, deltaTimeSec: 1.5f);
            Assert.IsNull(engine.Owners[0]);
            engine.UpdatePointPresence(0, alphaCount: 0, bravoCount: 5, deltaTimeSec: 0.5f);
            Assert.AreEqual(TeamId.Bravo, engine.Owners[0]);
        }

        [Test]
        public void ScoredSpawnSelector_RejectsLosAndCloseEnemies_AndHandlesFfaRadiusAndDeathsAndDomination()
        {
            var candidates = new[]
            {
                new ScoredSpawnCandidate(0, TeamId.Alpha, new CoreVector3(0f, 0f, 0f), isFlipZone: false, hasEnemyLineOfSight: true),
                new ScoredSpawnCandidate(1, TeamId.Alpha, new CoreVector3(10f, 0f, 0f), isFlipZone: false, hasEnemyLineOfSight: false),
                new ScoredSpawnCandidate(2, TeamId.Alpha, new CoreVector3(22f, 0f, 0f), isFlipZone: false, hasEnemyLineOfSight: false),
                new ScoredSpawnCandidate(3, TeamId.Bravo, new CoreVector3(40f, 0f, 0f), isFlipZone: true, hasEnemyLineOfSight: false)
            };

            var enemies = new[] { new CoreVector3(0f, 0f, 0f) };

            // TDM rejects LOS (0) and <15m (1); picks safe Alpha spawn (2) over enemy side (3)?
            // Actually 3 is farther (40 vs 22) -> test distance vs team bonus explicitly:
            var tdmCtx = new SpawnSelectionContext(
                GameMode.TeamDeathmatch,
                TeamId.Alpha,
                currentTimeSec: 20f,
                sidesFlipped: false,
                aliveEnemyPositions: enemies);

            int tdmPick = RespawnRuleEngine.SelectScoredSpawnIndex(in tdmCtx, candidates, out bool tdmFallback);
            Assert.IsFalse(tdmFallback);
            Assert.AreNotEqual(0, tdmPick, "LOS spawn must be rejected.");
            Assert.AreNotEqual(1, tdmPick, "Spawn within 15m in TDM must be rejected.");

            // FFA rejects <25m (0, 1, AND 2), so it must pick 3 (40m).
            var ffaCtx = new SpawnSelectionContext(
                GameMode.FreeForAll,
                TeamId.Alpha,
                currentTimeSec: 20f,
                sidesFlipped: false,
                aliveEnemyPositions: enemies);
            int ffaPick = RespawnRuleEngine.SelectScoredSpawnIndex(in ffaCtx, candidates, out bool ffaFallback);
            Assert.IsFalse(ffaFallback);
            Assert.AreEqual(3, ffaPick);

            // Recent death penalty within 10s steers away from hot spawn.
            var twoSafe = new[]
            {
                new ScoredSpawnCandidate(10, TeamId.Alpha, new CoreVector3(30f, 0f, 0f)),
                new ScoredSpawnCandidate(11, TeamId.Alpha, new CoreVector3(30f, 0f, 25f))
            };
            var deaths = new[] { new RecentDeathEvent(new CoreVector3(30f, 0f, 0f), timestampSec: 15f) };
            var deathCtx = new SpawnSelectionContext(
                GameMode.TeamDeathmatch,
                TeamId.Alpha,
                currentTimeSec: 20f,
                sidesFlipped: false,
                aliveEnemyPositions: new[] { new CoreVector3(-50f, 0f, 0f) },
                recentDeaths: deaths);
            Assert.AreEqual(11, RespawnRuleEngine.SelectScoredSpawnIndex(in deathCtx, twoSafe, out _));

            // Domination weights spawns toward owned points.
            var domCandidates = new[]
            {
                new ScoredSpawnCandidate(20, TeamId.Alpha, new CoreVector3(-40f, 0f, 0f)),
                new ScoredSpawnCandidate(21, TeamId.Alpha, new CoreVector3(40f, 0f, 0f))
            };
            var domCtx = new SpawnSelectionContext(
                GameMode.Domination,
                TeamId.Alpha,
                currentTimeSec: 20f,
                sidesFlipped: false,
                aliveEnemyPositions: new[] { new CoreVector3(0f, 0f, 40f) },
                ownedObjectivePositions: new[] { new CoreVector3(38f, 0f, 0f) });
            Assert.AreEqual(21, RespawnRuleEngine.SelectScoredSpawnIndex(in domCtx, domCandidates, out _));

            // TDM side flip threshold = 3+ enemies holding a home zone.
            Assert.IsFalse(RespawnRuleEngine.ShouldFlipTdmSides(2, 1));
            Assert.IsTrue(RespawnRuleEngine.ShouldFlipTdmSides(3, 0));
            Assert.IsTrue(RespawnRuleEngine.ShouldFlipTdmSides(0, 4));
        }

        [Test]
        public void BotWeaponFalloff_Supports75mRangeWithPerWeaponFalloff()
        {
            Assert.AreEqual(75f, BotWeaponFalloff.MaxEngagementRangeMeters, 0.001f);

            float shotgunNearAcc = BotWeaponFalloff.EvaluateAccuracy("wpn_breacher12_shotgun", 5f);
            float shotgunFarAcc = BotWeaponFalloff.EvaluateAccuracy("wpn_breacher12_shotgun", 60f);
            float railFarAcc = BotWeaponFalloff.EvaluateAccuracy("wpn_longbow_rail", 60f);

            Assert.Greater(shotgunNearAcc, shotgunFarAcc);
            Assert.Greater(railFarAcc, shotgunFarAcc);
            Assert.Greater(BotWeaponFalloff.EvaluateDamage("wpn_longbow_rail", 70f), BotWeaponFalloff.EvaluateDamage("wpn_breacher12_shotgun", 70f));
            Assert.Greater(BotWeaponFalloff.EvaluateDamage("wpn_ar9_pulse", 75f), 0f);
            Assert.AreEqual(0f, BotWeaponFalloff.EvaluateDamage("wpn_ar9_pulse", 76f));
        }
    }
}
