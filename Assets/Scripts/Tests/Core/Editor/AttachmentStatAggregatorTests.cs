using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Combat;
using FPS.Core.Models;
using NUnit.Framework;

namespace FPS.Tests.Core.Editor
{
    public sealed class AttachmentStatAggregatorTests
    {
        [Test]
        public void ResolveEffectiveStats_ExtendedMagAndSuppressor_AppliesPositiveAndNegativeTradeOffs()
        {
            var catalog = new DefaultCatalogRegistry();
            Assert.IsTrue(catalog.TryGetWeapon("wpn_ar9_pulse", out WeaponDefinition ar9));

            ResolvedWeaponStats baseStats = WeaponStatResolver.Resolve(ar9);
            var selected = new Dictionary<AttachmentMountSlot, string>
            {
                { AttachmentMountSlot.Magazine, "att_mag_ext_45" },
                { AttachmentMountSlot.Barrel, "att_brl_silencer_tac" },
                { AttachmentMountSlot.Signature, "att_sig_pulse_core" }
            };

            ResolvedWeaponStats effective = AttachmentStatAggregator.ResolveEffectiveStats(ar9, selected, catalog);

            // Positive shifts
            Assert.Greater(effective.ClipSize, baseStats.ClipSize, "Extended mag should increase clip size.");
            Assert.Less(effective.BulletSpreadAngle, baseStats.BulletSpreadAngle, "Suppressor should tighten spread.");
            Assert.IsTrue(effective.SuppressRadarBlip, "Suppressor should enable radar stealth.");
            Assert.Greater(effective.DamageBody, baseStats.DamageBody, "Pulse Overclock should boost damage.");
            Assert.Less(effective.DelayBetweenShots, baseStats.DelayBetweenShots, "Pulse Overclock should boost fire rate (lower delay).");

            // Negative trade-offs
            Assert.Greater(effective.ReloadDurationSec, baseStats.ReloadDurationSec, "Extended mag + overclock should slow reload.");
            Assert.Less(effective.MoveSpeedMultiplier, baseStats.MoveSpeedMultiplier, "Extended mag should reduce move speed.");
            Assert.Less(effective.AutoFireMaxRangeMeters, baseStats.AutoFireMaxRangeMeters, "Suppressor should reduce effective range.");
            Assert.Greater(effective.RecoilForce, baseStats.RecoilForce, "Suppressor + overclock should increase recoil.");
        }

        [Test]
        public void ResolveEffectiveStats_ExtremeDeltas_ClampSafelyAndPreserveSniperAutoFireRule()
        {
            var catalog = new DefaultCatalogRegistry();
            Assert.IsTrue(catalog.TryGetWeapon("wpn_longbow_rail", out WeaponDefinition sniper));

            var extremeOptions = new[]
            {
                new AttachmentPreviewOption(
                    "test_extreme", "Extreme", AttachmentMountSlot.Barrel, "MuzzleMount", "test",
                    false, false, 1f, 1f, 1f,
                    new AttachmentStatDelta(
                        damageDelta: 999f,
                        delayMultiplier: 0.001f,
                        spreadDelta: -999f,
                        rangeDeltaMeters: 999f,
                        clipSizeDelta: -999,
                        reloadSpeedMultiplier: 999f,
                        recoilMultiplier: 999f,
                        moveSpeedMultiplier: 999f,
                        aimZoomDelta: -999f))
            };

            ResolvedWeaponStats effective = AttachmentStatAggregator.ResolveEffectiveStats(sniper, extremeOptions, catalog);

            Assert.AreEqual(WeaponStatResolver.MinClipSize, effective.ClipSize);
            Assert.AreEqual(WeaponStatResolver.MinDelayBetweenShots, effective.DelayBetweenShots, 0.0001f);
            Assert.AreEqual(0f, effective.BulletSpreadAngle, 0.0001f);
            Assert.AreEqual(WeaponStatResolver.MinReloadDurationSec, effective.ReloadDurationSec, 0.0001f);
            Assert.AreEqual(AttachmentStatAggregator.MaxDamageBody, effective.DamageBody, 0.0001f);
            Assert.AreEqual(AttachmentStatAggregator.MaxRecoilForce, effective.RecoilForce, 0.0001f);
            Assert.AreEqual(AttachmentStatAggregator.MaxMoveSpeedMultiplier, effective.MoveSpeedMultiplier, 0.0001f);
            Assert.AreEqual(WeaponStatResolver.MinAimZoomRatio, effective.AimZoomRatio, 0.0001f);
            Assert.IsFalse(effective.AutoFireAllowed, "Sniper must never auto-fire regardless of attachments.");
            Assert.AreEqual(0f, effective.AutoFireMaxRangeMeters, 0.0001f);
        }
    }
}
