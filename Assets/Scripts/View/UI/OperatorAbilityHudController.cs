using FPS.Core.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VanguardBreach.View.UI
{
    public enum AbilitySlotVisualState
    {
        Ready = 0,
        Active = 1,
        CooldownOrCharging = 2
    }

    /// <summary>
    /// Updates the Tactical Ability (Q) and Ultimate (E) HUD slots by reading
    /// <see cref="OperatorRuntimeState"/> read-only from FPS.Core.
    /// Zero GC churn during steady state; shares a single procedural radial ring sprite.
    /// </summary>
    public sealed class OperatorAbilityHudController : MonoBehaviour
    {
        private static readonly Color ReadyTacticalColor = new Color(0.20f, 0.88f, 1.00f, 1.00f);
        private static readonly Color ActiveTacticalColor = new Color(0.24f, 0.98f, 0.62f, 1.00f);
        private static readonly Color CooldownColor = new Color(0.42f, 0.50f, 0.60f, 0.85f);

        private static readonly Color ReadyUltimateColor = new Color(1.00f, 0.80f, 0.22f, 1.00f);
        private static readonly Color ActiveUltimateColor = new Color(0.32f, 0.98f, 1.00f, 1.00f);
        private static readonly Color ChargingUltimateColor = new Color(0.75f, 0.60f, 0.28f, 0.85f);

        private static readonly Color DimIconColor = new Color(0.65f, 0.72f, 0.80f, 0.65f);

        private const int MaxCachedSeconds = 120;
        private static readonly string[] s_secondStrings = BuildSecondStrings();
        private static readonly string[] s_percentStrings = BuildPercentStrings();

        private static Sprite s_radialRingSprite;

        private OperatorRuntimeState _runtimeState;

        private Image _tacticalRing;
        private Image _tacticalIcon;
        private TMP_Text _tacticalValueText;
        private Image _ultimateRing;
        private Image _ultimateIcon;
        private TMP_Text _ultimateValueText;

        private int _lastTacticalSeconds = -1;
        private int _lastUltimatePercent = -1;
        private bool _lastTacticalTextVisible;
        private bool _lastUltimateTextVisible;

        public AbilitySlotVisualState TacticalState { get; private set; } = AbilitySlotVisualState.Ready;
        public AbilitySlotVisualState UltimateState { get; private set; } = AbilitySlotVisualState.CooldownOrCharging;

        /// <summary>
        /// Safely clamps a HUD radial fill value into [0, 1], treating NaN/Infinity as 0.
        /// </summary>
        public static float ClampFillAmount(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return 0f;
            }

            return Mathf.Clamp01(value);
        }

        /// <summary>
        /// Converts a remaining cooldown duration into a stable whole-second integer countdown
        /// (rounds up via CeilToInt so timers never show 0 while still cooling down).
        /// </summary>
        public static int FormatCooldownSeconds(float remainingSeconds)
        {
            if (float.IsNaN(remainingSeconds) || float.IsInfinity(remainingSeconds) || remainingSeconds <= 0.05f)
            {
                return 0;
            }

            return Mathf.CeilToInt(remainingSeconds);
        }

        /// <summary>
        /// Returns a cached string for integer seconds in [0, 120] to avoid per-frame allocations.
        /// </summary>
        public static string GetCachedSecondsString(int seconds)
        {
            if (seconds < 0) seconds = 0;
            return seconds <= MaxCachedSeconds ? s_secondStrings[seconds] : seconds.ToString();
        }

        /// <summary>
        /// Returns a cached percentage string in ["0%", "100%"] to avoid per-frame allocations.
        /// </summary>
        public static string GetCachedPercentString(int percent)
        {
            int clamped = Mathf.Clamp(percent, 0, 100);
            return s_percentStrings[clamped];
        }

        private static string[] BuildSecondStrings()
        {
            var values = new string[MaxCachedSeconds + 1];
            for (int i = 0; i <= MaxCachedSeconds; i++)
            {
                values[i] = i.ToString();
            }
            return values;
        }

        private static string[] BuildPercentStrings()
        {
            var values = new string[101];
            for (int i = 0; i <= 100; i++)
            {
                values[i] = i.ToString() + "%";
            }
            return values;
        }

        public void ConfigureWidgets(
            Image tacticalRing,
            Image tacticalIcon,
            TMP_Text tacticalValueText,
            Image ultimateRing,
            Image ultimateIcon,
            TMP_Text ultimateValueText)
        {
            _tacticalRing = tacticalRing;
            _tacticalIcon = tacticalIcon;
            _tacticalValueText = tacticalValueText;
            _ultimateRing = ultimateRing;
            _ultimateIcon = ultimateIcon;
            _ultimateValueText = ultimateValueText;
            _lastTacticalSeconds = -1;
            _lastUltimatePercent = -1;
            RefreshNow();
        }

        public void BindState(OperatorRuntimeState state)
        {
            _runtimeState = state;
            _lastTacticalSeconds = -1;
            _lastUltimatePercent = -1;
            RefreshNow();
        }

        private void Update()
        {
            if (_runtimeState != null)
            {
                RefreshNow();
            }
        }

        public void RefreshNow()
        {
            if (_runtimeState == null)
            {
                ApplyTacticalVisual(AbilitySlotVisualState.Ready, 1f, 0f);
                ApplyUltimateVisual(AbilitySlotVisualState.CooldownOrCharging, 0f, 0f);
                return;
            }

            // Tactical ability (read-only from FPS.Core)
            float maxCooldown = _runtimeState.Definition != null && _runtimeState.Definition.TacticalAbility != null
                ? Mathf.Max(0.01f, _runtimeState.Definition.TacticalAbility.CooldownSeconds)
                : 10f;

            if (_runtimeState.AbilityActiveRemaining > 0f)
            {
                ApplyTacticalVisual(AbilitySlotVisualState.Active, 1f, 0f);
            }
            else if (_runtimeState.IsAbilityReady)
            {
                ApplyTacticalVisual(AbilitySlotVisualState.Ready, 1f, 0f);
            }
            else
            {
                float fill = Mathf.Clamp01(1f - (_runtimeState.AbilityCooldownRemaining / maxCooldown));
                ApplyTacticalVisual(AbilitySlotVisualState.CooldownOrCharging, fill, _runtimeState.AbilityCooldownRemaining);
            }

            // Ultimate (read-only from FPS.Core)
            float chargeRatio = Mathf.Clamp01(_runtimeState.UltimateCharge / OperatorRuntimeState.MaxUltimateCharge);
            if (_runtimeState.UltimateActiveRemaining > 0f)
            {
                ApplyUltimateVisual(AbilitySlotVisualState.Active, 1f, 100f);
            }
            else if (_runtimeState.IsUltimateReady)
            {
                ApplyUltimateVisual(AbilitySlotVisualState.Ready, 1f, 100f);
            }
            else
            {
                ApplyUltimateVisual(AbilitySlotVisualState.CooldownOrCharging, chargeRatio, chargeRatio * 100f);
            }
        }

        private void ApplyTacticalVisual(AbilitySlotVisualState state, float fillAmount, float cooldownRemaining)
        {
            TacticalState = state;
            float pulse = state == AbilitySlotVisualState.Active
                ? 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 8f)
                : 1f;

            if (_tacticalRing != null)
            {
                _tacticalRing.fillAmount = ClampFillAmount(fillAmount);
                Color ringColor = state == AbilitySlotVisualState.Active
                    ? ActiveTacticalColor
                    : (state == AbilitySlotVisualState.Ready ? ReadyTacticalColor : CooldownColor);
                ringColor.a *= pulse;
                _tacticalRing.color = ringColor;
            }

            if (_tacticalIcon != null)
            {
                _tacticalIcon.color = state == AbilitySlotVisualState.CooldownOrCharging
                    ? DimIconColor
                    : (state == AbilitySlotVisualState.Active ? ActiveTacticalColor : Color.white);
            }

            if (_tacticalValueText != null)
            {
                int secs = state == AbilitySlotVisualState.CooldownOrCharging
                    ? FormatCooldownSeconds(cooldownRemaining)
                    : 0;
                bool showText = secs > 0;
                if (showText)
                {
                    if (secs != _lastTacticalSeconds)
                    {
                        _lastTacticalSeconds = secs;
                        _tacticalValueText.text = GetCachedSecondsString(secs);
                    }
                }
                else
                {
                    _lastTacticalSeconds = 0;
                }

                if (_lastTacticalTextVisible != showText || _tacticalValueText.enabled != showText)
                {
                    _lastTacticalTextVisible = showText;
                    _tacticalValueText.enabled = showText;
                }
            }
        }

        private void ApplyUltimateVisual(AbilitySlotVisualState state, float fillAmount, float chargePercent)
        {
            UltimateState = state;
            float pulse = state == AbilitySlotVisualState.Active
                ? 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 8f)
                : 1f;

            if (_ultimateRing != null)
            {
                _ultimateRing.fillAmount = ClampFillAmount(fillAmount);
                Color ringColor = state == AbilitySlotVisualState.Active
                    ? ActiveUltimateColor
                    : (state == AbilitySlotVisualState.Ready ? ReadyUltimateColor : ChargingUltimateColor);
                ringColor.a *= pulse;
                _ultimateRing.color = ringColor;
            }

            if (_ultimateIcon != null)
            {
                _ultimateIcon.color = state == AbilitySlotVisualState.CooldownOrCharging
                    ? DimIconColor
                    : (state == AbilitySlotVisualState.Active ? ActiveUltimateColor : ReadyUltimateColor);
            }

            if (_ultimateValueText != null)
            {
                bool showText = state == AbilitySlotVisualState.CooldownOrCharging;
                if (showText)
                {
                    int pct = float.IsNaN(chargePercent) || float.IsInfinity(chargePercent)
                        ? 0
                        : Mathf.Clamp(Mathf.FloorToInt(chargePercent), 0, 99);
                    if (pct != _lastUltimatePercent)
                    {
                        _lastUltimatePercent = pct;
                        _ultimateValueText.text = GetCachedPercentString(pct);
                    }
                }
                else
                {
                    _lastUltimatePercent = 100;
                }

                if (_lastUltimateTextVisible != showText || _ultimateValueText.enabled != showText)
                {
                    _lastUltimateTextVisible = showText;
                    _ultimateValueText.enabled = showText;
                }
            }
        }

        public static Sprite GetOrCreateRadialRingSprite()
        {
            if (s_radialRingSprite != null)
            {
                return s_radialRingSprite;
            }

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = "HudRadialRingProcedural",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            const float outerRadius = 0.94f;
            const float innerRadius = 0.74f;
            const float feather = 0.04f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float outerAlpha = 1f - Mathf.Clamp01((dist - (outerRadius - feather)) / feather);
                    float innerAlpha = Mathf.Clamp01((dist - innerRadius) / feather);
                    float a = outerAlpha * innerAlpha;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            s_radialRingSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f));
            return s_radialRingSprite;
        }
    }
}
