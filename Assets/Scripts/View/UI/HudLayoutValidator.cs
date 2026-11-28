using System;
using System.Collections.Generic;
using Studio.Core.Foundation;
using UnityEngine;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// Validates, clamps, snaps, presets, and serializes <see cref="HudLayoutProfile"/>
    /// to JSON via <see cref="ISaveService"/>.
    /// </summary>
    public static class HudLayoutValidator
    {
        public const float MinNormalizedX = 0.06f;
        public const float MaxNormalizedX = 0.94f;
        public const float MinNormalizedY = 0.08f;
        public const float MaxNormalizedY = 0.92f;

        public const float MinScale = 0.60f;
        public const float MaxScale = 1.60f;

        public const float MinOpacity = 0.20f;
        public const float MaxOpacity = 1.00f;

        public const float GridStepPx = 16.0f;
        public const float ReferenceWidthPx = 1920.0f;
        public const float ReferenceHeightPx = 1080.0f;

        public const string ActiveProfileSaveKey = "fps.hud.active_profile";
        public const string Preset1SaveKey = "fps.hud.preset_1";
        public const string Preset2SaveKey = "fps.hud.preset_2";

        public static readonly HudControlId[] AllControlIds =
        {
            HudControlId.MoveStick,
            HudControlId.AimPad,
            HudControlId.FireButton,
            HudControlId.AdsButton,
            HudControlId.ReloadButton,
            HudControlId.AbilityButton,
            HudControlId.JumpButton,
            HudControlId.CrouchButton,
            HudControlId.WeaponSwapButton
        };

        public static Vector2 ClampNormalizedPosition(
            float normalizedX,
            float normalizedY,
            Vector2? safeAreaMinNormalized = null,
            Vector2? safeAreaMaxNormalized = null)
        {
            float minX = safeAreaMinNormalized.HasValue
                ? Mathf.Max(MinNormalizedX, safeAreaMinNormalized.Value.x)
                : MinNormalizedX;
            float maxX = safeAreaMaxNormalized.HasValue
                ? Mathf.Min(MaxNormalizedX, safeAreaMaxNormalized.Value.x)
                : MaxNormalizedX;

            float minY = safeAreaMinNormalized.HasValue
                ? Mathf.Max(MinNormalizedY, safeAreaMinNormalized.Value.y)
                : MinNormalizedY;
            float maxY = safeAreaMaxNormalized.HasValue
                ? Mathf.Min(MaxNormalizedY, safeAreaMaxNormalized.Value.y)
                : MaxNormalizedY;

            if (minX > maxX) minX = maxX = 0.5f;
            if (minY > maxY) minY = maxY = 0.5f;

            return new Vector2(
                Mathf.Clamp(normalizedX, minX, maxX),
                Mathf.Clamp(normalizedY, minY, maxY));
        }

        public static float ClampScale(float scale)
        {
            return Mathf.Clamp(scale, MinScale, MaxScale);
        }

        public static float ClampOpacity(float opacity)
        {
            return Mathf.Clamp(opacity, MinOpacity, MaxOpacity);
        }

        public static Vector2 SnapToGridNormalized(
            float normalizedX,
            float normalizedY,
            float referenceWidthPx = ReferenceWidthPx,
            float referenceHeightPx = ReferenceHeightPx,
            float gridStepPx = GridStepPx,
            Vector2? safeAreaMinNormalized = null,
            Vector2? safeAreaMaxNormalized = null)
        {
            float safeW = Mathf.Max(1f, referenceWidthPx);
            float safeH = Mathf.Max(1f, referenceHeightPx);
            float step = Mathf.Max(1f, gridStepPx);

            float snappedPxX = Mathf.Round((normalizedX * safeW) / step) * step;
            float snappedPxY = Mathf.Round((normalizedY * safeH) / step) * step;

            return ClampNormalizedPosition(
                snappedPxX / safeW,
                snappedPxY / safeH,
                safeAreaMinNormalized,
                safeAreaMaxNormalized);
        }

        public static HudLayoutProfile ValidateAndNormalize(
            HudLayoutProfile profile,
            Vector2? safeAreaMinNormalized = null,
            Vector2? safeAreaMaxNormalized = null)
        {
            HudLayoutProfile defaults = CreateDefaultPreset1();
            if (profile == null)
            {
                return defaults;
            }

            if (string.IsNullOrEmpty(profile.profileId))
            {
                profile.profileId = defaults.profileId;
            }

            if (string.IsNullOrEmpty(profile.profileName))
            {
                profile.profileName = defaults.profileName;
            }

            if (profile.fireMode != "AutoFire" && profile.fireMode != "ManualFire")
            {
                profile.fireMode = "AutoFire";
            }

            if (profile.adsInputMode != "Toggle" && profile.adsInputMode != "Hold")
            {
                profile.adsInputMode = "Toggle";
            }

            profile.lookSensitivity = Mathf.Clamp(profile.lookSensitivity, 0.1f, 5.0f);
            profile.aimAssistStrength = Mathf.Clamp01(profile.aimAssistStrength);
            profile.autoFireAcquireDelaySec = Mathf.Max(0f, profile.autoFireAcquireDelaySec);

            var existingById = new Dictionary<string, HudControlLayout>(StringComparer.Ordinal);
            if (profile.controls != null)
            {
                for (int i = 0; i < profile.controls.Count; i++)
                {
                    HudControlLayout item = profile.controls[i];
                    if (item == null || string.IsNullOrEmpty(item.controlId))
                    {
                        continue;
                    }

                    if (!existingById.ContainsKey(item.controlId))
                    {
                        existingById[item.controlId] = item;
                    }
                }
            }

            var normalizedList = new List<HudControlLayout>(AllControlIds.Length);
            for (int i = 0; i < AllControlIds.Length; i++)
            {
                HudControlId controlId = AllControlIds[i];
                string idStr = controlId.ToString();

                HudControlLayout layout = existingById.TryGetValue(idStr, out var found)
                    ? found
                    : defaults.FindControl(controlId).Clone();

                layout.controlId = idStr;
                Vector2 pos = profile.snapToGrid
                    ? SnapToGridNormalized(
                        layout.normalizedX,
                        layout.normalizedY,
                        ReferenceWidthPx,
                        ReferenceHeightPx,
                        GridStepPx,
                        safeAreaMinNormalized,
                        safeAreaMaxNormalized)
                    : ClampNormalizedPosition(
                        layout.normalizedX,
                        layout.normalizedY,
                        safeAreaMinNormalized,
                        safeAreaMaxNormalized);

                layout.normalizedX = pos.x;
                layout.normalizedY = pos.y;
                layout.scale = ClampScale(layout.scale);
                layout.opacity = ClampOpacity(layout.opacity);

                normalizedList.Add(layout);
            }

            profile.controls = normalizedList;
            return profile;
        }

        public static HudLayoutProfile CreateDefaultPreset1()
        {
            return new HudLayoutProfile
            {
                profileId = "preset_1",
                profileName = "Default Claw-Free",
                fireMode = "AutoFire",
                adsInputMode = "Toggle",
                lookSensitivity = 1.15f,
                aimAssistStrength = 0.65f,
                autoFireAcquireDelaySec = 0.10f,
                snapToGrid = true,
                controls = new List<HudControlLayout>
                {
                    new HudControlLayout(HudControlId.MoveStick, 0.14f, 0.28f, 1.00f, 0.75f, true),
                    new HudControlLayout(HudControlId.AimPad, 0.72f, 0.48f, 1.00f, 0.35f, true),
                    new HudControlLayout(HudControlId.FireButton, 0.86f, 0.30f, 1.15f, 0.85f, true),
                    new HudControlLayout(HudControlId.AdsButton, 0.88f, 0.56f, 0.95f, 0.80f, true),
                    new HudControlLayout(HudControlId.ReloadButton, 0.76f, 0.22f, 0.90f, 0.80f, true),
                    new HudControlLayout(HudControlId.AbilityButton, 0.76f, 0.44f, 1.00f, 0.90f, true),
                    new HudControlLayout(HudControlId.JumpButton, 0.90f, 0.74f, 0.95f, 0.75f, true),
                    new HudControlLayout(HudControlId.CrouchButton, 0.78f, 0.66f, 0.90f, 0.75f, true),
                    new HudControlLayout(HudControlId.WeaponSwapButton, 0.50f, 0.12f, 1.00f, 0.85f, true)
                }
            };
        }

        public static HudLayoutProfile CreateDefaultPreset2()
        {
            return new HudLayoutProfile
            {
                profileId = "preset_2",
                profileName = "4-Finger Claw",
                fireMode = "ManualFire",
                adsInputMode = "Hold",
                lookSensitivity = 1.35f,
                aimAssistStrength = 0.55f,
                autoFireAcquireDelaySec = 0.10f,
                snapToGrid = true,
                controls = new List<HudControlLayout>
                {
                    new HudControlLayout(HudControlId.MoveStick, 0.14f, 0.26f, 1.00f, 0.70f, true),
                    new HudControlLayout(HudControlId.AimPad, 0.74f, 0.44f, 1.00f, 0.30f, true),
                    new HudControlLayout(HudControlId.FireButton, 0.16f, 0.76f, 1.20f, 0.90f, true),
                    new HudControlLayout(HudControlId.AdsButton, 0.84f, 0.78f, 1.05f, 0.85f, true),
                    new HudControlLayout(HudControlId.ReloadButton, 0.74f, 0.22f, 0.90f, 0.80f, true),
                    new HudControlLayout(HudControlId.AbilityButton, 0.86f, 0.24f, 1.00f, 0.90f, true),
                    new HudControlLayout(HudControlId.JumpButton, 0.88f, 0.56f, 1.00f, 0.80f, true),
                    new HudControlLayout(HudControlId.CrouchButton, 0.76f, 0.54f, 0.95f, 0.80f, true),
                    new HudControlLayout(HudControlId.WeaponSwapButton, 0.50f, 0.12f, 1.00f, 0.85f, true)
                }
            };
        }

        public static HudLayoutProfile ResetToDefault(int presetIndex = 1)
        {
            HudLayoutProfile profile = presetIndex == 2 ? CreateDefaultPreset2() : CreateDefaultPreset1();
            return ValidateAndNormalize(profile);
        }

        public static string ToJson(HudLayoutProfile profile)
        {
            HudLayoutProfile validated = ValidateAndNormalize(profile?.Clone());
            return JsonUtility.ToJson(validated, true);
        }

        public static HudLayoutProfile FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return ValidateAndNormalize(CreateDefaultPreset1());
            }

            try
            {
                HudLayoutProfile parsed = JsonUtility.FromJson<HudLayoutProfile>(json);
                return ValidateAndNormalize(parsed);
            }
            catch (Exception)
            {
                return ValidateAndNormalize(CreateDefaultPreset1());
            }
        }

        public static void SaveProfile(
            ISaveService saveService,
            HudLayoutProfile profile,
            string saveKey = ActiveProfileSaveKey)
        {
            if (saveService == null)
            {
                throw new ArgumentNullException(nameof(saveService));
            }

            string key = string.IsNullOrEmpty(saveKey) ? ActiveProfileSaveKey : saveKey;
            string json = ToJson(profile);
            saveService.SetString(key, json);
            saveService.Save();
        }

        public static HudLayoutProfile LoadProfile(
            ISaveService saveService,
            string saveKey = ActiveProfileSaveKey,
            int fallbackPreset = 1)
        {
            if (saveService == null)
            {
                return ResetToDefault(fallbackPreset);
            }

            string key = string.IsNullOrEmpty(saveKey) ? ActiveProfileSaveKey : saveKey;
            if (!saveService.HasKey(key))
            {
                return ResetToDefault(fallbackPreset);
            }

            string json = saveService.GetString(key, string.Empty);
            return string.IsNullOrWhiteSpace(json)
                ? ResetToDefault(fallbackPreset)
                : FromJson(json);
        }

        public static void SavePreset(ISaveService saveService, int presetIndex, HudLayoutProfile profile)
        {
            string key = presetIndex == 2 ? Preset2SaveKey : Preset1SaveKey;
            HudLayoutProfile clone = profile != null ? profile.Clone() : ResetToDefault(presetIndex);
            clone.profileId = presetIndex == 2 ? "preset_2" : "preset_1";
            SaveProfile(saveService, clone, key);
        }

        public static HudLayoutProfile LoadPreset(ISaveService saveService, int presetIndex)
        {
            string key = presetIndex == 2 ? Preset2SaveKey : Preset1SaveKey;
            return LoadProfile(saveService, key, presetIndex);
        }
    }
}
