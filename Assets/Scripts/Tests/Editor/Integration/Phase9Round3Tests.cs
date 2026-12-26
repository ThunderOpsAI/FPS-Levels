using System.Linq;
using FPS.Core.Catalog;
using FPS.Core.Models;
using NUnit.Framework;
using UnityEngine;
using VanguardBreach.View.Integration;
using VanguardBreach.View.UI;

namespace FPS.Tests.Integration.Editor
{
    public sealed class Phase9Round3Tests
    {
        private static readonly string[] NewWeaponIds =
        {
            "wpn_valkyrie_lmg",
            "wpn_spectre_pdw",
            "wpn_anvil_battle_rifle",
            "wpn_viper_machine_pistol",
            "wpn_talon_tac_9mm",
            "wpn_helix_burst_ar",
            "wpn_vortex_auto_shotgun",
            "wpn_obsidian_amr"
        };

        private static readonly string[] All34AttachmentIds =
        {
            "att_opt_reflex_dot", "optic_holo_reflex", "optic_recon_25x", "att_opt_lpvo_6x",
            "att_opt_sniper_10x", "optic_thermal_threat", "att_opt_canted_iron",
            "barrel_suppressor", "att_brl_suppressor_hex", "att_brl_compensator",
            "att_brl_muzzle_brake", "att_brl_flash_hider", "barrel_rifled_choke",
            "barrel_accelerator", "att_brl_short_cqb",
            "att_grp_vertical_foregrip", "att_grp_angled_foregrip", "att_grp_stubby_grip",
            "att_grp_bipod_folded", "att_grp_laser_peq", "att_grp_tac_flashlight",
            "att_grp_underbarrel_gl",
            "att_mag_extended_45", "mag_extended_drum", "mag_speed_pull",
            "mag_heat_vent", "att_mag_coupled", "att_mag_battery_cell",
            "att_stk_skeleton", "att_stk_heavy_cheek", "att_stk_collapsed_wire",
            "att_sig_cryo_coil", "att_sig_arc_capacitor", "att_sig_emp_core"
        };

        private static readonly string[] BuildingIds =
        {
            "bld_guardhouse_checkpoint",
            "bld_maintenance_shed",
            "bld_comms_relay_shack",
            "bld_med_bay_bunker"
        };

        [Test]
        public void AllEightNewWeapons_RegisteredWithPrefabsAndDistinctFromKestrel()
        {
            var registry = new DefaultCatalogRegistry();
            foreach (string id in NewWeaponIds)
            {
                Assert.IsTrue(registry.TryGetWeapon(id, out WeaponDefinition def), $"Missing weapon in catalog: {id}");
                Assert.IsNotNull(def);
                Assert.IsNotNull(Resources.Load<GameObject>($"Weapons/{id}"), $"Missing weapon prefab: Weapons/{id}");
            }

            Assert.IsTrue(registry.TryGetWeapon("wpn_talon_tac_9mm", out WeaponDefinition talon));
            Assert.IsTrue(registry.TryGetWeapon("wpn_magnum_sidearm", out WeaponDefinition kestrel));
            Assert.AreNotEqual(talon.Id, kestrel.Id);
            Assert.AreNotEqual(talon.DisplayName, kestrel.DisplayName);
            Assert.AreNotEqual(talon.ClipSize, kestrel.ClipSize);
        }

        [Test]
        public void All34Attachments_RegisteredAndLoadableFromResources()
        {
            var registry = new DefaultCatalogRegistry();
            Assert.AreEqual(34, All34AttachmentIds.Length);
            foreach (string id in All34AttachmentIds)
            {
                Assert.IsTrue(registry.TryGetMod(id, out WeaponAttachmentMod mod), $"Missing attachment mod: {id}");
                Assert.IsNotNull(mod);
                Assert.IsNotNull(FirstPersonWeaponViewmodel.LoadAttachmentPrefab(id), $"Missing prefab: Attachments/{id}");
            }
        }

        [Test]
        public void FiveOperatorPickups_RegisteredWithExpectedParameters()
        {
            var registry = new DefaultCatalogRegistry();
            Assert.IsTrue(registry.TryGetEquipment("pickup_glide_wing", out EquipmentDefinition glide));
            Assert.AreEqual(6.0f, glide.FuseOrDurationSec, 0.01f);

            Assert.IsTrue(registry.TryGetEquipment("pickup_exo_legs", out EquipmentDefinition exo));
            Assert.AreEqual(3.0f, exo.RangeOrRadiusMeters, 0.01f);

            Assert.IsTrue(registry.TryGetEquipment("pickup_grip_boots", out EquipmentDefinition grip));
            Assert.AreEqual(3.0f, grip.FuseOrDurationSec, 0.01f);

            Assert.IsTrue(registry.TryGetEquipment("pickup_recon_uav", out EquipmentDefinition uav));
            Assert.AreEqual(12.0f, uav.RangeOrRadiusMeters, 0.01f);
            Assert.AreEqual(8.0f, uav.FuseOrDurationSec, 0.01f);

            Assert.IsTrue(registry.TryGetEquipment("pickup_overdrive_cell", out EquipmentDefinition cell));
            Assert.AreEqual(2, cell.MaxCharges);
        }

        [Test]
        public void FourBuildingsAndRound3Prefabs_LoadAndPlacedInLevel1()
        {
            Assert.IsNotNull(Resources.Load<GameObject>("Characters/fp_arms"), "Missing Characters/fp_arms");
            Assert.IsNotNull(Resources.Load<GameObject>("Environment/trv_zipline_kit"), "Missing Environment/trv_zipline_kit");

            Level1ContentTable table = Level1ContentTable.CreateDefault();
            var allPaths = table.Sectors.SelectMany(s => s.Props).Select(p => p.PrefabResourcePath).ToList();
            foreach (string bld in BuildingIds)
            {
                string path = $"Environment/{bld}";
                GameObject prefab = Resources.Load<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing building prefab: {path}");
                Assert.IsTrue(prefab.GetComponentsInChildren<Collider>(true).Length > 0, $"Building missing colliders: {bld}");
                Assert.Contains(path, allPaths, $"Building not placed in Level1ContentTable: {path}");
            }
        }
    }
}
