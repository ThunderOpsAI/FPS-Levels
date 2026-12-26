using FPS.Core.Catalog;
using FPS.Core.Meta;
using FPS.Core.Models;
using NUnit.Framework;
using UnityEngine;
using VanguardBreach.View.UI;

namespace VanguardBreach.Tests.FeelAndUi
{
    public sealed class CombatHudAndWaypointTests
    {
        [Test]
        public void ArmouryLoadoutOverlay_ShowsEquipmentStatsAndLiveAttachmentDeltas()
        {
            var go = new GameObject("TestArmouryStatsOverlay");
            try
            {
                var overlay = go.AddComponent<ArmouryLoadoutOverlay>();
                overlay.Show(new DefaultCatalogRegistry(), new PlayerProfileRecord(), null);

                Assert.IsFalse(string.IsNullOrEmpty(overlay.MeleeStatsText));
                Assert.That(overlay.MeleeStatsText, Does.Contain("DMG"));
                Assert.That(overlay.GrenadeStatsText, Does.Contain("RAD"));
                Assert.That(overlay.TacticalStatsText, Does.Contain("CD"));

                // Cycle magazine until Extended 45rd (or any attachment producing a delta)
                overlay.CycleAttachment(AttachmentMountSlot.Magazine, -1);
                string statsText = overlay.ActiveWeaponStatsText;
                Assert.That(statsText, Does.Contain("DMG:"));
                Assert.That(statsText, Does.Contain("RPM:"));
                Assert.That(statsText, Does.Contain("CLIP:"));
                Assert.That(statsText, Does.Contain("RLD:"));
                Assert.That(statsText, Does.Contain("MOB:"));
                Assert.That(statsText, Does.Contain("<color="));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CombatHudFormatter_FormatsVitalsAmmoReloadAndCooldowns()
        {
            Assert.AreEqual("HP 085/100", CombatHudFormatter.FormatHealth(84.2f, 100f));
            Assert.AreEqual("ARMOUR 35/35", CombatHudFormatter.FormatArmour(35f, 35f));
            Assert.AreEqual("AR-9 PULSE  |  24/30", CombatHudFormatter.FormatWeaponAmmo("AR-9 Pulse", 24, 30, false, 0f));
            Assert.AreEqual("AR-9 PULSE  |  RELOADING 1.2s", CombatHudFormatter.FormatWeaponAmmo("AR-9 Pulse", 0, 30, true, 1.2f));
            Assert.AreEqual("READY", CombatHudFormatter.FormatCooldown(0f));
            Assert.AreEqual("4.2s", CombatHudFormatter.FormatCooldown(4.2f));
            Assert.That(
                CombatHudFormatter.FormatEquipmentSlot("G", "Frag", 2, 2, 4.2f),
                Is.EqualTo("[G] FRAG  x2  [4.2s]"));
        }

        [Test]
        public void ObjectiveWaypointOverlay_TracksCompletesAndClampsOffScreenMarkers()
        {
            var camGo = new GameObject("TestWaypointCamera");
            var canvasGo = new GameObject("TestWaypointCanvas", typeof(RectTransform), typeof(Canvas));
            var targetGo = new GameObject("TestObjectiveTarget");
            var overlayGo = new GameObject("TestWaypointOverlay");
            try
            {
                Camera cam = camGo.AddComponent<Camera>();
                cam.transform.position = Vector3.zero;
                cam.transform.rotation = Quaternion.identity;
                cam.fieldOfView = 60f;
                cam.aspect = 16f / 9f;

                var canvasSize = new Vector2(1280f, 720f);

                // In front of camera -> on-screen, no chevron
                ObjectiveWaypointOverlay.ComputeScreenMarker(
                    new Vector3(0f, 0f, 40f), Vector3.zero, cam, canvasSize, 56f,
                    out Vector2 onScreenPos, out bool offFront, out string frontChevron, out float frontDist);
                Assert.IsFalse(offFront);
                Assert.AreEqual(string.Empty, frontChevron);
                Assert.AreEqual(40f, frontDist, 0.5f);
                Assert.Less(Mathf.Abs(onScreenPos.x), 5f);

                // Behind camera -> off-screen, clamped, non-empty chevron
                ObjectiveWaypointOverlay.ComputeScreenMarker(
                    new Vector3(0f, 0f, -25f), Vector3.zero, cam, canvasSize, 56f,
                    out Vector2 behindPos, out bool offBehind, out string behindChevron, out float behindDist);
                Assert.IsTrue(offBehind);
                Assert.IsFalse(string.IsNullOrEmpty(behindChevron));
                Assert.AreEqual(25f, behindDist, 0.5f);
                Assert.LessOrEqual(Mathf.Abs(behindPos.x), canvasSize.x * 0.5f);
                Assert.LessOrEqual(Mathf.Abs(behindPos.y), canvasSize.y * 0.5f);

                // Tracking + auto-hide when objective completes
                bool active = true;
                var overlay = overlayGo.AddComponent<ObjectiveWaypointOverlay>();
                overlay.Initialize(canvasGo.transform);
                overlay.SetCameraAndPlayer(cam, cam.transform);
                targetGo.transform.position = new Vector3(0f, 0f, 20f);
                overlay.RegisterObjective("obj_test", "RELAY JAMMER", targetGo.transform, Color.cyan, () => active);

                overlay.RefreshPositions();
                Assert.AreEqual(1, overlay.ActiveVisibleCount);

                active = false;
                overlay.RefreshPositions();
                Assert.AreEqual(0, overlay.ActiveVisibleCount);
            }
            finally
            {
                Object.DestroyImmediate(overlayGo);
                Object.DestroyImmediate(targetGo);
                Object.DestroyImmediate(canvasGo);
                Object.DestroyImmediate(camGo);
            }
        }
    }
}
