using System;
using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Combat;
using FPS.Core.Models;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class WeaponStatResolverTests
    {
        private DefaultCatalogRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _registry = new DefaultCatalogRegistry();
        }

        [Test]
        public void Resolve_AllWeaponAndModCombinations_MaintainSafeInvariants()
        {
            foreach (WeaponDefinition weapon in _registry.GetAllWeapons())
            {
                IReadOnlyList<WeaponAttachmentMod> optics = _registry.GetModsForWeaponSlot(weapon.Id, ModSlotType.Optic);
                IReadOnlyList<WeaponAttachmentMod> barrels = _registry.GetModsForWeaponSlot(weapon.Id, ModSlotType.Barrel);
                IReadOnlyList<WeaponAttachmentMod> mags = _registry.GetModsForWeaponSlot(weapon.Id, ModSlotType.Magazine);
                IReadOnlyList<WeaponAttachmentMod> sigs = _registry.GetModsForWeaponSlot(weapon.Id, ModSlotType.Signature);

                foreach (WeaponAttachmentMod optic in optics)
                foreach (WeaponAttachmentMod barrel in barrels)
                foreach (WeaponAttachmentMod mag in mags)
                foreach (WeaponAttachmentMod sig in sigs)
                {
                    ResolvedWeaponStats resolved = WeaponStatResolver.Resolve(
                        weapon,
                        new[] { optic, barrel, mag, sig });

                    Assert.GreaterOrEqual(resolved.ClipSize, WeaponStatResolver.MinClipSize);
                    Assert.GreaterOrEqual(resolved.DelayBetweenShots, WeaponStatResolver.MinDelayBetweenShots);
                    Assert.GreaterOrEqual(resolved.BulletSpreadAngle, 0f);
                    Assert.GreaterOrEqual(resolved.BulletsPerShot, 1);
                    Assert.GreaterOrEqual(resolved.ReloadDurationSec, WeaponStatResolver.MinReloadDurationSec);
                    Assert.GreaterOrEqual(resolved.AimZoomRatio, WeaponStatResolver.MinAimZoomRatio);
                    Assert.LessOrEqual(resolved.AimZoomRatio, WeaponStatResolver.MaxAimZoomRatio);
                    Assert.AreEqual(sig.SignatureBehavior, resolved.ActiveSignatureBehavior);
                    Assert.AreEqual(4, resolved.EquippedModIds.Count);
                }
            }
        }

        [Test]
        public void Resolve_EnforcesKillCriteria2_SniperAndLauncherNeverAutoFire()
        {
            Assert.IsTrue(_registry.TryGetWeapon("wpn_longbow_rail", out WeaponDefinition railgun));
            Assert.IsTrue(_registry.TryGetWeapon("wpn_thumper_plasma", out WeaponDefinition launcher));
            Assert.IsTrue(_registry.TryGetWeapon("wpn_ar9_pulse", out WeaponDefinition ar9));

            ResolvedWeaponStats resolvedRail = WeaponStatResolver.Resolve(railgun);
            ResolvedWeaponStats resolvedLauncher = WeaponStatResolver.Resolve(launcher);
            ResolvedWeaponStats resolvedAr9 = WeaponStatResolver.Resolve(ar9);

            Assert.IsFalse(resolvedRail.AutoFireAllowed);
            Assert.AreEqual(0f, resolvedRail.AutoFireMaxRangeMeters);
            Assert.IsFalse(resolvedLauncher.AutoFireAllowed);
            Assert.AreEqual(0f, resolvedLauncher.AutoFireMaxRangeMeters);
            Assert.IsTrue(resolvedAr9.AutoFireAllowed);
            Assert.Greater(resolvedAr9.AutoFireMaxRangeMeters, 0f);
        }

        [Test]
        public void Resolve_ClampsExtremeNegativeClipAndDelayDeltas()
        {
            var extremeWeapon = new WeaponDefinition(
                id: "wpn_test_extreme",
                displayName: "Extreme Test",
                slotType: WeaponSlotType.Primary,
                shootType: WeaponShootType.Automatic,
                baseDamageBody: 10f,
                baseDamageHead: 20f,
                delayBetweenShots: 0.04f,
                bulletSpreadAngle: 0.5f,
                bulletsPerShot: 1,
                clipSize: 2,
                reloadDurationSec: 1.0f,
                aimZoomRatio: 0.8f,
                recoilForce: 0.5f,
                autoFireMaxRangeMeters: 20f,
                autoFireAllowed: true,
                projectileSpeed: 50f,
                splashRadiusMeters: 0f,
                availableModIds: Array.Empty<string>());

            var extremeMod = new WeaponAttachmentMod(
                id: "mod_extreme",
                weaponId: string.Empty,
                slot: ModSlotType.Magazine,
                displayName: "Extreme Mod",
                scrapCost: 0,
                description: "Clamping test",
                spreadDelta: -10f,
                delayBetweenShotsMultiplier: 0.1f,
                clipSizeDelta: -10);

            ResolvedWeaponStats resolved = WeaponStatResolver.Resolve(extremeWeapon, new[] { extremeMod });

            Assert.AreEqual(WeaponStatResolver.MinClipSize, resolved.ClipSize);
            Assert.AreEqual(WeaponStatResolver.MinDelayBetweenShots, resolved.DelayBetweenShots, 0.0001f);
            Assert.AreEqual(0f, resolved.BulletSpreadAngle);
        }

        [Test]
        public void Resolve_TungstenSlugAndHeatVentAndSuppressor_ApplyMechanicalOverrides()
        {
            Assert.IsTrue(_registry.TryGetWeapon("wpn_breacher12_shotgun", out WeaponDefinition shotgun));
            Assert.IsTrue(_registry.TryGetMod("barrel_suppressor", out WeaponAttachmentMod suppressor));
            Assert.IsTrue(_registry.TryGetMod("mag_heat_vent", out WeaponAttachmentMod heatVent));
            Assert.IsTrue(_registry.TryGetMod("sig_breacher_tungsten_slug", out WeaponAttachmentMod slug));

            ResolvedWeaponStats resolved = WeaponStatResolver.Resolve(
                shotgun,
                new[] { suppressor, heatVent, slug });

            Assert.AreEqual(1, resolved.BulletsPerShot);
            Assert.AreEqual(82f, resolved.DamageBody, 0.001f);
            Assert.AreEqual(128f, resolved.DamageHead, 0.001f);
            Assert.IsTrue(resolved.SuppressRadarBlip);
            Assert.IsTrue(resolved.UseHeatVentOverload);
            Assert.AreEqual(SignatureBehavior.SlugConversion, resolved.ActiveSignatureBehavior);
        }

        [Test]
        public void Resolve_RejectsDuplicateSlotOrForeignWeaponMod()
        {
            Assert.IsTrue(_registry.TryGetWeapon("wpn_ar9_pulse", out WeaponDefinition ar9));
            Assert.IsTrue(_registry.TryGetMod("optic_holo_reflex", out WeaponAttachmentMod optic1));
            Assert.IsTrue(_registry.TryGetMod("optic_recon_25x", out WeaponAttachmentMod optic2));
            Assert.IsTrue(_registry.TryGetMod("sig_vectork_kinetic_ramp", out WeaponAttachmentMod vectorSig));

            Assert.Throws<ArgumentException>(() =>
                WeaponStatResolver.Resolve(ar9, new[] { optic1, optic2 }));

            Assert.Throws<ArgumentException>(() =>
                WeaponStatResolver.Resolve(ar9, new[] { vectorSig }));
        }
    }
}
