using FPS.Core.Story;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class Level2SignalBlackoutStateTests
    {
        [Test]
        public void Objectives_CanBeCompletedInAnyOrder_AndUnlockResupplyPerObjective()
        {
            var state = new Level2SignalBlackoutState();
            Assert.AreEqual(Level2MissionPhase.OpenOrderObjectives, state.Phase);
            Assert.AreEqual(0, state.CompletedObjectiveCount);
            Assert.AreEqual(0, state.UnlockedResupplyCount);

            // Complete in reverse/arbitrary order: Convoy -> Power Cores -> Intel -> Relay
            Assert.IsTrue(state.SecureCargoConvoyBeacon());
            Assert.IsTrue(state.IsObjectiveComplete(Level2ObjectiveId.SecureCargoConvoy));
            Assert.IsTrue(state.IsResupplyTerminalUnlocked(Level2ObjectiveId.SecureCargoConvoy));
            Assert.IsFalse(state.IsResupplyTerminalUnlocked(Level2ObjectiveId.DisableRelayJammer));
            Assert.AreEqual(Level2MissionPhase.OpenOrderObjectives, state.Phase);

            // Power cores require 3 hits
            Assert.IsTrue(state.RecordPowerCoreDestroyed());
            Assert.AreEqual(1, state.DestroyedPowerCoreCount);
            Assert.IsFalse(state.IsObjectiveComplete(Level2ObjectiveId.SabotagePowerCores));
            Assert.IsTrue(state.RecordPowerCoreDestroyed());
            Assert.IsTrue(state.RecordPowerCoreDestroyed());
            Assert.AreEqual(3, state.DestroyedPowerCoreCount);
            Assert.IsTrue(state.IsObjectiveComplete(Level2ObjectiveId.SabotagePowerCores));
            Assert.IsTrue(state.IsResupplyTerminalUnlocked(Level2ObjectiveId.SabotagePowerCores));
            Assert.IsFalse(state.RecordPowerCoreDestroyed());

            // Intel upload requires 15s hold
            Assert.IsFalse(state.TickIntelUpload(5f));
            Assert.IsTrue(state.StartIntelUpload());
            Assert.IsFalse(state.StartIntelUpload());
            Assert.IsFalse(state.TickIntelUpload(10f));
            Assert.AreEqual(5f, state.IntelUploadRemainingSeconds, 0.001f);
            Assert.IsFalse(state.IsObjectiveComplete(Level2ObjectiveId.DownloadServerIntel));
            Assert.IsTrue(state.TickIntelUpload(5f));
            Assert.IsTrue(state.IsObjectiveComplete(Level2ObjectiveId.DownloadServerIntel));
            Assert.IsTrue(state.IsResupplyTerminalUnlocked(Level2ObjectiveId.DownloadServerIntel));
            Assert.AreEqual(Level2MissionPhase.OpenOrderObjectives, state.Phase);

            // Final Act 1 objective unlocks Act 2 bulkhead and transitions to Act2ClampOverride
            Assert.IsTrue(state.CompleteRelayJammer());
            Assert.AreEqual(4, state.CompletedObjectiveCount);
            Assert.AreEqual(4, state.UnlockedResupplyCount);
            Assert.IsTrue(state.AllMajorObjectivesComplete);
            Assert.IsTrue(state.IsAct2BulkheadUnlocked);
            Assert.AreEqual(Level2MissionPhase.Act2ClampOverride, state.Phase);
            Assert.IsFalse(state.ExtractionLiftInteractable);
        }

        [Test]
        public void ExtractionHold_ThroughOutroDebriefAndLevel3Intro_TransitionsDeterministically()
        {
            var state = new Level2SignalBlackoutState();
            // Cannot override clamps before Act 2 bulkhead unlocks
            Assert.IsFalse(state.RecordLaunchClampOverridden());

            state.CompleteRelayJammer();
            state.RecordPowerCoreDestroyed();
            state.RecordPowerCoreDestroyed();
            state.RecordPowerCoreDestroyed();
            state.StartIntelUpload();
            state.TickIntelUpload(15f);
            state.SecureCargoConvoyBeacon();

            Assert.AreEqual(Level2MissionPhase.Act2ClampOverride, state.Phase);
            Assert.IsTrue(state.IsAct2BulkheadUnlocked);
            Assert.IsFalse(state.ActivateExtractionLift());

            // Override both Act 2 Launch Clamps -> ExtractionReady
            Assert.IsTrue(state.RecordLaunchClampOverridden());
            Assert.AreEqual(1, state.OverriddenLaunchClampCount);
            Assert.AreEqual(Level2MissionPhase.Act2ClampOverride, state.Phase);
            Assert.IsTrue(state.RecordLaunchClampOverridden());
            Assert.AreEqual(2, state.OverriddenLaunchClampCount);
            Assert.IsTrue(state.AreLaunchClampsOverridden);
            Assert.IsFalse(state.RecordLaunchClampOverridden());

            Assert.AreEqual(Level2MissionPhase.ExtractionReady, state.Phase);
            Assert.IsTrue(state.ExtractionLiftInteractable);
            Assert.IsTrue(state.ActivateExtractionLift());
            Assert.AreEqual(Level2MissionPhase.ExtractionHold, state.Phase);
            Assert.AreEqual(45f, state.ExtractionRemainingSeconds, 0.001f);

            // Partial tick stays in ExtractionHold
            Assert.IsFalse(state.TickExtractionHold(20f));
            Assert.AreEqual(25f, state.ExtractionRemainingSeconds, 0.001f);
            Assert.AreEqual(Level2MissionPhase.ExtractionHold, state.Phase);

            // Finish hold -> OutroCutscene
            Assert.IsTrue(state.TickExtractionHold(25f));
            Assert.AreEqual(Level2MissionPhase.OutroCutscene, state.Phase);

            // Wrong-phase calls are ignored
            Assert.IsFalse(state.ContinueFromDebrief());
            Assert.IsFalse(state.FinishLevel3IntroCutscene());

            Assert.IsTrue(state.FinishOutroCutscene());
            Assert.AreEqual(Level2MissionPhase.MissionDebrief, state.Phase);

            Assert.IsTrue(state.ContinueFromDebrief());
            Assert.AreEqual(Level2MissionPhase.Level3IntroCutscene, state.Phase);

            Assert.IsTrue(state.FinishLevel3IntroCutscene());
            Assert.AreEqual(Level2MissionPhase.Completed, state.Phase);
        }

        [Test]
        public void RestoreFromCheckpoint_PreservesCompletedObjectives_AndResetsIncompleteUpload()
        {
            var state = new Level2SignalBlackoutState();
            state.CompleteRelayJammer();
            state.StartIntelUpload();
            state.TickIntelUpload(8f);
            state.Fail();

            Assert.AreEqual(Level2MissionPhase.Failed, state.Phase);
            state.RestoreFromCheckpoint();

            Assert.AreEqual(Level2MissionPhase.OpenOrderObjectives, state.Phase);
            Assert.IsTrue(state.IsObjectiveComplete(Level2ObjectiveId.DisableRelayJammer));
            Assert.IsTrue(state.IsResupplyTerminalUnlocked(Level2ObjectiveId.DisableRelayJammer));
            Assert.IsFalse(state.IntelUploadStarted);
            Assert.AreEqual(0f, state.IntelUploadElapsedSeconds, 0.001f);
        }

        [Test]
        public void BuildOpenOrderChecklistText_ReflectsLiveProgress()
        {
            var state = new Level2SignalBlackoutState();
            state.CompleteRelayJammer();
            state.RecordPowerCoreDestroyed();
            state.RecordPowerCoreDestroyed();
            state.StartIntelUpload();
            state.TickIntelUpload(3f);

            string text = state.BuildOpenOrderChecklistText();
            StringAssert.Contains("[x] Disable Relay Jammer", text);
            StringAssert.Contains("[2/3] Sabotage Power Cores", text);
            StringAssert.Contains("[12s] Upload Server Intel", text);
            StringAssert.Contains("[ ] Secure Cargo Convoy", text);
        }
    }
}
