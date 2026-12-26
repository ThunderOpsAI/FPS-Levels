using FPS.Core.Story;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class Level3IronSpireStateTests
    {
        [Test]
        public void HappyPath_FullCampaignFlowCompletesWithSideObjective()
        {
            var state = new Level3IronSpireState();

            Assert.AreEqual(Level3MissionPhase.ReachBastion, state.Phase);
            Assert.IsTrue(state.AreBothGeneratorsAboveSideThreshold);
            Assert.IsFalse(state.IsConvoyGateUnlocked);

            Assert.IsTrue(state.ReachBastion());
            Assert.IsTrue(state.HasReachedBastion);
            Assert.IsTrue(state.IsBeaconInteractable);

            Assert.IsTrue(state.StartDefenseWave1());
            Assert.AreEqual(Level3MissionPhase.WaveDefense, state.Phase);
            Assert.AreEqual(1, state.CurrentWave);

            // Light damage keeping both >= 60%
            Assert.IsTrue(state.ApplyGeneratorDamage(Level3GeneratorId.Alpha, 20f));
            Assert.IsTrue(state.ApplyGeneratorDamage(Level3GeneratorId.Beta, 40f)); // exactly 60%
            Assert.IsTrue(state.AreBothGeneratorsAboveSideThreshold);
            Assert.IsTrue(state.SideObjectiveStillEligible);

            // Wave 1 -> Mod window -> Wave 2
            Assert.IsTrue(state.CompleteCurrentWave());
            Assert.AreEqual(Level3MissionPhase.InterRoundModWindow, state.Phase);
            Assert.IsTrue(state.SkipInterRoundWindow());
            Assert.AreEqual(Level3MissionPhase.WaveDefense, state.Phase);
            Assert.AreEqual(2, state.CurrentWave);

            // Wave 2 -> Mod window (via timeout) -> Wave 3
            Assert.IsTrue(state.CompleteCurrentWave());
            Assert.AreEqual(Level3MissionPhase.InterRoundModWindow, state.Phase);
            Assert.IsFalse(state.TickInterRoundWindow(10f));
            Assert.AreEqual(Level3MissionPhase.InterRoundModWindow, state.Phase);
            Assert.IsTrue(state.TickInterRoundWindow(10f));
            Assert.AreEqual(Level3MissionPhase.WaveDefense, state.Phase);
            Assert.AreEqual(3, state.CurrentWave);

            // Wave 3 -> Convoy Gate -> Outro -> Debrief -> L4 Intro -> Completed
            Assert.IsTrue(state.CompleteCurrentWave());
            Assert.AreEqual(Level3MissionPhase.ConvoyGateOpen, state.Phase);
            Assert.IsTrue(state.IsConvoyGateUnlocked);
            Assert.IsTrue(state.TriggerConvoyGateExit());
            Assert.AreEqual(Level3MissionPhase.OutroCutscene, state.Phase);
            Assert.IsTrue(state.FinishOutroCutscene());
            Assert.AreEqual(Level3MissionPhase.MissionDebrief, state.Phase);
            Assert.IsTrue(state.ContinueFromDebrief());
            Assert.AreEqual(Level3MissionPhase.Level4IntroCutscene, state.Phase);
            Assert.IsTrue(state.FinishLevel4IntroCutscene());
            Assert.AreEqual(Level3MissionPhase.Completed, state.Phase);
            Assert.IsTrue(state.SideObjectiveStillEligible);
        }

        [Test]
        public void BothGeneratorsDestroyed_TransitionsToFailed()
        {
            var state = new Level3IronSpireState();
            state.ReachBastion();
            state.StartDefenseWave1();

            state.ApplyGeneratorDamage(Level3GeneratorId.Alpha, 100f);
            Assert.AreEqual(Level3MissionPhase.WaveDefense, state.Phase, "One surviving generator should keep defense active.");
            Assert.AreEqual(1, state.IntactGeneratorCount);
            Assert.IsFalse(state.SideObjectiveStillEligible);

            state.ApplyGeneratorDamage(Level3GeneratorId.Beta, 100f);
            Assert.AreEqual(Level3MissionPhase.Failed, state.Phase);
            Assert.IsTrue(state.AreAllGeneratorsDestroyed);
            Assert.AreEqual(0, state.IntactGeneratorCount);
            Assert.IsFalse(state.CompleteCurrentWave());
        }

        [Test]
        public void SideObjectiveThreshold_ExactBoundaryCheck()
        {
            var state = new Level3IronSpireState();
            state.ReachBastion();
            state.StartDefenseWave1();

            // Exactly 60% remains eligible
            state.ApplyGeneratorDamage(Level3GeneratorId.Alpha, 40f);
            state.ApplyGeneratorDamage(Level3GeneratorId.Beta, 40f);
            Assert.IsTrue(state.AreBothGeneratorsAboveSideThreshold);
            Assert.IsTrue(state.SideObjectiveStillEligible);

            // Dropping below 60% disqualifies side objective
            state.ApplyGeneratorDamage(Level3GeneratorId.Alpha, 1f);
            Assert.IsFalse(state.AreBothGeneratorsAboveSideThreshold);
            Assert.IsFalse(state.SideObjectiveStillEligible);
        }

        [Test]
        public void InterRoundModWindow_SupportsSkipAndTimeout()
        {
            var state = new Level3IronSpireState();
            state.ReachBastion();
            state.StartDefenseWave1();

            // Skip path
            state.CompleteCurrentWave();
            Assert.AreEqual(Level3MissionPhase.InterRoundModWindow, state.Phase);
            Assert.IsTrue(state.SkipInterRoundWindow());
            Assert.AreEqual(2, state.CurrentWave);
            Assert.AreEqual(0f, state.InterRoundWindowRemainingSeconds);

            // Timeout path
            state.CompleteCurrentWave();
            Assert.AreEqual(Level3MissionPhase.InterRoundModWindow, state.Phase);
            Assert.IsFalse(state.TickInterRoundWindow(5f));
            Assert.AreEqual(15f, state.InterRoundWindowRemainingSeconds, 0.001f);
            Assert.IsTrue(state.TickInterRoundWindow(16f));
            Assert.AreEqual(3, state.CurrentWave);
            Assert.AreEqual(Level3MissionPhase.WaveDefense, state.Phase);
        }

        [Test]
        public void RestoreFromCheckpoint_RestoresBothGeneratorsHpAndSideEligibility()
        {
            var state = new Level3IronSpireState();
            state.ReachBastion();
            state.StartDefenseWave1();

            // Wave 1 damage keeps both above 60%
            state.ApplyGeneratorDamage(Level3GeneratorId.Alpha, 25f); // 75%
            state.ApplyGeneratorDamage(Level3GeneratorId.Beta, 15f);  // 85%
            state.CompleteCurrentWave(); // Checkpoint saved at cp_wave_2_mod_window
            Assert.AreEqual(Level3MissionPhase.InterRoundModWindow, state.Phase);
            Assert.IsTrue(state.SideObjectiveStillEligible);

            // Enter Wave 2 (checkpoint updated at wave 2 start with 75 / 85 and eligible = true)
            state.SkipInterRoundWindow();
            Assert.AreEqual(2, state.CurrentWave);

            // Catastrophic failure in Wave 2
            state.ApplyGeneratorDamage(Level3GeneratorId.Alpha, 75f);
            state.ApplyGeneratorDamage(Level3GeneratorId.Beta, 85f);
            Assert.AreEqual(Level3MissionPhase.Failed, state.Phase);
            Assert.IsFalse(state.SideObjectiveStillEligible);
            Assert.AreEqual(0f, state.GeneratorAlphaHealth);
            Assert.AreEqual(0f, state.GeneratorBetaHealth);

            // Restore checkpoint -> both generators & side eligibility revert cleanly
            state.RestoreFromCheckpoint();
            Assert.AreEqual(Level3MissionPhase.WaveDefense, state.Phase);
            Assert.AreEqual(2, state.CurrentWave);
            Assert.AreEqual(75f, state.GeneratorAlphaHealth, 0.001f);
            Assert.AreEqual(85f, state.GeneratorBetaHealth, 0.001f);
            Assert.IsTrue(state.SideObjectiveStillEligible);
            Assert.IsTrue(state.HasReachedBastion);
        }

        [Test]
        public void RestoreFromCheckpoint_BastionArrivalRestoresFullGenerators()
        {
            var state = new Level3IronSpireState();
            state.ReachBastion();
            state.StartDefenseWave1();
            state.ApplyGeneratorDamage(Level3GeneratorId.Alpha, 100f);
            state.ApplyGeneratorDamage(Level3GeneratorId.Beta, 100f);
            Assert.AreEqual(Level3MissionPhase.Failed, state.Phase);

            state.RestoreFromCheckpoint();
            Assert.AreEqual(Level3MissionPhase.WaveDefense, state.Phase);
            Assert.AreEqual(1, state.CurrentWave);
            Assert.AreEqual(100f, state.GeneratorAlphaHealth, 0.001f);
            Assert.AreEqual(100f, state.GeneratorBetaHealth, 0.001f);
            Assert.IsTrue(state.SideObjectiveStillEligible);
        }

        [Test]
        public void HudStrings_ReflectActivePhaseAndIntegrity()
        {
            var state = new Level3IronSpireState();
            StringAssert.Contains("SUBSTATION BASTION", state.GetObjectiveLabel());
            StringAssert.Contains("[ ] Reach Outpost Substation Bastion", state.BuildChecklistText());

            state.ReachBastion();
            StringAssert.Contains("BEACON", state.GetObjectiveLabel());

            state.StartDefenseWave1();
            state.ApplyGeneratorDamage(Level3GeneratorId.Alpha, 30f);
            string checklist = state.BuildChecklistText();
            StringAssert.Contains("[x] Reach Outpost Substation Bastion", checklist);
            StringAssert.Contains("A: 70%", checklist);
            StringAssert.Contains("B: 100%", checklist);
            StringAssert.Contains("WAVE 1/3", state.GetObjectiveLabel());
        }
    }
}
