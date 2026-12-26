using FPS.Core.Story;
using NUnit.Framework;

namespace FPS.Tests.Core.Editor
{
    public sealed class Level1ArmourySiegeStateTests
    {
        [Test]
        public void FullLifecycle_ProgressesDeterministicallyToCompleted()
        {
            var siege = new Level1ArmourySiegeState();

            Assert.AreEqual(Level1ArmourySiegePhase.RouteToArmoury, siege.Phase);
            Assert.IsTrue(siege.PistolOnlyActive);
            Assert.IsFalse(siege.DoorsSealable);
            Assert.IsFalse(siege.HasArmouryCheckpoint);

            Assert.IsTrue(siege.EnterArmoury());
            Assert.AreEqual(Level1ArmourySiegePhase.ArmouryCutscene, siege.Phase);
            Assert.IsTrue(siege.HasArmouryCheckpoint);
            Assert.IsTrue(siege.PistolOnlyActive);

            Assert.IsTrue(siege.FinishCutscene());
            Assert.AreEqual(Level1ArmourySiegePhase.ArmouryLoadout, siege.Phase);
            Assert.IsFalse(siege.PistolOnlyActive);

            Assert.IsTrue(siege.ConfirmLoadoutAndStartOnslaught(60f));
            Assert.AreEqual(Level1ArmourySiegePhase.OnslaughtHold, siege.Phase);
            Assert.AreEqual(60f, siege.OnslaughtRemainingSeconds, 0.001f);

            Assert.IsFalse(siege.TickOnslaught(30f));
            Assert.AreEqual(Level1ArmourySiegePhase.OnslaughtHold, siege.Phase);
            Assert.AreEqual(30f, siege.OnslaughtRemainingSeconds, 0.001f);

            Assert.IsTrue(siege.TickOnslaught(30f));
            Assert.AreEqual(Level1ArmourySiegePhase.SealDoors, siege.Phase);
            Assert.IsTrue(siege.DoorsSealable);
            Assert.AreEqual(0, siege.SealedDoorCount);

            Assert.IsTrue(siege.RecordDoorSealed());
            Assert.AreEqual(Level1ArmourySiegePhase.SealDoors, siege.Phase);
            Assert.AreEqual(1, siege.SealedDoorCount);

            Assert.IsTrue(siege.RecordDoorSealed());
            Assert.AreEqual(Level1ArmourySiegePhase.OutroCutscene, siege.Phase);
            Assert.AreEqual(2, siege.SealedDoorCount);
            Assert.AreEqual("DOORS SEALED // EXTRACTING SIGNAL", siege.GetObjectiveLabel());
            Assert.IsFalse(siege.RecordDoorSealed());

            Assert.IsTrue(siege.FinishOutroCutscene());
            Assert.AreEqual(Level1ArmourySiegePhase.MissionDebrief, siege.Phase);
            Assert.AreEqual("MISSION 01 DEBRIEF", siege.GetObjectiveLabel());

            Assert.IsTrue(siege.ContinueFromDebrief());
            Assert.AreEqual(Level1ArmourySiegePhase.Level2IntroCutscene, siege.Phase);
            Assert.AreEqual("INCOMING TRANSMISSION // MISSION 02", siege.GetObjectiveLabel());

            Assert.IsTrue(siege.FinishLevel2IntroCutscene());
            Assert.AreEqual(Level1ArmourySiegePhase.Completed, siege.Phase);
            Assert.AreEqual("DOORS SEALED // REGROUP & RETREAT", siege.GetObjectiveLabel());
        }

        [Test]
        public void MissionDebriefStats_ComputesAccuracyHeadshotsAndTimeSafely()
        {
            var empty = new MissionDebriefStats(0, 0, 0, 0, 0f);
            Assert.AreEqual(0f, empty.AccuracyPercent, 0.001f);
            Assert.AreEqual(0f, empty.HeadshotPercent, 0.001f);
            Assert.AreEqual("0.0%", empty.FormatAccuracy());
            Assert.AreEqual("00:00", empty.FormatMissionTime());

            var tracker = new MatchCombatStatsTracker();
            tracker.RecordShotFired(10);
            tracker.RecordShotHit(isHeadshot: true);
            tracker.RecordShotHit(isHeadshot: false);
            tracker.RecordShotHit(isHeadshot: true);
            tracker.RecordShotHit(isHeadshot: false);
            tracker.RecordKill();
            tracker.RecordKill();

            MissionDebriefStats snap = tracker.BuildSnapshot(125.7f);
            Assert.AreEqual(2, snap.Kills);
            Assert.AreEqual(10, snap.ShotsFired);
            Assert.AreEqual(4, snap.ShotsHit);
            Assert.AreEqual(2, snap.Headshots);
            Assert.AreEqual(40f, snap.AccuracyPercent, 0.01f);
            Assert.AreEqual(50f, snap.HeadshotPercent, 0.01f);
            Assert.AreEqual("40.0%", snap.FormatAccuracy());
            Assert.AreEqual("50.0%", snap.FormatHeadshotRate());
            Assert.AreEqual("02:05", snap.FormatMissionTime());
        }

        [Test]
        public void AttachmentPreviewCatalog_ProvidesOptionsAndMountNamesForAllSlots()
        {
            var catalog = new FPS.Core.Catalog.DefaultCatalogRegistry();
            foreach (FPS.Core.Models.AttachmentMountSlot slot in System.Enum.GetValues(typeof(FPS.Core.Models.AttachmentMountSlot)))
            {
                var options = FPS.Core.Models.AttachmentPreviewCatalog.GetOptionsForSlot(catalog, "wpn_ar9_pulse", slot);
                Assert.GreaterOrEqual(options.Count, 2, $"Slot {slot} should include Standard plus at least one option.");
                Assert.IsTrue(options[0].IsNoneOption);
                Assert.IsFalse(string.IsNullOrEmpty(FPS.Core.Models.AttachmentPreviewCatalog.GetMountPointName(slot)));
            }
        }

        [Test]
        public void FailAndRestoreFromCheckpoint_RestoresToArmouryLoadoutAfterArrival()
        {
            var siege = new Level1ArmourySiegeState();
            Assert.IsTrue(siege.EnterArmoury());
            Assert.IsTrue(siege.FinishCutscene());
            Assert.IsTrue(siege.ConfirmLoadoutAndStartOnslaught(60f));

            siege.Fail();
            Assert.AreEqual(Level1ArmourySiegePhase.Failed, siege.Phase);

            siege.RestoreFromCheckpoint();
            Assert.AreEqual(Level1ArmourySiegePhase.ArmouryLoadout, siege.Phase);
            Assert.AreEqual(0, siege.SealedDoorCount);
            Assert.AreEqual(60f, siege.OnslaughtRemainingSeconds, 0.001f);
        }
    }
}
