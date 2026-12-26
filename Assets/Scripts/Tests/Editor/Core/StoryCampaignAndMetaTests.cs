using System;
using System.Collections.Generic;
using System.IO;
using FPS.Core.Match;
using FPS.Core.Meta;
using FPS.Core.Story;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class StoryCampaignAndMetaTests
    {
        [Test]
        public void StoryMissionRegistry_LoadsAllFiveMissionsFromStreamingAssetsJson()
        {
            string path = Path.Combine("Assets", "StreamingAssets", "Catalogs", "missions.json");
            Assert.IsTrue(File.Exists(path), "Expected missions.json in StreamingAssets/Catalogs.");

            StoryMissionRegistry fromDisk = StoryMissionRegistry.LoadFromFile(path);
            Assert.AreEqual(5, fromDisk.Count);
            Assert.IsTrue(fromDisk.TryGet("story_01_breach_drill", out _));
            Assert.IsTrue(fromDisk.TryGet("story_02_signal_blackout", out _));
            Assert.IsTrue(fromDisk.TryGet("story_03_hold_the_line", out _));
            Assert.IsTrue(fromDisk.TryGet("story_04_pulse_hunt", out _));
            Assert.IsTrue(fromDisk.TryGet("story_05_vanguard_breach", out _));
        }

        [Test]
        public void StoryMissionEngine_HandlesCheckpointsStealthAlarmInterRoundModAndTimedEscape()
        {
            StoryMissionRegistry registry = StoryMissionRegistry.CreateDefault();
            var engine = new StoryMissionEngine();

            // Mission 2: Stealth alarm fails Ghost Clear side objective, checkpoint restore recovers state
            registry.TryGet("story_02_signal_blackout", out StoryMissionDefinition m2);
            engine.StartMission(m2, StoryDifficulty.Standard);
            engine.AdvancePrimaryObjective("cp_server_atrium");
            engine.TriggerStealthAlarm();
            Assert.IsFalse(engine.SideObjectiveStillEligible);
            Assert.IsTrue(engine.RestoreLastCheckpoint());
            Assert.IsTrue(engine.SideObjectiveStillEligible);
            Assert.AreEqual(1, engine.PrimaryCompletedCount);

            // Mission 3: Generator Wave Defense opens inter-round Mod Station window between waves
            registry.TryGet("story_03_hold_the_line", out StoryMissionDefinition m3);
            engine.StartMission(m3, StoryDifficulty.Standard);
            engine.AdvancePrimaryObjective("cp_wave_2_mod_window");
            Assert.AreEqual(StoryMissionStatus.InterRoundModSelect, engine.Status);
            engine.ConfirmInterRoundReady();
            Assert.AreEqual(StoryMissionStatus.InProgress, engine.Status);

            // Mission 5: Final mission enters 60s Timed Escape after Boss phase
            registry.TryGet("story_05_vanguard_breach", out StoryMissionDefinition m5);
            engine.StartMission(m5, StoryDifficulty.Hard);
            Assert.Greater(engine.EnemyHealthMultiplier, 1.0f);
            engine.AdvancePrimaryObjective("cp_boss_arena");
            engine.AdvancePrimaryObjective("cp_escape_run");
            Assert.AreEqual(StoryMissionStatus.TimedEscape, engine.Status);
            engine.Tick(25f);
            engine.AdvancePrimaryObjective();
            Assert.AreEqual(StoryMissionStatus.Completed, engine.Status);

            StoryMissionSummary summary = engine.BuildSummary(wasFirstStandardCompletion: false);
            Assert.IsTrue(summary.Succeeded);
            Assert.IsTrue(summary.SideObjectiveCompleted); // 35s left >= 20s threshold
            Assert.AreEqual("banner_story_05_hard", summary.UnlockedCosmeticBannerId);
            Assert.Greater(summary.TotalScrapAwarded, m5.BaseCompletionScrap);
        }

        [Test]
        public void DailyWeeklyChallenges_FirstWinAndCloudProfileMerge_WorkDeterministically()
        {
            var challenges = new DailyWeeklyChallengeService();
            var utc = new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);
            challenges.EnsureRefreshedForUtc(utc);
            Assert.AreEqual(6, challenges.ActiveChallenges.Count);

            challenges.RecordProgress(ChallengeMetricType.Eliminations, 15, "op_vanguard");
            string dailyElimId = challenges.ActiveChallenges[0].Id;
            Assert.IsTrue(challenges.TryClaimChallenge(dailyElimId, out int xp, out int scrap));
            Assert.Greater(xp, 0);
            Assert.Greater(scrap, 0);
            Assert.IsFalse(challenges.TryClaimChallenge(dailyElimId, out _, out _));

            var local = new PlayerProfileRecord { PlayerId = "p1", AccountXp = 600, ScrapBalance = 200, LastUpdatedUtcTicks = 100 };
            local.RecordStoryCompletion("story_01_breach_drill", false, "banner_story_01_breach");
            local.AddOperatorMasteryXp("op_vanguard", 1600);

            StreakAndFirstWinBonus bonus = FirstWinAndStreakCalculator.EvaluateAndApply(local, true, utc);
            Assert.IsTrue(bonus.GrantedFirstWinOfDay);
            Assert.AreEqual(1, bonus.CurrentMissionStreak);
            Assert.IsTrue(local.IsHardModeUnlocked("story_01_breach_drill"));
            Assert.IsTrue(local.UnlockedCosmeticBanners.Contains("banner_mastery_op_vanguard"));

            string json = PlayerProfileSerializer.ToJson(local);
            PlayerProfileRecord roundtrip = PlayerProfileSerializer.FromJson(json);
            Assert.AreEqual(local.AccountXp, roundtrip.AccountXp);
            Assert.IsTrue(roundtrip.IsHardModeUnlocked("story_01_breach_drill"));

            var remote = new PlayerProfileRecord { PlayerId = "p1", AccountXp = 900, ScrapBalance = 150, LastUpdatedUtcTicks = 200 };
            remote.RecordStoryCompletion("story_02_signal_blackout", true, "banner_story_02_hard");

            PlayerProfileRecord merged = PlayerProfileSerializer.MergeCloudAndLocal(local, remote);
            Assert.AreEqual(900, merged.AccountXp);
            Assert.AreEqual(200, merged.ScrapBalance);
            Assert.IsTrue(merged.CompletedStoryMissions.Contains("story_01_breach_drill"));
            Assert.IsTrue(merged.CompletedStoryMissions.Contains("story_02_signal_blackout"));
            Assert.IsTrue(merged.UnlockedCosmeticBanners.Contains("banner_story_02_hard"));
        }

        [Test]
        public void LevelOne_DefaultDefinition_HasSixCheckpointsAnd360sParTime()
        {
            StoryMissionRegistry registry = StoryMissionRegistry.CreateDefault();
            Assert.IsTrue(registry.TryGet("story_01_breach_drill", out StoryMissionDefinition m1));
            Assert.AreEqual(1, m1.MissionNumber);
            Assert.AreEqual(6, m1.PrimaryTargetCount);
            Assert.AreEqual(6, m1.Checkpoints.Count);
            CollectionAssert.AreEqual(
                new[]
                {
                    "cp_entry_trench",
                    "cp_cargo_yard",
                    "cp_climb_tower",
                    "cp_conduit_bridge",
                    "cp_reactor_catwalk",
                    "cp_extraction_dock"
                },
                m1.Checkpoints);

            var engine = new StoryMissionEngine();
            engine.StartMission(m1, StoryDifficulty.Standard);
            engine.Tick(300f);
            for (int i = 0; i < m1.Checkpoints.Count; i++)
            {
                engine.AdvancePrimaryObjective(m1.Checkpoints[i]);
            }

            Assert.AreEqual(StoryMissionStatus.Completed, engine.Status);
            StoryMissionSummary withinPar = engine.BuildSummary();
            Assert.IsTrue(withinPar.SideObjectiveCompleted);

            engine.StartMission(m1, StoryDifficulty.Standard);
            engine.Tick(365f);
            for (int i = 0; i < m1.Checkpoints.Count; i++)
            {
                engine.AdvancePrimaryObjective(m1.Checkpoints[i]);
            }

            Assert.AreEqual(StoryMissionStatus.Completed, engine.Status);
            StoryMissionSummary overPar = engine.BuildSummary();
            Assert.IsFalse(overPar.SideObjectiveCompleted);
        }

        [Test]
        public void LevelOneLayoutBlueprint_CoversFourXBoundsAndAllObstacleTypes()
        {
            Assert.AreEqual(144f, LevelOneLayoutBlueprint.FacilitySizeMeters);
            Assert.AreEqual(72f, LevelOneLayoutBlueprint.HalfSizeMeters);
            Assert.AreEqual(6, LevelOneLayoutBlueprint.SectorCount);

            IReadOnlyList<LevelSectorSpec> sectors = LevelOneLayoutBlueprint.GetSectors();
            IReadOnlyList<LevelObstacleSpec> obstacles = LevelOneLayoutBlueprint.GetObstacles();
            IReadOnlyList<CoreVector3> checkpoints = LevelOneLayoutBlueprint.GetCheckpointPositions();
            IReadOnlyList<CoreVector3> ambushes = LevelOneLayoutBlueprint.GetAmbushPositions();

            Assert.AreEqual(6, sectors.Count);
            Assert.AreEqual(6, checkpoints.Count);
            Assert.AreEqual(6, ambushes.Count);

            StoryMissionRegistry registry = StoryMissionRegistry.CreateDefault();
            Assert.IsTrue(registry.TryGet("story_01_breach_drill", out StoryMissionDefinition m1));

            for (int i = 0; i < sectors.Count; i++)
            {
                Assert.AreEqual(m1.Checkpoints[i], sectors[i].CheckpointId);
                Assert.IsTrue(LevelOneLayoutBlueprint.IsWithinBounds(sectors[i].Center));
                Assert.IsTrue(LevelOneLayoutBlueprint.IsWithinBounds(sectors[i].AmbushSpawnPosition));
                Assert.Greater(sectors[i].AmbushSquadSize, 0);
            }

            var seenTypes = new HashSet<LevelObstacleType>();
            for (int i = 0; i < obstacles.Count; i++)
            {
                LevelObstacleSpec obs = obstacles[i];
                Assert.IsNotEmpty(obs.Id);
                Assert.IsNotEmpty(obs.SectorId);
                Assert.IsTrue(LevelOneLayoutBlueprint.IsWithinBounds(obs.Position));
                Assert.IsTrue(LevelOneLayoutBlueprint.IsWithinBounds(obs.TargetPosition));
                seenTypes.Add(obs.Type);
            }

            foreach (LevelObstacleType t in Enum.GetValues(typeof(LevelObstacleType)))
            {
                Assert.IsTrue(seenTypes.Contains(t), $"Missing obstacle type {t} in LevelOneLayoutBlueprint.");
            }
        }

        [Test]
        public void StoryMissionEngine_TracksTraversalObstaclesAndRestoresWithCheckpoint()
        {
            StoryMissionRegistry registry = StoryMissionRegistry.CreateDefault();
            Assert.IsTrue(registry.TryGet("story_01_breach_drill", out StoryMissionDefinition m1));

            var engine = new StoryMissionEngine();
            engine.StartMission(m1, StoryDifficulty.Standard);

            engine.RecordObstacleCleared(LevelObstacleType.VaultBarricade, "obs_entry_vault_01");
            engine.RecordObstacleCleared(LevelObstacleType.VaultBarricade, "obs_entry_vault_01"); // duplicate id ignored
            engine.RecordObstacleCleared(LevelObstacleType.LadderClimb, "obs_tower_ladder_01");
            engine.RecordObstacleCleared(LevelObstacleType.JumpGap, "obs_conduit_gap_01");
            engine.RecordObstacleCleared(LevelObstacleType.Zipline, "obs_reactor_zipline_01");
            engine.RecordObstacleCleared(LevelObstacleType.JumpPad, "obs_tower_jumppad_01");

            Assert.AreEqual(5, engine.ObstaclesCleared);
            Assert.AreEqual(1, engine.VaultsCompleted);
            Assert.AreEqual(1, engine.ClimbsCompleted);
            Assert.AreEqual(1, engine.JumpGapsCleared);
            Assert.AreEqual(1, engine.ZiplinesUsed);
            Assert.AreEqual(1, engine.JumpPadsUsed);

            engine.SaveCheckpoint("cp_conduit_bridge");

            engine.RecordObstacleCleared(LevelObstacleType.MantleLedge, "obs_cargo_mantle_01");
            engine.RecordHazardHit("obs_reactor_hazard_02");
            Assert.AreEqual(6, engine.ObstaclesCleared);
            Assert.AreEqual(2, engine.ClimbsCompleted);
            Assert.AreEqual(1, engine.HazardHitsTaken);

            Assert.IsTrue(engine.RestoreLastCheckpoint());
            Assert.AreEqual(5, engine.ObstaclesCleared);
            Assert.AreEqual(1, engine.ClimbsCompleted);
            Assert.AreEqual(0, engine.HazardHitsTaken);
        }

        [Test]
        public void LevelTwoSignalBlackout_FullAct1Act2AndTransportShipFlow_IsDeterministic()
        {
            var state = new Level2SignalBlackoutState();
            Assert.AreEqual(Level2MissionPhase.OpenOrderObjectives, state.Phase);
            Assert.AreEqual(2, Level2SignalBlackoutState.RequiredLaunchClamps);
            Assert.IsFalse(state.IsAct2BulkheadUnlocked);
            Assert.AreEqual(0, state.OverriddenLaunchClampCount);
            Assert.IsFalse(state.ExtractionLiftInteractable);

            // Guard: Launch Clamps cannot be overridden during Act 1
            Assert.IsFalse(state.RecordLaunchClampOverridden());

            // Act 1: complete all 4 open-order objectives
            Assert.IsTrue(state.CompleteRelayJammer());
            Assert.IsTrue(state.RecordPowerCoreDestroyed());
            Assert.IsTrue(state.RecordPowerCoreDestroyed());
            Assert.IsTrue(state.RecordPowerCoreDestroyed());
            Assert.IsTrue(state.StartIntelUpload());
            Assert.IsTrue(state.TickIntelUpload(Level2SignalBlackoutState.RequiredIntelUploadSeconds));
            Assert.IsTrue(state.SecureCargoConvoyBeacon());

            // Transition to Act 2: bulkhead unlocked, extraction still locked until both clamps overridden
            Assert.IsTrue(state.AllMajorObjectivesComplete);
            Assert.IsTrue(state.IsAct2BulkheadUnlocked);
            Assert.AreEqual(Level2MissionPhase.Act2ClampOverride, state.Phase);
            Assert.IsFalse(state.ExtractionLiftInteractable);
            Assert.IsFalse(state.HasExtractionCheckpoint);
            Assert.IsFalse(state.ActivateExtractionLift());
            StringAssert.Contains("[0/2]", state.GetObjectiveLabel());

            // Checkpoint restore during Act 2 preserves bulkhead unlock and clamp progress
            Assert.IsTrue(state.RecordLaunchClampOverridden());
            Assert.AreEqual(1, state.OverriddenLaunchClampCount);
            Assert.AreEqual(Level2MissionPhase.Act2ClampOverride, state.Phase);
            StringAssert.Contains("[1/2] Override Orbital Launch Clamps", state.BuildAct2ChecklistText());
            state.Fail();
            Assert.AreEqual(Level2MissionPhase.Failed, state.Phase);
            state.RestoreFromCheckpoint();
            Assert.AreEqual(Level2MissionPhase.Act2ClampOverride, state.Phase);
            Assert.IsTrue(state.IsAct2BulkheadUnlocked);
            Assert.AreEqual(1, state.OverriddenLaunchClampCount);

            // Override second clamp -> Exterior Transport Ship boarding ramp unlocks
            Assert.IsTrue(state.RecordLaunchClampOverridden());
            Assert.AreEqual(2, state.OverriddenLaunchClampCount);
            Assert.IsTrue(state.AreLaunchClampsOverridden);
            Assert.IsTrue(state.HasExtractionCheckpoint);
            Assert.AreEqual(Level2MissionPhase.ExtractionReady, state.Phase);
            Assert.IsTrue(state.ExtractionLiftInteractable);
            string act2Checklist = state.BuildAct2ChecklistText();
            StringAssert.Contains("[x] Breach Act 2 Security Bulkhead", act2Checklist);
            StringAssert.Contains("[x] Override Orbital Launch Clamps", act2Checklist);
            StringAssert.Contains("[!] Board Resistance Transport", act2Checklist);
            StringAssert.Contains("TRANSPORT", state.GetObjectiveLabel());

            // Checkpoint restore during ExtractionHold returns to ExtractionReady with full 45s hold
            Assert.IsTrue(state.ActivateExtractionLift());
            Assert.AreEqual(Level2MissionPhase.ExtractionHold, state.Phase);
            Assert.IsFalse(state.TickExtractionHold(15f));
            Assert.AreEqual(30f, state.ExtractionRemainingSeconds, 0.001f);
            state.Fail();
            state.RestoreFromCheckpoint();
            Assert.AreEqual(Level2MissionPhase.ExtractionReady, state.Phase);
            Assert.AreEqual(Level2SignalBlackoutState.DefaultExtractionHoldSeconds, state.ExtractionRemainingSeconds, 0.001f);

            // Full ExtractionHold (45s) -> OutroCutscene -> MissionDebrief -> Level3IntroCutscene -> Completed
            Assert.IsTrue(state.ActivateExtractionLift());
            Assert.IsTrue(state.TickExtractionHold(45f));
            Assert.AreEqual(Level2MissionPhase.OutroCutscene, state.Phase);
            Assert.IsTrue(state.FinishOutroCutscene());
            Assert.AreEqual(Level2MissionPhase.MissionDebrief, state.Phase);
            Assert.IsTrue(state.ContinueFromDebrief());
            Assert.AreEqual(Level2MissionPhase.Level3IntroCutscene, state.Phase);
            Assert.IsTrue(state.FinishLevel3IntroCutscene());
            Assert.AreEqual(Level2MissionPhase.Completed, state.Phase);
        }
    }
}
