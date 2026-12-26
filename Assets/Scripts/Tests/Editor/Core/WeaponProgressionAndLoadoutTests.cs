using System;
using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Combat;
using FPS.Core.Meta;
using FPS.Core.Models;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class WeaponProgressionAndLoadoutTests
    {
        private DefaultCatalogRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _registry = new DefaultCatalogRegistry();
        }

        [Test]
        public void Weapons_ArAndSmgKillInTwoToThreeBodyShots_AllFirearmsOneShotHeadshot()
        {
            Assert.IsTrue(_registry.TryGetWeapon("wpn_ar9_pulse", out WeaponDefinition ar));
            Assert.IsTrue(_registry.TryGetWeapon("wpn_vectork_smg", out WeaponDefinition smg));

            int arBodyShotsToKill = (int)Math.Ceiling(100f / ar.BaseDamageBody);
            int smgBodyShotsToKill = (int)Math.Ceiling(100f / smg.BaseDamageBody);

            Assert.That(arBodyShotsToKill, Is.InRange(2, 3), "AR-9 should kill 100 HP target in 2-3 body shots.");
            Assert.That(smgBodyShotsToKill, Is.InRange(2, 3), "Vector-K should kill 100 HP target in 2-3 body shots.");

            var coreMvpIds = new HashSet<string>
            {
                "wpn_ar9_pulse",
                "wpn_vectork_smg",
                "wpn_breacher12_shotgun",
                "wpn_longbow_rail",
                "wpn_magnum_sidearm",
                "wpn_thumper_plasma"
            };

            foreach (WeaponDefinition weapon in _registry.GetAllWeapons())
            {
                ResolvedWeaponStats resolved = WeaponStatResolver.Resolve(weapon);
                float totalHeadshotDamage = resolved.DamageHead * resolved.BulletsPerShot;
                Assert.Greater(
                    resolved.DamageHead,
                    resolved.DamageBody,
                    $"Weapon '{weapon.Id}' must have headshot damage greater than body damage.");
                if (coreMvpIds.Contains(weapon.Id))
                {
                    Assert.GreaterOrEqual(
                        totalHeadshotDamage,
                        100f,
                        $"Core weapon '{weapon.Id}' must deal 100+ headshot damage for 1-shot headshots.");
                }
            }
        }

        [Test]
        public void WeaponProgressionTrack_AllCatalogModsHaveValidRequiredLevels()
        {
            Assert.AreEqual(1, WeaponProgressionTrack.GetWeaponLevel(0));
            Assert.AreEqual(WeaponProgressionTrack.MaxLevel, WeaponProgressionTrack.GetWeaponLevel(10000));

            foreach (WeaponAttachmentMod mod in _registry.GetAllMods())
            {
                int reqLevel = WeaponProgressionTrack.GetRequiredLevel(mod.Id);
                Assert.That(
                    reqLevel,
                    Is.InRange(WeaponProgressionTrack.MinLevel, WeaponProgressionTrack.MaxLevel),
                    $"Mod '{mod.Id}' has out-of-range unlock level {reqLevel}.");
            }

            Assert.IsTrue(WeaponProgressionTrack.IsModUnlocked("optic_holo_reflex", 0));
            Assert.IsFalse(WeaponProgressionTrack.IsModUnlocked("sig_ar9_cryo_lock", 0));
            Assert.IsTrue(WeaponProgressionTrack.IsModUnlocked(
                "sig_ar9_cryo_lock",
                WeaponProgressionTrack.GetXpForLevel(10)));

            List<WeaponAttachmentMod> newlyUnlocked = WeaponProgressionTrack.GetNewlyUnlockedMods(
                _registry,
                "wpn_ar9_pulse",
                0,
                WeaponProgressionTrack.GetXpForLevel(3));
            Assert.IsTrue(newlyUnlocked.Exists(m => m.Id == "mag_speed_pull"));
            Assert.IsTrue(newlyUnlocked.Exists(m => m.Id == "barrel_suppressor"));
        }

        [Test]
        public void PlayerProfileRecord_LoadoutSerializationAndMerge_PreserveEquippedAndMonotonicXp()
        {
            var local = new PlayerProfileRecord
            {
                PlayerId = "p1",
                LastUpdatedUtcTicks = 100,
                EquippedPrimaryWeaponId = "wpn_vectork_smg",
                EquippedSidearmWeaponId = "wpn_magnum_sidearm",
                EquippedMeleeId = "mel_fang_karambit",
                EquippedGrenadeId = "gren_ember_hound",
                EquippedTacticalId = "tac_seeker_eye"
            };
            local.AddWeaponXp("wpn_vectork_smg", 300); // Level 3
            local.SetEquippedMod("wpn_vectork_smg", ModSlotType.Optic, "optic_holo_reflex");
            local.SetEquippedMod("wpn_vectork_smg", ModSlotType.Barrel, "barrel_suppressor");
            local.SetEquippedMod("wpn_vectork_smg", ModSlotType.Signature, "sig_vectork_kinetic_ramp"); // Locked at L3

            IReadOnlyList<WeaponAttachmentMod> unlockedOnly =
                local.ResolveEquippedMods("wpn_vectork_smg", _registry, requireUnlocked: true);
            Assert.AreEqual(2, unlockedOnly.Count);

            string json = PlayerProfileSerializer.ToJson(local);
            PlayerProfileRecord roundtrip = PlayerProfileSerializer.FromJson(json);

            Assert.AreEqual("wpn_vectork_smg", roundtrip.EquippedPrimaryWeaponId);
            Assert.AreEqual("mel_fang_karambit", roundtrip.EquippedMeleeId);
            Assert.AreEqual("gren_ember_hound", roundtrip.EquippedGrenadeId);
            Assert.AreEqual("tac_seeker_eye", roundtrip.EquippedTacticalId);
            Assert.AreEqual(300, roundtrip.GetWeaponXp("wpn_vectork_smg"));
            Assert.AreEqual("barrel_suppressor", roundtrip.GetEquippedMod("wpn_vectork_smg", ModSlotType.Barrel));

            var remote = new PlayerProfileRecord
            {
                PlayerId = "p1",
                LastUpdatedUtcTicks = 200,
                EquippedPrimaryWeaponId = "wpn_longbow_rail"
            };
            remote.AddWeaponXp("wpn_vectork_smg", 150);
            remote.AddWeaponXp("wpn_longbow_rail", 500);
            remote.SetEquippedMod("wpn_longbow_rail", ModSlotType.Optic, "optic_recon_25x");

            PlayerProfileRecord merged = PlayerProfileSerializer.MergeCloudAndLocal(local, remote);
            Assert.AreEqual("wpn_longbow_rail", merged.EquippedPrimaryWeaponId);
            Assert.AreEqual(300, merged.GetWeaponXp("wpn_vectork_smg"));
            Assert.AreEqual(500, merged.GetWeaponXp("wpn_longbow_rail"));
            Assert.AreEqual("optic_recon_25x", merged.GetEquippedMod("wpn_longbow_rail", ModSlotType.Optic));
            Assert.AreEqual("barrel_suppressor", merged.GetEquippedMod("wpn_vectork_smg", ModSlotType.Barrel));
        }
    }
}
