using System;
using System.IO;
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
    }
}
