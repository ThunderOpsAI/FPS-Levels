using FPS.Core.Catalog;
using FPS.Core.Meta;
using FPS.Core.Models;
using FPS.Core.Story;
using NUnit.Framework;
using UnityEngine;
using VanguardBreach.View.UI;

namespace VanguardBreach.Tests.FeelAndUi
{
    public sealed class ArmouryLoadoutAndDebriefOverlayTests
    {
        [Test]
        public void ArmouryLoadoutOverlay_Creates3DPreviewAndCyclesAttachments()
        {
            var go = new GameObject("TestArmouryOverlay");
            try
            {
                var overlay = go.AddComponent<ArmouryLoadoutOverlay>();
                ArmouryLoadoutOverlay.LoadoutSelection? deployed = null;

                overlay.Show(new DefaultCatalogRegistry(), new PlayerProfileRecord(), sel => deployed = sel);

                Assert.IsTrue(overlay.IsVisible);
                Assert.IsTrue(overlay.HasPreviewStage);
                Assert.IsNotNull(overlay.PreviewRenderTexture);
                Assert.IsNotNull(overlay.PreviewWeaponInstance);

                // Cycle Optic attachment and verify non-default selection is tracked
                overlay.CycleAttachment(AttachmentMountSlot.Optic, 1);
                AttachmentPreviewOption optic = overlay.GetSelectedAttachment(AttachmentMountSlot.Optic);
                Assert.IsFalse(optic.IsNoneOption);

                // Switch preview to sidearm
                overlay.SelectPreviewSlot(true);
                Assert.IsTrue(overlay.IsPreviewingSidearm);
                Assert.AreEqual("wpn_magnum_sidearm", overlay.ActivePreviewWeaponId);

                // Deploy hides overlay immediately and passes selection through callback
                overlay.ConfirmDeploy();
                Assert.IsFalse(overlay.IsVisible);
                Assert.IsTrue(deployed.HasValue);
                Assert.AreEqual("wpn_magnum_sidearm", deployed.Value.SidearmWeaponId);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MissionDebriefOverlay_FormatsStatsAndInvokesContinue()
        {
            var stats = new MissionDebriefStats(kills: 12, shotsFired: 40, shotsHit: 25, headshots: 10, missionTimeSeconds: 95f);
            Assert.AreEqual("62.5%", MissionDebriefOverlay.FormatAccuracySummary(stats));
            Assert.AreEqual("10 (40.0%)", MissionDebriefOverlay.FormatHeadshotSummary(stats));
            Assert.AreEqual("01:35", stats.FormatMissionTime());

            var go = new GameObject("TestDebriefOverlay");
            try
            {
                var overlay = go.AddComponent<MissionDebriefOverlay>();
                bool continued = false;
                overlay.Show(stats, () => continued = true);

                Assert.IsTrue(overlay.IsVisible);
                Assert.AreEqual(12, overlay.LastDisplayedStats.Kills);

                overlay.TriggerContinue();
                Assert.IsFalse(overlay.IsVisible);
                Assert.IsTrue(continued);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
