using System;
using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Models;

namespace FPS.Core.Meta
{
    /// <summary>
    /// Deterministic per-weapon XP, level curve (Levels 1-11), and Gunsmith attachment unlock schedule.
    /// Pure C# with zero UnityEngine dependencies.
    /// </summary>
    public static class WeaponProgressionTrack
    {
        public const int MinLevel = 1;
        public const int MaxLevel = 11;

        public const int XpPerKill = 50;
        public const int XpPerHeadshotKillBonus = 25;
        public const int XpPerMatchCompletion = 120;
        public const int XpPerMatchWinBonus = 60;

        // Index 0 -> Level 1 (0 XP), Index 10 -> Level 11 (3300 XP).
        private static readonly int[] LevelXpThresholds =
        {
            0, 100, 250, 450, 700, 1000, 1350, 1750, 2200, 2700, 3300
        };

        private static readonly Dictionary<string, int> RequiredLevelByModId =
            new Dictionary<string, int>(StringComparer.Ordinal)
            {
                // Shared Standard Mods (Levels 1-9)
                { "optic_holo_reflex", 1 },
                { "mag_speed_pull", 2 },
                { "barrel_suppressor", 3 },
                { "optic_recon_25x", 4 },
                { "barrel_rifled_choke", 5 },
                { "mag_extended_drum", 6 },
                { "optic_thermal_threat", 7 },
                { "barrel_accelerator", 8 },
                { "mag_heat_vent", 9 },

                // Weapon Signature Mods (Tier 1 at Level 10, Tier 2 at Level 11)
                { "sig_ar9_cryo_lock", 10 },
                { "sig_ar9_ricochet", 11 },

                { "sig_vectork_kinetic_ramp", 10 },
                { "sig_vectork_vampiric_siphon", 11 },

                { "sig_breacher_tungsten_slug", 10 },
                { "sig_breacher_dragons_breath", 11 },

                { "sig_longbow_chain_arc", 10 },
                { "sig_longbow_emp_piercer", 11 },

                { "sig_magnum_quick_draw", 10 },
                { "sig_magnum_tracker_dart", 11 },

                { "sig_thumper_proximity_mine", 10 },
                { "sig_thumper_vortex_pull", 11 }
            };

        public static int GetWeaponLevel(int weaponXp)
        {
            int xp = Math.Max(0, weaponXp);
            int level = MinLevel;
            for (int i = 1; i < LevelXpThresholds.Length; i++)
            {
                if (xp >= LevelXpThresholds[i])
                {
                    level = i + 1;
                }
            }

            return level;
        }

        public static int GetXpForLevel(int level)
        {
            int clamped = Math.Max(MinLevel, Math.Min(MaxLevel, level));
            return LevelXpThresholds[clamped - 1];
        }

        public static void GetLevelProgress(
            int weaponXp,
            out int level,
            out int currentLevelXp,
            out int nextLevelXp)
        {
            int xp = Math.Max(0, weaponXp);
            level = GetWeaponLevel(xp);
            currentLevelXp = LevelXpThresholds[level - 1];
            nextLevelXp = level >= MaxLevel
                ? LevelXpThresholds[MaxLevel - 1]
                : LevelXpThresholds[level];
        }

        public static int GetRequiredLevel(string modId)
        {
            if (string.IsNullOrEmpty(modId))
            {
                return MinLevel;
            }

            return RequiredLevelByModId.TryGetValue(modId, out int requiredLevel)
                ? requiredLevel
                : MaxLevel;
        }

        public static bool IsModUnlocked(string modId, int weaponXp)
        {
            if (string.IsNullOrEmpty(modId))
            {
                return false;
            }

            return GetWeaponLevel(weaponXp) >= GetRequiredLevel(modId);
        }

        public static List<WeaponAttachmentMod> GetUnlockedModsForWeapon(
            DefaultCatalogRegistry catalog,
            string weaponId,
            int weaponXp)
        {
            var unlocked = new List<WeaponAttachmentMod>();
            if (catalog == null || string.IsNullOrEmpty(weaponId))
            {
                return unlocked;
            }

            IReadOnlyList<WeaponAttachmentMod> mods = catalog.GetModsForWeapon(weaponId);
            for (int i = 0; i < mods.Count; i++)
            {
                if (IsModUnlocked(mods[i].Id, weaponXp))
                {
                    unlocked.Add(mods[i]);
                }
            }

            return unlocked;
        }

        public static List<WeaponAttachmentMod> GetNewlyUnlockedMods(
            DefaultCatalogRegistry catalog,
            string weaponId,
            int previousXp,
            int newXp)
        {
            var newlyUnlocked = new List<WeaponAttachmentMod>();
            if (catalog == null || string.IsNullOrEmpty(weaponId) || newXp <= previousXp)
            {
                return newlyUnlocked;
            }

            int prevLevel = GetWeaponLevel(previousXp);
            int nextLevel = GetWeaponLevel(newXp);
            if (nextLevel <= prevLevel)
            {
                return newlyUnlocked;
            }

            IReadOnlyList<WeaponAttachmentMod> mods = catalog.GetModsForWeapon(weaponId);
            for (int i = 0; i < mods.Count; i++)
            {
                int req = GetRequiredLevel(mods[i].Id);
                if (req > prevLevel && req <= nextLevel)
                {
                    newlyUnlocked.Add(mods[i]);
                }
            }

            return newlyUnlocked;
        }
    }
}
