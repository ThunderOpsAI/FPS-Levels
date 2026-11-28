using System;
using System.Collections.Generic;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// All 9 customizable HUD controls defined in SPEC.md Section 3.3.
    /// </summary>
    public enum HudControlId
    {
        MoveStick = 0,
        AimPad = 1,
        FireButton = 2,
        AdsButton = 3,
        ReloadButton = 4,
        AbilityButton = 5,
        JumpButton = 6,
        CrouchButton = 7,
        WeaponSwapButton = 8
    }

    [Serializable]
    public sealed class HudControlLayout
    {
        public string controlId;
        public float normalizedX;
        public float normalizedY;
        public float scale = 1.0f;
        public float opacity = 0.85f;
        public bool visible = true;

        public HudControlLayout()
        {
        }

        public HudControlLayout(
            HudControlId id,
            float normalizedX,
            float normalizedY,
            float scale = 1.0f,
            float opacity = 0.85f,
            bool visible = true)
        {
            controlId = id.ToString();
            this.normalizedX = normalizedX;
            this.normalizedY = normalizedY;
            this.scale = scale;
            this.opacity = opacity;
            this.visible = visible;
        }

        public HudControlLayout Clone()
        {
            return new HudControlLayout
            {
                controlId = controlId,
                normalizedX = normalizedX,
                normalizedY = normalizedY,
                scale = scale,
                opacity = opacity,
                visible = visible
            };
        }
    }

    [Serializable]
    public sealed class HudLayoutProfile
    {
        public string profileId = "preset_1";
        public string profileName = "Default Claw-Free";
        public string fireMode = "AutoFire";
        public string adsInputMode = "Toggle";
        public float lookSensitivity = 1.15f;
        public float aimAssistStrength = 0.65f;
        public float autoFireAcquireDelaySec = 0.10f;
        public bool snapToGrid = true;
        public List<HudControlLayout> controls = new List<HudControlLayout>();

        public HudControlLayout FindControl(HudControlId id)
        {
            string key = id.ToString();
            if (controls == null)
            {
                return null;
            }

            for (int i = 0; i < controls.Count; i++)
            {
                if (string.Equals(controls[i].controlId, key, StringComparison.Ordinal))
                {
                    return controls[i];
                }
            }

            return null;
        }

        public HudLayoutProfile Clone()
        {
            var copy = new HudLayoutProfile
            {
                profileId = profileId,
                profileName = profileName,
                fireMode = fireMode,
                adsInputMode = adsInputMode,
                lookSensitivity = lookSensitivity,
                aimAssistStrength = aimAssistStrength,
                autoFireAcquireDelaySec = autoFireAcquireDelaySec,
                snapToGrid = snapToGrid,
                controls = new List<HudControlLayout>(controls != null ? controls.Count : 0)
            };

            if (controls != null)
            {
                for (int i = 0; i < controls.Count; i++)
                {
                    if (controls[i] != null)
                    {
                        copy.controls.Add(controls[i].Clone());
                    }
                }
            }

            return copy;
        }
    }
}
