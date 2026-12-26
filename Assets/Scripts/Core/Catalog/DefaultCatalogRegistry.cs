using System;
using System.Collections.Generic;
using FPS.Core.Models;

namespace FPS.Core.Catalog
{
    /// <summary>
    /// Pure C# data-driven registry containing the MVP catalog of 4 Operators,
    /// 6 Weapons, and Gunsmith Attachment Mods (Optic, Barrel, Magazine, and 12 Signature Mods).
    /// </summary>
    public sealed class DefaultCatalogRegistry
    {
        private static readonly string[] SharedStandardModIds =
        {
            "optic_holo_reflex",
            "optic_recon_25x",
            "optic_thermal_threat",
            "barrel_suppressor",
            "barrel_rifled_choke",
            "barrel_accelerator",
            "mag_speed_pull",
            "mag_extended_drum",
            "mag_heat_vent"
        };

        private readonly OperatorRegistry _operatorRegistry;
        private readonly Dictionary<string, WeaponDefinition> _weapons;
        private readonly Dictionary<string, WeaponAttachmentMod> _mods;
        private readonly Dictionary<string, EquipmentDefinition> _equipment;
        private readonly List<WeaponDefinition> _weaponList;
        private readonly List<WeaponAttachmentMod> _modList;
        private readonly List<EquipmentDefinition> _equipmentList;

        public OperatorRegistry Operators => _operatorRegistry;

        public DefaultCatalogRegistry(OperatorRegistry operatorRegistry = null)
        {
            _operatorRegistry = operatorRegistry ?? OperatorRegistry.CreateDefault();
            _weaponList = BuildWeapons();
            _modList = BuildMods();
            _equipmentList = BuildEquipment();

            _weapons = new Dictionary<string, WeaponDefinition>(_weaponList.Count, StringComparer.Ordinal);
            foreach (WeaponDefinition weapon in _weaponList)
            {
                _weapons.Add(weapon.Id, weapon);
            }

            _mods = new Dictionary<string, WeaponAttachmentMod>(_modList.Count, StringComparer.Ordinal);
            foreach (WeaponAttachmentMod mod in _modList)
            {
                _mods.Add(mod.Id, mod);
            }

            _equipment = new Dictionary<string, EquipmentDefinition>(_equipmentList.Count, StringComparer.Ordinal);
            foreach (EquipmentDefinition item in _equipmentList)
            {
                _equipment.Add(item.Id, item);
            }
        }

        public IReadOnlyList<OperatorDefinition> GetAllOperators() => _operatorRegistry.GetAll();

        public IReadOnlyList<WeaponDefinition> GetAllWeapons() => _weaponList;

        public IReadOnlyList<WeaponAttachmentMod> GetAllMods() => _modList;

        public IReadOnlyList<EquipmentDefinition> GetAllEquipment() => _equipmentList;

        public IReadOnlyList<EquipmentDefinition> GetEquipmentByCategory(EquipmentCategory category)
        {
            var result = new List<EquipmentDefinition>();
            foreach (EquipmentDefinition item in _equipmentList)
            {
                if (item.Category == category)
                {
                    result.Add(item);
                }
            }

            return result;
        }

        public bool TryGetEquipment(string equipmentId, out EquipmentDefinition definition)
        {
            if (string.IsNullOrEmpty(equipmentId))
            {
                definition = null;
                return false;
            }

            return _equipment.TryGetValue(equipmentId, out definition);
        }

        public bool TryGetOperator(string operatorId, out OperatorDefinition definition)
        {
            return _operatorRegistry.TryGet(operatorId, out definition);
        }

        public bool TryGetWeapon(string weaponId, out WeaponDefinition definition)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                definition = null;
                return false;
            }

            return _weapons.TryGetValue(weaponId, out definition);
        }

        public bool TryGetMod(string modId, out WeaponAttachmentMod mod)
        {
            if (string.IsNullOrEmpty(modId))
            {
                mod = null;
                return false;
            }

            return _mods.TryGetValue(modId, out mod);
        }

        public IReadOnlyList<WeaponAttachmentMod> GetModsForWeapon(string weaponId)
        {
            var result = new List<WeaponAttachmentMod>();
            if (!TryGetWeapon(weaponId, out WeaponDefinition weapon))
            {
                return result;
            }

            foreach (string modId in weapon.AvailableModIds)
            {
                if (_mods.TryGetValue(modId, out WeaponAttachmentMod mod))
                {
                    result.Add(mod);
                }
            }

            return result;
        }

        public IReadOnlyList<WeaponAttachmentMod> GetModsForWeaponSlot(string weaponId, ModSlotType slot)
        {
            var result = new List<WeaponAttachmentMod>();
            foreach (WeaponAttachmentMod mod in GetModsForWeapon(weaponId))
            {
                if (mod.Slot == slot)
                {
                    result.Add(mod);
                }
            }

            return result;
        }

        public IReadOnlyList<WeaponAttachmentMod> GetAllSignatureMods()
        {
            var result = new List<WeaponAttachmentMod>();
            foreach (WeaponAttachmentMod mod in _modList)
            {
                if (mod.Slot == ModSlotType.Signature)
                {
                    result.Add(mod);
                }
            }

            return result;
        }

        private static string[] CombineModIds(params string[] signatureIds)
        {
            var ids = new string[SharedStandardModIds.Length + signatureIds.Length];
            Array.Copy(SharedStandardModIds, 0, ids, 0, SharedStandardModIds.Length);
            Array.Copy(signatureIds, 0, ids, SharedStandardModIds.Length, signatureIds.Length);
            return ids;
        }

        // Operators are now loaded data-driven via OperatorRegistry (Assets/StreamingAssets/Catalogs/operators.json).

        private static List<WeaponDefinition> BuildWeapons()
        {
            return new List<WeaponDefinition>
            {
                new WeaponDefinition(
                    id: "wpn_ar9_pulse",
                    displayName: "AR-9 Pulse Rifle",
                    slotType: WeaponSlotType.Primary,
                    shootType: WeaponShootType.Automatic,
                    baseDamageBody: 38.0f,
                    baseDamageHead: 105.0f,
                    delayBetweenShots: 0.10f,
                    bulletSpreadAngle: 1.8f,
                    bulletsPerShot: 1,
                    clipSize: 30,
                    reloadDurationSec: 1.7f,
                    aimZoomRatio: 0.78f,
                    recoilForce: 0.45f,
                    autoFireMaxRangeMeters: 38.0f,
                    autoFireAllowed: true,
                    projectileSpeed: 95.0f,
                    splashRadiusMeters: 0.0f,
                    availableModIds: CombineModIds("sig_ar9_cryo_lock", "sig_ar9_ricochet")),

                new WeaponDefinition(
                    id: "wpn_vectork_smg",
                    displayName: "Vector-K SMG",
                    slotType: WeaponSlotType.Primary,
                    shootType: WeaponShootType.Automatic,
                    baseDamageBody: 34.0f,
                    baseDamageHead: 100.0f,
                    delayBetweenShots: 60.0f / 900.0f,
                    bulletSpreadAngle: 2.6f,
                    bulletsPerShot: 1,
                    clipSize: 36,
                    reloadDurationSec: 1.4f,
                    aimZoomRatio: 0.85f,
                    recoilForce: 0.32f,
                    autoFireMaxRangeMeters: 24.0f,
                    autoFireAllowed: true,
                    projectileSpeed: 88.0f,
                    splashRadiusMeters: 0.0f,
                    availableModIds: CombineModIds("sig_vectork_kinetic_ramp", "sig_vectork_vampiric_siphon")),

                new WeaponDefinition(
                    id: "wpn_breacher12_shotgun",
                    displayName: "Breacher-12",
                    slotType: WeaponSlotType.Primary,
                    shootType: WeaponShootType.Manual,
                    baseDamageBody: 15.0f,
                    baseDamageHead: 20.0f,
                    delayBetweenShots: 60.0f / 90.0f,
                    bulletSpreadAngle: 6.5f,
                    bulletsPerShot: 8,
                    clipSize: 6,
                    reloadDurationSec: 0.45f,
                    aimZoomRatio: 0.88f,
                    recoilForce: 1.20f,
                    autoFireMaxRangeMeters: 12.0f,
                    autoFireAllowed: true,
                    projectileSpeed: 75.0f,
                    splashRadiusMeters: 0.0f,
                    availableModIds: CombineModIds("sig_breacher_tungsten_slug", "sig_breacher_dragons_breath")),

                new WeaponDefinition(
                    id: "wpn_longbow_rail",
                    displayName: "Longbow Railgun",
                    slotType: WeaponSlotType.Primary,
                    shootType: WeaponShootType.Charge,
                    baseDamageBody: 68.0f,
                    baseDamageHead: 125.0f,
                    delayBetweenShots: 0.95f,
                    bulletSpreadAngle: 0.15f,
                    bulletsPerShot: 1,
                    clipSize: 4,
                    reloadDurationSec: 2.2f,
                    aimZoomRatio: 0.42f,
                    recoilForce: 1.40f,
                    autoFireMaxRangeMeters: 0.0f,
                    autoFireAllowed: false,
                    projectileSpeed: 180.0f,
                    splashRadiusMeters: 0.0f,
                    availableModIds: CombineModIds("sig_longbow_chain_arc", "sig_longbow_emp_piercer")),

                new WeaponDefinition(
                    id: "wpn_magnum_sidearm",
                    displayName: "Kestrel .44",
                    slotType: WeaponSlotType.Sidearm,
                    shootType: WeaponShootType.Manual,
                    baseDamageBody: 48.0f,
                    baseDamageHead: 110.0f,
                    delayBetweenShots: 60.0f / 220.0f,
                    bulletSpreadAngle: 1.1f,
                    bulletsPerShot: 1,
                    clipSize: 6,
                    reloadDurationSec: 1.3f,
                    aimZoomRatio: 0.82f,
                    recoilForce: 0.85f,
                    autoFireMaxRangeMeters: 30.0f,
                    autoFireAllowed: true,
                    projectileSpeed: 110.0f,
                    splashRadiusMeters: 0.0f,
                    availableModIds: CombineModIds("sig_magnum_quick_draw", "sig_magnum_tracker_dart")),

                new WeaponDefinition(
                    id: "wpn_thumper_plasma",
                    displayName: "Thumper GL",
                    slotType: WeaponSlotType.Primary,
                    shootType: WeaponShootType.Manual,
                    baseDamageBody: 85.0f,
                    baseDamageHead: 115.0f,
                    delayBetweenShots: 0.85f,
                    bulletSpreadAngle: 1.2f,
                    bulletsPerShot: 1,
                    clipSize: 3,
                    reloadDurationSec: 2.4f,
                    aimZoomRatio: 0.85f,
                    recoilForce: 1.10f,
                    autoFireMaxRangeMeters: 0.0f,
                    autoFireAllowed: false,
                    projectileSpeed: 36.0f,
                    splashRadiusMeters: 3.5f,
                    availableModIds: CombineModIds("sig_thumper_proximity_mine", "sig_thumper_vortex_pull")),

                // P1 Round 3 — 8 new firearms (TUNING-UNVERIFIED until PlayMode balance pass)
                new WeaponDefinition(
                    id: "wpn_valkyrie_lmg",
                    displayName: "Valkyrie LMG",
                    slotType: WeaponSlotType.Primary,
                    shootType: WeaponShootType.Automatic,
                    baseDamageBody: 32.0f,
                    baseDamageHead: 72.0f,
                    delayBetweenShots: 60.0f / 700.0f,
                    bulletSpreadAngle: 2.4f,
                    bulletsPerShot: 1,
                    clipSize: 80,
                    reloadDurationSec: 3.2f,
                    aimZoomRatio: 0.82f,
                    recoilForce: 0.65f,
                    autoFireMaxRangeMeters: 42.0f,
                    autoFireAllowed: true,
                    projectileSpeed: 98.0f,
                    splashRadiusMeters: 0.0f,
                    availableModIds: CombineModIds("att_sig_arc_capacitor"),
                    moveSpeedMultiplier: 0.88f),

                new WeaponDefinition(
                    id: "wpn_spectre_pdw",
                    displayName: "Spectre PDW",
                    slotType: WeaponSlotType.Primary,
                    shootType: WeaponShootType.Automatic,
                    baseDamageBody: 26.0f,
                    baseDamageHead: 64.0f,
                    delayBetweenShots: 60.0f / 980.0f,
                    bulletSpreadAngle: 2.3f,
                    bulletsPerShot: 1,
                    clipSize: 40,
                    reloadDurationSec: 1.35f,
                    aimZoomRatio: 0.86f,
                    recoilForce: 0.28f,
                    autoFireMaxRangeMeters: 22.0f,
                    autoFireAllowed: true,
                    projectileSpeed: 86.0f,
                    splashRadiusMeters: 0.0f,
                    availableModIds: CombineModIds("att_sig_emp_core"),
                    moveSpeedMultiplier: 1.04f),

                new WeaponDefinition(
                    id: "wpn_anvil_battle_rifle",
                    displayName: "Anvil Battle Rifle",
                    slotType: WeaponSlotType.Primary,
                    shootType: WeaponShootType.Manual,
                    baseDamageBody: 48.0f,
                    baseDamageHead: 112.0f,
                    delayBetweenShots: 60.0f / 320.0f,
                    bulletSpreadAngle: 0.9f,
                    bulletsPerShot: 1,
                    clipSize: 20,
                    reloadDurationSec: 1.9f,
                    aimZoomRatio: 0.68f,
                    recoilForce: 0.78f,
                    autoFireMaxRangeMeters: 52.0f,
                    autoFireAllowed: false,
                    projectileSpeed: 120.0f,
                    splashRadiusMeters: 0.0f,
                    availableModIds: CombineModIds("att_sig_cryo_coil")),

                new WeaponDefinition(
                    id: "wpn_viper_machine_pistol",
                    displayName: "Viper Machine Pistol",
                    slotType: WeaponSlotType.Sidearm,
                    shootType: WeaponShootType.Automatic,
                    baseDamageBody: 20.0f,
                    baseDamageHead: 48.0f,
                    delayBetweenShots: 60.0f / 1050.0f,
                    bulletSpreadAngle: 3.1f,
                    bulletsPerShot: 1,
                    clipSize: 24,
                    reloadDurationSec: 1.25f,
                    aimZoomRatio: 0.88f,
                    recoilForce: 0.42f,
                    autoFireMaxRangeMeters: 18.0f,
                    autoFireAllowed: true,
                    projectileSpeed: 80.0f,
                    splashRadiusMeters: 0.0f,
                    availableModIds: CombineModIds("att_sig_arc_capacitor")),

                new WeaponDefinition(
                    id: "wpn_talon_tac_9mm",
                    displayName: "Talon Tac-9mm",
                    slotType: WeaponSlotType.Sidearm,
                    shootType: WeaponShootType.Manual,
                    baseDamageBody: 29.0f,
                    baseDamageHead: 74.0f,
                    delayBetweenShots: 60.0f / 420.0f,
                    bulletSpreadAngle: 1.2f,
                    bulletsPerShot: 1,
                    clipSize: 15,
                    reloadDurationSec: 1.15f,
                    aimZoomRatio: 0.86f,
                    recoilForce: 0.36f,
                    autoFireMaxRangeMeters: 26.0f,
                    autoFireAllowed: true,
                    projectileSpeed: 96.0f,
                    splashRadiusMeters: 0.0f,
                    availableModIds: CombineModIds("att_sig_emp_core")),

                new WeaponDefinition(
                    id: "wpn_helix_burst_ar",
                    displayName: "Helix Burst AR",
                    slotType: WeaponSlotType.Primary,
                    shootType: WeaponShootType.Automatic,
                    baseDamageBody: 34.0f,
                    baseDamageHead: 84.0f,
                    delayBetweenShots: 60.0f / 680.0f,
                    bulletSpreadAngle: 1.3f,
                    bulletsPerShot: 1,
                    clipSize: 30,
                    reloadDurationSec: 1.65f,
                    aimZoomRatio: 0.76f,
                    recoilForce: 0.38f,
                    autoFireMaxRangeMeters: 44.0f,
                    autoFireAllowed: true,
                    projectileSpeed: 105.0f,
                    splashRadiusMeters: 0.0f,
                    availableModIds: CombineModIds("att_sig_cryo_coil")),

                new WeaponDefinition(
                    id: "wpn_vortex_auto_shotgun",
                    displayName: "Vortex Auto Shotgun",
                    slotType: WeaponSlotType.Primary,
                    shootType: WeaponShootType.Automatic,
                    baseDamageBody: 14.0f,
                    baseDamageHead: 20.0f,
                    delayBetweenShots: 60.0f / 260.0f,
                    bulletSpreadAngle: 7.2f,
                    bulletsPerShot: 6,
                    clipSize: 10,
                    reloadDurationSec: 2.3f,
                    aimZoomRatio: 0.88f,
                    recoilForce: 1.05f,
                    autoFireMaxRangeMeters: 14.0f,
                    autoFireAllowed: true,
                    projectileSpeed: 72.0f,
                    splashRadiusMeters: 0.0f,
                    availableModIds: CombineModIds("att_sig_arc_capacitor")),

                new WeaponDefinition(
                    id: "wpn_obsidian_amr",
                    displayName: "Obsidian AMR",
                    slotType: WeaponSlotType.Primary,
                    shootType: WeaponShootType.Charge,
                    baseDamageBody: 98.0f,
                    baseDamageHead: 190.0f,
                    delayBetweenShots: 1.45f,
                    bulletSpreadAngle: 0.08f,
                    bulletsPerShot: 1,
                    clipSize: 5,
                    reloadDurationSec: 2.8f,
                    aimZoomRatio: 0.32f,
                    recoilForce: 1.85f,
                    autoFireMaxRangeMeters: 0.0f,
                    autoFireAllowed: false,
                    projectileSpeed: 210.0f,
                    splashRadiusMeters: 0.0f,
                    availableModIds: CombineModIds("att_sig_emp_core"),
                    moveSpeedMultiplier: 0.86f)
            };
        }

        private static List<EquipmentDefinition> BuildEquipment()
        {
            return new List<EquipmentDefinition>
            {
                // Melee (4) — Assets/Resources/Weapons/<id>.prefab
                new EquipmentDefinition(
                    id: "mel_arc_tomahawk",
                    displayName: "Arc Tomahawk",
                    category: EquipmentCategory.Melee,
                    prefabPath: "Weapons/mel_arc_tomahawk",
                    damage: 70.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 2.4f, // TUNING-UNVERIFIED
                    cooldownSec: 0.75f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 0.25f, // TUNING-UNVERIFIED
                    maxCharges: 1), // TUNING-UNVERIFIED

                new EquipmentDefinition(
                    id: "mel_fang_karambit",
                    displayName: "Fang Karambit",
                    category: EquipmentCategory.Melee,
                    prefabPath: "Weapons/mel_fang_karambit",
                    damage: 55.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 2.0f, // TUNING-UNVERIFIED
                    cooldownSec: 0.45f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 0.18f, // TUNING-UNVERIFIED
                    maxCharges: 1), // TUNING-UNVERIFIED

                new EquipmentDefinition(
                    id: "mel_ironclad_maul",
                    displayName: "Ironclad Maul",
                    category: EquipmentCategory.Melee,
                    prefabPath: "Weapons/mel_ironclad_maul",
                    damage: 95.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 2.6f, // TUNING-UNVERIFIED
                    cooldownSec: 1.05f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 0.35f, // TUNING-UNVERIFIED
                    maxCharges: 1), // TUNING-UNVERIFIED

                new EquipmentDefinition(
                    id: "mel_sentinel_baton",
                    displayName: "Sentinel Shock Baton",
                    category: EquipmentCategory.Melee,
                    prefabPath: "Weapons/mel_sentinel_baton",
                    damage: 65.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 2.3f, // TUNING-UNVERIFIED
                    cooldownSec: 0.65f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 0.22f, // TUNING-UNVERIFIED
                    maxCharges: 1), // TUNING-UNVERIFIED

                // Grenades (5) — Assets/Resources/Equipment/<id>.prefab
                new EquipmentDefinition(
                    id: "gren_splitcore_bloom",
                    displayName: "Splitcore Bloom",
                    category: EquipmentCategory.Grenade,
                    prefabPath: "Equipment/gren_splitcore_bloom",
                    damage: 90.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 5.0f, // TUNING-UNVERIFIED
                    cooldownSec: 12.0f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 1.6f, // TUNING-UNVERIFIED
                    maxCharges: 2), // TUNING-UNVERIFIED

                new EquipmentDefinition(
                    id: "gren_ember_hound",
                    displayName: "Ember Hound",
                    category: EquipmentCategory.Grenade,
                    prefabPath: "Equipment/gren_ember_hound",
                    damage: 75.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 4.5f, // TUNING-UNVERIFIED
                    cooldownSec: 14.0f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 1.8f, // TUNING-UNVERIFIED
                    maxCharges: 1), // TUNING-UNVERIFIED

                new EquipmentDefinition(
                    id: "gren_gravwell",
                    displayName: "Gravwell",
                    category: EquipmentCategory.Grenade,
                    prefabPath: "Equipment/gren_gravwell",
                    damage: 45.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 5.5f, // TUNING-UNVERIFIED
                    cooldownSec: 15.0f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 1.5f, // TUNING-UNVERIFIED
                    maxCharges: 1), // TUNING-UNVERIFIED

                new EquipmentDefinition(
                    id: "gren_null_pulse",
                    displayName: "Null Pulse",
                    category: EquipmentCategory.Grenade,
                    prefabPath: "Equipment/gren_null_pulse",
                    damage: 35.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 6.0f, // TUNING-UNVERIFIED
                    cooldownSec: 14.0f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 1.4f, // TUNING-UNVERIFIED
                    maxCharges: 1, // TUNING-UNVERIFIED
                    abilityOverlapNote: "Overlaps Cyber Infiltrator hack-spike EMP/disrupt"),

                new EquipmentDefinition(
                    id: "gren_veil_canister",
                    displayName: "Veil Canister",
                    category: EquipmentCategory.Grenade,
                    prefabPath: "Equipment/gren_veil_canister",
                    damage: 0.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 5.5f, // TUNING-UNVERIFIED
                    cooldownSec: 13.0f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 1.2f, // TUNING-UNVERIFIED
                    maxCharges: 2, // TUNING-UNVERIFIED
                    abilityOverlapNote: "Overlaps Urban Mercenary smoke wall"),

                // Tactical Equipment (5) — Assets/Resources/Equipment/<id>.prefab
                new EquipmentDefinition(
                    id: "tac_viper_lattice",
                    displayName: "Viper Lattice",
                    category: EquipmentCategory.Tactical,
                    prefabPath: "Equipment/tac_viper_lattice",
                    damage: 55.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 3.5f, // TUNING-UNVERIFIED
                    cooldownSec: 16.0f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 12.0f, // TUNING-UNVERIFIED
                    maxCharges: 1, // TUNING-UNVERIFIED
                    abilityOverlapNote: "Overlaps Breacher shaped charge"),

                new EquipmentDefinition(
                    id: "tac_wisp_decoy",
                    displayName: "Wisp Decoy",
                    category: EquipmentCategory.Tactical,
                    prefabPath: "Equipment/tac_wisp_decoy",
                    damage: 0.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 4.0f, // TUNING-UNVERIFIED
                    cooldownSec: 14.0f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 10.0f, // TUNING-UNVERIFIED
                    maxCharges: 1), // TUNING-UNVERIFIED

                new EquipmentDefinition(
                    id: "tac_palisade_projector",
                    displayName: "Palisade Projector",
                    category: EquipmentCategory.Tactical,
                    prefabPath: "Equipment/tac_palisade_projector",
                    damage: 0.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 2.5f, // TUNING-UNVERIFIED
                    cooldownSec: 18.0f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 14.0f, // TUNING-UNVERIFIED
                    maxCharges: 1, // TUNING-UNVERIFIED
                    abilityOverlapNote: "Overlaps Aegis barrier"),

                new EquipmentDefinition(
                    id: "tac_seeker_eye",
                    displayName: "Seeker Eye",
                    category: EquipmentCategory.Tactical,
                    prefabPath: "Equipment/tac_seeker_eye",
                    damage: 0.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 12.0f, // TUNING-UNVERIFIED
                    cooldownSec: 16.0f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 12.0f, // TUNING-UNVERIFIED
                    maxCharges: 1, // TUNING-UNVERIFIED
                    abilityOverlapNote: "Overlaps Phantom recon scan"),

                new EquipmentDefinition(
                    id: "tac_firefly_drone",
                    displayName: "Firefly Drone",
                    category: EquipmentCategory.Tactical,
                    prefabPath: "Equipment/tac_firefly_drone",
                    damage: 25.0f, // TUNING-UNVERIFIED
                    rangeOrRadiusMeters: 10.0f, // TUNING-UNVERIFIED
                    cooldownSec: 18.0f, // TUNING-UNVERIFIED
                    fuseOrDurationSec: 10.0f, // TUNING-UNVERIFIED
                    maxCharges: 1, // TUNING-UNVERIFIED
                    abilityOverlapNote: "Overlaps Phantom recon scan"),

                // P1 Round 3 — 5 Operator Traversal / Tactical Pickups (Phase 9)
                new EquipmentDefinition(
                    id: "pickup_glide_wing",
                    displayName: "Glide Wing",
                    category: EquipmentCategory.Tactical,
                    prefabPath: "Equipment/tac_glide_wing",
                    damage: 0.0f,
                    rangeOrRadiusMeters: 0.0f,
                    cooldownSec: 12.0f,
                    fuseOrDurationSec: 6.0f, // Vanguard 6 s glide
                    maxCharges: 1),

                new EquipmentDefinition(
                    id: "pickup_exo_legs",
                    displayName: "Exo-Legs",
                    category: EquipmentCategory.Tactical,
                    prefabPath: "Equipment/tac_leg_exoskeleton",
                    damage: 25.0f,
                    rangeOrRadiusMeters: 3.0f, // Aegis double jump + 3 m landing shockwave
                    cooldownSec: 8.0f,
                    fuseOrDurationSec: 0.0f,
                    maxCharges: 1),

                new EquipmentDefinition(
                    id: "pickup_grip_boots",
                    displayName: "Grip Boots",
                    category: EquipmentCategory.Tactical,
                    prefabPath: "Equipment/tac_mag_boots",
                    damage: 0.0f,
                    rangeOrRadiusMeters: 0.0f,
                    cooldownSec: 10.0f,
                    fuseOrDurationSec: 3.0f, // Phantom 3 s wall run
                    maxCharges: 1),

                new EquipmentDefinition(
                    id: "pickup_recon_uav",
                    displayName: "Recon UAV",
                    category: EquipmentCategory.Tactical,
                    prefabPath: "Equipment/tac_recon_drone",
                    damage: 0.0f,
                    rangeOrRadiusMeters: 12.0f, // Marksman marks enemies within 12 m
                    cooldownSec: 18.0f,
                    fuseOrDurationSec: 8.0f, // for 8 s
                    maxCharges: 1),

                new EquipmentDefinition(
                    id: "pickup_overdrive_cell",
                    displayName: "Overdrive Cell",
                    category: EquipmentCategory.Tactical,
                    prefabPath: "Equipment/tac_capacitor_cell",
                    damage: 0.0f,
                    rangeOrRadiusMeters: 0.0f,
                    cooldownSec: 10.0f,
                    fuseOrDurationSec: 0.0f,
                    maxCharges: 2) // Pulse: 2 dash charges
            };
        }

        private static List<WeaponAttachmentMod> BuildMods()
        {
            return new List<WeaponAttachmentMod>
            {
                // Optics
                new WeaponAttachmentMod(
                    id: "optic_holo_reflex",
                    weaponId: string.Empty,
                    slot: ModSlotType.Optic,
                    displayName: "Holo Reflex",
                    scrapCost: 80,
                    description: "Clean open-frame sight with mild zoom and tighter ADS stability.",
                    spreadDelta: -0.10f,
                    aimZoomDelta: -0.05f),

                new WeaponAttachmentMod(
                    id: "optic_recon_25x",
                    weaponId: string.Empty,
                    slot: ModSlotType.Optic,
                    displayName: "2.5x Recon Scope",
                    scrapCost: 120,
                    description: "Extended magnification optic that tightens spread on mid-to-long sightlines.",
                    spreadDelta: -0.35f,
                    aimZoomDelta: -0.22f),

                new WeaponAttachmentMod(
                    id: "optic_thermal_threat",
                    weaponId: string.Empty,
                    slot: ModSlotType.Optic,
                    displayName: "Thermal Threat Optic",
                    scrapCost: 150,
                    description: "Highlights hostile heat signatures cleanly through smoke and dark cover.",
                    spreadDelta: -0.15f,
                    aimZoomDelta: -0.10f),

                // Barrels
                new WeaponAttachmentMod(
                    id: "barrel_suppressor",
                    weaponId: string.Empty,
                    slot: ModSlotType.Barrel,
                    displayName: "Suppressor",
                    scrapCost: 100,
                    description: "Hides weapon fire blips from enemy radar and compass.",
                    spreadDelta: -0.15f,
                    projectileSpeedMultiplier: 0.92f,
                    suppressRadarBlip: true),

                new WeaponAttachmentMod(
                    id: "barrel_rifled_choke",
                    weaponId: string.Empty,
                    slot: ModSlotType.Barrel,
                    displayName: "Rifled Choke",
                    scrapCost: 110,
                    description: "Tightens pellet and burst dispersion for reliable mid-range clusters.",
                    spreadDelta: -0.65f,
                    projectileSpeedMultiplier: 1.10f),

                new WeaponAttachmentMod(
                    id: "barrel_accelerator",
                    weaponId: string.Empty,
                    slot: ModSlotType.Barrel,
                    displayName: "Accelerator Coil",
                    scrapCost: 130,
                    description: "Boosts projectile velocity by +40% with a minor cyclic delay trade-off.",
                    delayBetweenShotsMultiplier: 1.05f,
                    projectileSpeedMultiplier: 1.40f),

                // Magazines
                new WeaponAttachmentMod(
                    id: "mag_speed_pull",
                    weaponId: string.Empty,
                    slot: ModSlotType.Magazine,
                    displayName: "Speed-Pull Mag",
                    scrapCost: 90,
                    description: "Increases reload speed by 30% for rapid engagements.",
                    reloadSpeedMultiplier: 1.30f),

                new WeaponAttachmentMod(
                    id: "mag_extended_drum",
                    weaponId: string.Empty,
                    slot: ModSlotType.Magazine,
                    displayName: "Extended Drum",
                    scrapCost: 120,
                    description: "Adds +8 rounds per mag with a slight movement speed penalty.",
                    clipSizeDelta: 8,
                    reloadSpeedMultiplier: 0.88f,
                    moveSpeedMultiplier: 0.95f),

                new WeaponAttachmentMod(
                    id: "mag_heat_vent",
                    weaponId: string.Empty,
                    slot: ModSlotType.Magazine,
                    displayName: "Heat-Vent Core",
                    scrapCost: 160,
                    description: "Converts standard reloading into passive OverheatBehavior thermal cooling.",
                    reloadSpeedMultiplier: 1.15f,
                    useHeatVentOverload: true),

                // Signature Mods (12 total, 2 per gun)
                new WeaponAttachmentMod(
                    id: "sig_ar9_cryo_lock",
                    weaponId: "wpn_ar9_pulse",
                    slot: ModSlotType.Signature,
                    displayName: "Cryo-Lock Receiver",
                    scrapCost: 180,
                    description: "Every 4th consecutive hit chills the target, slowing move speed by 30% for 1.5s.",
                    signatureBehavior: SignatureBehavior.CryoSlowOnStack,
                    signatureParamA: 4.0f,
                    signatureParamB: 1.5f),

                new WeaponAttachmentMod(
                    id: "sig_ar9_ricochet",
                    weaponId: "wpn_ar9_pulse",
                    slot: ModSlotType.Signature,
                    displayName: "Tactical Ricochet Rounds",
                    scrapCost: 180,
                    description: "Rounds bounce once off hard surfaces at 1.25x damage to hit behind cover.",
                    signatureBehavior: SignatureBehavior.RicochetOnce,
                    signatureParamA: 1.25f,
                    signatureParamB: 1.0f),

                new WeaponAttachmentMod(
                    id: "sig_vectork_kinetic_ramp",
                    weaponId: "wpn_vectork_smg",
                    slot: ModSlotType.Signature,
                    displayName: "Kinetic Ramp Core",
                    scrapCost: 190,
                    description: "Holding fire ramps ROF from 750 to 1100 RPM over 1.2s while tightening hipfire cone.",
                    delayBetweenShotsMultiplier: 1.20f,
                    signatureBehavior: SignatureBehavior.RampFireRate,
                    signatureParamA: 1100.0f,
                    signatureParamB: 1.2f),

                new WeaponAttachmentMod(
                    id: "sig_vectork_vampiric_siphon",
                    weaponId: "wpn_vectork_smg",
                    slot: ModSlotType.Signature,
                    displayName: "Vampiric Siphon Mag",
                    scrapCost: 190,
                    description: "Eliminations with the final 10 rounds refund 12 rounds instantly into the mag.",
                    signatureBehavior: SignatureBehavior.KillRefundAmmo,
                    signatureParamA: 10.0f,
                    signatureParamB: 12.0f),

                new WeaponAttachmentMod(
                    id: "sig_breacher_tungsten_slug",
                    weaponId: "wpn_breacher12_shotgun",
                    slot: ModSlotType.Signature,
                    displayName: "Tungsten Slug Chamber",
                    scrapCost: 210,
                    description: "Replaces 8 pellets with 1 heavy slug (82 / 128 dmg), extending lethal range to 22m.",
                    spreadDelta: -5.5f,
                    overrideBulletsPerShot: 1,
                    overrideDamageBody: 82.0f,
                    overrideDamageHead: 128.0f,
                    signatureBehavior: SignatureBehavior.SlugConversion,
                    signatureParamA: 22.0f,
                    signatureParamB: 0.0f),

                new WeaponAttachmentMod(
                    id: "sig_breacher_dragons_breath",
                    weaponId: "wpn_breacher12_shotgun",
                    slot: ModSlotType.Signature,
                    displayName: "Dragon's Breath Shells",
                    scrapCost: 210,
                    description: "Ignites targets for 18 burn damage over 2s and illuminates them through smoke/cover.",
                    signatureBehavior: SignatureBehavior.BurnIncendiary,
                    signatureParamA: 18.0f,
                    signatureParamB: 2.0f),

                new WeaponAttachmentMod(
                    id: "sig_longbow_chain_arc",
                    weaponId: "wpn_longbow_rail",
                    slot: ModSlotType.Signature,
                    displayName: "Chain-Arc Capacitor",
                    scrapCost: 240,
                    description: "Fully charged hits arc lightning to 1 enemy within 4.5m for 40 damage.",
                    signatureBehavior: SignatureBehavior.ChainArcLightning,
                    signatureParamA: 40.0f,
                    signatureParamB: 4.5f),

                new WeaponAttachmentMod(
                    id: "sig_longbow_emp_piercer",
                    weaponId: "wpn_longbow_rail",
                    slot: ModSlotType.Signature,
                    displayName: "EMP Shield-Piercer",
                    scrapCost: 240,
                    description: "Fully charged shots pierce Aegis Barricades and drain 100% of active Armor/Shield.",
                    signatureBehavior: SignatureBehavior.ShieldPiercerEmp,
                    signatureParamA: 1.0f,
                    signatureParamB: 1.0f),

                new WeaponAttachmentMod(
                    id: "sig_magnum_quick_draw",
                    weaponId: "wpn_magnum_sidearm",
                    slot: ModSlotType.Signature,
                    displayName: "Quick-Draw Fan",
                    scrapCost: 160,
                    description: "Firing within 1.2s of swapping from an empty primary fires a 2-round burst with zero recoil.",
                    signatureBehavior: SignatureBehavior.QuickDrawBurst,
                    signatureParamA: 1.2f,
                    signatureParamB: 2.0f),

                new WeaponAttachmentMod(
                    id: "sig_magnum_tracker_dart",
                    weaponId: "wpn_magnum_sidearm",
                    slot: ModSlotType.Signature,
                    displayName: "Tracker Dart Cylinder",
                    scrapCost: 160,
                    description: "Hits tag the target on team compass & mini-radar for 4.0s.",
                    signatureBehavior: SignatureBehavior.TrackerPing,
                    signatureParamA: 4.0f,
                    signatureParamB: 0.0f),

                new WeaponAttachmentMod(
                    id: "sig_thumper_proximity_mine",
                    weaponId: "wpn_thumper_plasma",
                    slot: ModSlotType.Signature,
                    displayName: "Sticky Proximity Mine",
                    scrapCost: 220,
                    description: "Grenades stick to walls/floors and detonate when an enemy enters 2.8m (max 3 active).",
                    signatureBehavior: SignatureBehavior.StickyProximityMine,
                    signatureParamA: 2.8f,
                    signatureParamB: 3.0f),

                new WeaponAttachmentMod(
                    id: "sig_thumper_vortex_pull",
                    weaponId: "wpn_thumper_plasma",
                    slot: ModSlotType.Signature,
                    displayName: "Vortex Implosion Cell",
                    scrapCost: 220,
                    description: "Detonation pulls enemies within 4.5m toward the center before dealing splash damage.",
                    signatureBehavior: SignatureBehavior.VortexPull,
                    signatureParamA: 4.5f,
                    signatureParamB: 0.0f),

                // P1 Round 3 — 25 new Gunsmith Attachments (matching Assets/Resources/Attachments/*.prefab)
                new WeaponAttachmentMod("att_opt_reflex_dot", string.Empty, ModSlotType.Optic, "Reflex Dot", 70, "Open-window red-dot sight.", spreadDelta: -0.08f, aimZoomDelta: -0.04f),
                new WeaponAttachmentMod("att_opt_lpvo_6x", string.Empty, ModSlotType.Optic, "LPVO 6x", 150, "Slim variable scope with throw lever.", spreadDelta: -0.45f, aimZoomDelta: -0.35f),
                new WeaponAttachmentMod("att_opt_sniper_10x", string.Empty, ModSlotType.Optic, "Sniper 10x", 200, "Long-range scope with turrets and sunshade.", spreadDelta: -0.60f, aimZoomDelta: -0.48f),
                new WeaponAttachmentMod("att_opt_canted_iron", string.Empty, ModSlotType.Optic, "Canted Irons", 60, "Offset folding iron sights for quick CQB transitions.", spreadDelta: -0.05f, aimZoomDelta: 0.02f),

                new WeaponAttachmentMod("att_brl_suppressor_hex", string.Empty, ModSlotType.Barrel, "Hex Suppressor", 125, "Hexagonal low-profile suppressor.", spreadDelta: -0.20f, projectileSpeedMultiplier: 0.94f, suppressRadarBlip: true),
                new WeaponAttachmentMod("att_brl_compensator", string.Empty, ModSlotType.Barrel, "Compensator", 95, "Top-ported muzzle reducing vertical climb.", spreadDelta: -0.25f),
                new WeaponAttachmentMod("att_brl_muzzle_brake", string.Empty, ModSlotType.Barrel, "Muzzle Brake", 105, "Three-chamber brake taming heavy recoil.", spreadDelta: -0.30f),
                new WeaponAttachmentMod("att_brl_flash_hider", string.Empty, ModSlotType.Barrel, "Flash Hider", 80, "Three-prong flash suppressor.", spreadDelta: -0.10f),
                new WeaponAttachmentMod("att_brl_short_cqb", string.Empty, ModSlotType.Barrel, "Short CQB Barrel", 90, "Fluted short barrel boosting mobility.", projectileSpeedMultiplier: 0.90f, moveSpeedMultiplier: 1.05f),

                new WeaponAttachmentMod("att_grp_vertical_foregrip", string.Empty, ModSlotType.Underbarrel, "Vertical Foregrip", 85, "Straight ribbed grip improving sustained control.", spreadDelta: -0.22f),
                new WeaponAttachmentMod("att_grp_angled_foregrip", string.Empty, ModSlotType.Underbarrel, "Angled Foregrip", 85, "Wedge grip speeding ADS snapping.", spreadDelta: -0.14f, aimZoomDelta: -0.03f),
                new WeaponAttachmentMod("att_grp_stubby_grip", string.Empty, ModSlotType.Underbarrel, "Stubby Grip", 75, "Compact grip keeping sprint speed high.", spreadDelta: -0.12f, moveSpeedMultiplier: 1.02f),
                new WeaponAttachmentMod("att_grp_bipod_folded", string.Empty, ModSlotType.Underbarrel, "Folded Bipod", 110, "Stabilizes long-range fire.", spreadDelta: -0.38f, moveSpeedMultiplier: 0.96f),
                new WeaponAttachmentMod("att_grp_laser_peq", string.Empty, ModSlotType.Underbarrel, "PEQ Laser", 95, "Tightens hipfire dispersion.", spreadDelta: -0.28f),
                new WeaponAttachmentMod("att_grp_tac_flashlight", string.Empty, ModSlotType.Underbarrel, "Tac Flashlight", 65, "Rail-mounted high-output torch."),
                new WeaponAttachmentMod("att_grp_underbarrel_gl", string.Empty, ModSlotType.Underbarrel, "Underbarrel GL", 185, "Compact single-tube grenade launcher.", moveSpeedMultiplier: 0.94f),

                new WeaponAttachmentMod("att_mag_extended_45", string.Empty, ModSlotType.Magazine, "Extended 45 Mag", 100, "Long curved magazine (+12 rounds).", clipSizeDelta: 12, reloadSpeedMultiplier: 0.90f),
                new WeaponAttachmentMod("att_mag_coupled", string.Empty, ModSlotType.Magazine, "Coupled Mags", 115, "Twin clamped mags (+35% reload speed).", reloadSpeedMultiplier: 1.35f),
                new WeaponAttachmentMod("att_mag_battery_cell", string.Empty, ModSlotType.Magazine, "Battery Cell", 145, "High-density power cell for energy/heat weapons.", useHeatVentOverload: true, reloadSpeedMultiplier: 1.10f),

                new WeaponAttachmentMod("att_stk_skeleton", string.Empty, ModSlotType.Stock, "Skeleton Stock", 90, "Open frame stock increasing move speed.", moveSpeedMultiplier: 1.04f, spreadDelta: -0.08f),
                new WeaponAttachmentMod("att_stk_heavy_cheek", string.Empty, ModSlotType.Stock, "Heavy Cheek Stock", 115, "Solid stock with raised cheek rest.", spreadDelta: -0.32f, moveSpeedMultiplier: 0.95f),
                new WeaponAttachmentMod("att_stk_collapsed_wire", string.Empty, ModSlotType.Stock, "Wire Stock", 80, "Two-rod compact stock for agile pushes.", moveSpeedMultiplier: 1.06f),

                new WeaponAttachmentMod("att_sig_cryo_coil", string.Empty, ModSlotType.Signature, "Cryo Coil Sleeve", 190, "Frosted sleeve chilling targets on stack.", signatureBehavior: SignatureBehavior.CryoSlowOnStack, signatureParamA: 4.0f, signatureParamB: 1.5f),
                new WeaponAttachmentMod("att_sig_arc_capacitor", string.Empty, ModSlotType.Signature, "Arc Capacitor", 210, "Pronged capacitor chaining arc lightning.", signatureBehavior: SignatureBehavior.ChainArcLightning, signatureParamA: 35.0f, signatureParamB: 4.0f),
                new WeaponAttachmentMod("att_sig_emp_core", string.Empty, ModSlotType.Signature, "EMP Core Module", 220, "Caged core piercing enemy shields.", signatureBehavior: SignatureBehavior.ShieldPiercerEmp, signatureParamA: 1.0f, signatureParamB: 1.0f)
            };
        }
    }
}
