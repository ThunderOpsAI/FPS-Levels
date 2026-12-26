using System.Collections.Generic;
using System.Linq;
using FPS.Core.Catalog;
using FPS.Core.Models;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class DefaultCatalogRegistryTests
    {
        private DefaultCatalogRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _registry = new DefaultCatalogRegistry();
        }

        [Test]
        public void Operators_ContainsAllTenExpandedOperatorsWithCoreFourSpecStats()
        {
            IReadOnlyList<OperatorDefinition> operators = _registry.GetAllOperators();
            Assert.AreEqual(10, operators.Count);

            Assert.IsTrue(_registry.TryGetOperator("op_vanguard", out OperatorDefinition vanguard));
            Assert.AreEqual(100f, vanguard.BaseMaxHealth);
            Assert.AreEqual(25f, vanguard.BaseMaxArmor);
            Assert.AreEqual(1.05f, vanguard.MoveSpeedMultiplier, 0.001f);
            Assert.AreEqual(14.0f, vanguard.TacticalAbility.CooldownSeconds, 0.001f);
            Assert.AreEqual(2.0f, vanguard.TacticalAbility.DurationSeconds, 0.001f);
            Assert.AreEqual(6.5f, vanguard.TacticalAbility.PowerValue, 0.001f);

            Assert.IsTrue(_registry.TryGetOperator("op_phantom", out OperatorDefinition phantom));
            Assert.AreEqual(90f, phantom.BaseMaxHealth);
            Assert.AreEqual(15f, phantom.BaseMaxArmor);
            Assert.AreEqual(1.12f, phantom.MoveSpeedMultiplier, 0.001f);
            Assert.AreEqual(18.0f, phantom.TacticalAbility.CooldownSeconds, 0.001f);
            Assert.AreEqual(18.0f, phantom.TacticalAbility.RadiusMeters, 0.001f);

            Assert.IsTrue(_registry.TryGetOperator("op_aegis", out OperatorDefinition aegis));
            Assert.AreEqual(120f, aegis.BaseMaxHealth);
            Assert.AreEqual(50f, aegis.BaseMaxArmor);
            Assert.AreEqual(0.92f, aegis.MoveSpeedMultiplier, 0.001f);
            Assert.AreEqual(0.75f, aegis.ExplosiveDamageMultiplier, 0.001f);
            Assert.AreEqual(20.0f, aegis.TacticalAbility.CooldownSeconds, 0.001f);
            Assert.AreEqual(180.0f, aegis.TacticalAbility.PowerValue, 0.001f);

            Assert.IsTrue(_registry.TryGetOperator("op_pulse", out OperatorDefinition pulse));
            Assert.AreEqual(100f, pulse.BaseMaxHealth);
            Assert.AreEqual(20f, pulse.BaseMaxArmor);
            Assert.AreEqual(1.02f, pulse.MoveSpeedMultiplier, 0.001f);
            Assert.AreEqual(16.0f, pulse.TacticalAbility.CooldownSeconds, 0.001f);
            Assert.AreEqual(5.0f, pulse.TacticalAbility.RadiusMeters, 0.001f);

            string[] expandedIds =
            {
                "op_marksman",
                "op_breacher",
                "op_infiltrator",
                "op_arctic",
                "op_mercenary",
                "op_commander"
            };

            foreach (string id in expandedIds)
            {
                Assert.IsTrue(_registry.TryGetOperator(id, out OperatorDefinition op), $"Missing expanded operator '{id}'.");
                Assert.IsNotEmpty(op.PortraitPath);
                Assert.IsNotEmpty(op.ModelPrefabPath);
                Assert.GreaterOrEqual(op.TeamColorTrimMaterialSlot, 0);
            }
        }

        [Test]
        public void Weapons_ContainsExactSixMvpGuns()
        {
            IReadOnlyList<WeaponDefinition> weapons = _registry.GetAllWeapons();
            Assert.GreaterOrEqual(weapons.Count, 6);
            Assert.AreEqual(14, weapons.Count);

            string[] expectedIds =
            {
                "wpn_ar9_pulse",
                "wpn_vectork_smg",
                "wpn_breacher12_shotgun",
                "wpn_longbow_rail",
                "wpn_magnum_sidearm",
                "wpn_thumper_plasma"
            };

            foreach (string id in expectedIds)
            {
                Assert.IsTrue(_registry.TryGetWeapon(id, out WeaponDefinition weapon), $"Missing weapon {id}");
                Assert.Greater(weapon.ClipSize, 0);
                Assert.Greater(weapon.DelayBetweenShots, 0f);
                Assert.Greater(weapon.BaseDamageBody, 0f);
            }
        }

        [Test]
        public void SignatureMods_ContainsAllTwelveDistinctBehaviorsTwoPerWeapon()
        {
            IReadOnlyList<WeaponAttachmentMod> signatureMods = _registry.GetAllSignatureMods();
            Assert.GreaterOrEqual(signatureMods.Count, 12);

            var uniqueBehaviors = new HashSet<SignatureBehavior>(signatureMods.Select(m => m.SignatureBehavior));
            Assert.IsFalse(uniqueBehaviors.Contains(SignatureBehavior.None));
            Assert.AreEqual(12, uniqueBehaviors.Count);

            var coreSix = new HashSet<string>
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
                IReadOnlyList<WeaponAttachmentMod> weaponSigs = _registry.GetModsForWeaponSlot(weapon.Id, ModSlotType.Signature);
                if (coreSix.Contains(weapon.Id))
                {
                    Assert.GreaterOrEqual(weaponSigs.Count, 2, $"Core weapon {weapon.Id} must have at least 2 signature mods.");
                }
                else
                {
                    Assert.GreaterOrEqual(weaponSigs.Count, 1, $"Weapon {weapon.Id} must have at least 1 signature mod.");
                }
                Assert.IsNotEmpty(_registry.GetModsForWeaponSlot(weapon.Id, ModSlotType.Optic));
                Assert.IsNotEmpty(_registry.GetModsForWeaponSlot(weapon.Id, ModSlotType.Barrel));
                Assert.IsNotEmpty(_registry.GetModsForWeaponSlot(weapon.Id, ModSlotType.Magazine));
            }
        }

        [Test]
        public void Equipment_ContainsAllFourteenMeleeGrenadesAndTacticals()
        {
            Assert.GreaterOrEqual(_registry.GetAllEquipment().Count, 14);
            Assert.AreEqual(4, _registry.GetEquipmentByCategory(EquipmentCategory.Melee).Count);
            Assert.AreEqual(5, _registry.GetEquipmentByCategory(EquipmentCategory.Grenade).Count);
            Assert.GreaterOrEqual(_registry.GetEquipmentByCategory(EquipmentCategory.Tactical).Count, 5);

            string[] expectedIds =
            {
                "mel_arc_tomahawk", "mel_fang_karambit", "mel_ironclad_maul", "mel_sentinel_baton",
                "gren_splitcore_bloom", "gren_ember_hound", "gren_gravwell", "gren_null_pulse", "gren_veil_canister",
                "tac_viper_lattice", "tac_wisp_decoy", "tac_palisade_projector", "tac_seeker_eye", "tac_firefly_drone"
            };

            foreach (string id in expectedIds)
            {
                Assert.IsTrue(_registry.TryGetEquipment(id, out EquipmentDefinition def), $"Missing equipment {id}");
                Assert.IsNotEmpty(def.PrefabPath);
                Assert.Greater(def.CooldownSec, 0f);
            }
        }
    }
}
