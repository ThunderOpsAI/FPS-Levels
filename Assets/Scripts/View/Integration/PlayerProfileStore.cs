using System;
using FPS.Core.Meta;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// PlayerPrefs-backed persistence helper for <see cref="PlayerProfileRecord"/>.
    /// </summary>
    public static class PlayerProfileStore
    {
        public const string ProfileJsonPrefKey = "vanguard_player_profile_json";

        public static PlayerProfileRecord Load()
        {
            string json = PlayerPrefs.GetString(ProfileJsonPrefKey, string.Empty);
            PlayerProfileRecord profile = null;
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    profile = PlayerProfileSerializer.FromJson(json);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[PlayerProfileStore] Failed to parse profile JSON, using default: {ex.Message}");
                }
            }

            profile ??= new PlayerProfileRecord();

            if (PlayerPrefs.HasKey(StudioBootstrap.SelectedOperatorPrefKey))
            {
                string op = PlayerPrefs.GetString(StudioBootstrap.SelectedOperatorPrefKey, string.Empty);
                if (!string.IsNullOrEmpty(op))
                {
                    profile.EquippedOperatorId = op;
                }
            }

            if (PlayerPrefs.HasKey(StudioBootstrap.SelectedPrimaryWeaponPrefKey))
            {
                string primary = PlayerPrefs.GetString(StudioBootstrap.SelectedPrimaryWeaponPrefKey, string.Empty);
                if (!string.IsNullOrEmpty(primary))
                {
                    profile.EquippedPrimaryWeaponId = primary;
                }
            }

            if (PlayerPrefs.HasKey(StudioBootstrap.SelectedSidearmPrefKey))
            {
                string sidearm = PlayerPrefs.GetString(StudioBootstrap.SelectedSidearmPrefKey, string.Empty);
                if (!string.IsNullOrEmpty(sidearm))
                {
                    profile.EquippedSidearmWeaponId = sidearm;
                }
            }

            return profile;
        }

        public static void Save(PlayerProfileRecord profile)
        {
            if (profile == null)
            {
                return;
            }

            profile.LastUpdatedUtcTicks = DateTime.UtcNow.Ticks;
            PlayerPrefs.SetString(ProfileJsonPrefKey, PlayerProfileSerializer.ToJson(profile));
            PlayerPrefs.SetString(StudioBootstrap.SelectedOperatorPrefKey, profile.EquippedOperatorId ?? "op_vanguard");
            PlayerPrefs.SetString(StudioBootstrap.SelectedPrimaryWeaponPrefKey, profile.EquippedPrimaryWeaponId ?? "wpn_ar9_pulse");
            PlayerPrefs.SetString(StudioBootstrap.SelectedSidearmPrefKey, profile.EquippedSidearmWeaponId ?? "wpn_magnum_sidearm");
            PlayerPrefs.Save();
        }
    }
}
