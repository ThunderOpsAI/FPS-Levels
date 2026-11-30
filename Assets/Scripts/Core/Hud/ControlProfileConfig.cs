using System;
using System.Collections.Generic;

namespace FPS.Core.Hud
{
    public enum AimResponseCurveType
    {
        Linear = 0,
        Exponential = 1,
        DualZoneSCurve = 2
    }

    public enum GyroAimMode
    {
        Off = 0,
        AdsOnly = 1,
        Always = 2
    }

    public enum ControlPresetKind
    {
        DefaultTwoThumb = 0,
        FourFingerClaw = 1,
        LeftHandedMirror = 2,
        OneHandedAssist = 3
    }

    /// <summary>
    /// Pure C# mobile control profile governing aim curves, gyro, sticky aim assist,
    /// fire hold drag radius, haptics, swipe crouch, and low-visual-hit accessibility.
    /// </summary>
    public sealed class ControlProfileConfig
    {
        public AimResponseCurveType AimCurve { get; set; } = AimResponseCurveType.DualZoneSCurve;
        public float AimSensitivity { get; set; } = 1.0f;
        public float AdsSensitivityMultiplier { get; set; } = 0.65f;
        public float AimCurveExponent { get; set; } = 1.6f;

        public GyroAimMode GyroMode { get; set; } = GyroAimMode.Off;
        public float GyroSensitivity { get; set; } = 1.0f;
        public bool InvertGyroY { get; set; }

        public float StickyAimAssistStrength { get; set; } = 0.55f;
        public float FireHoldDragRadiusPx { get; set; } = 28.0f;
        public bool HapticsEnabled { get; set; } = true;
        public bool LowVisualHitMode { get; set; }
        public bool SwipeCrouchEnabled { get; set; } = true;
        public ControlPresetKind ActivePreset { get; set; } = ControlPresetKind.DefaultTwoThumb;

        public void ClampToSafeRanges()
        {
            AimSensitivity = Clamp(AimSensitivity, 0.25f, 3.0f);
            AdsSensitivityMultiplier = Clamp(AdsSensitivityMultiplier, 0.25f, 1.5f);
            AimCurveExponent = Clamp(AimCurveExponent, 1.0f, 3.0f);
            GyroSensitivity = Clamp(GyroSensitivity, 0.2f, 3.0f);
            StickyAimAssistStrength = Clamp(StickyAimAssistStrength, 0f, 1.0f);
            FireHoldDragRadiusPx = Clamp(FireHoldDragRadiusPx, 8f, 120f);
        }

        private static float Clamp(float value, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return min;
            if (value < min) return min;
            return value > max ? max : value;
        }
    }

    /// <summary>
    /// Pure C# evaluator for touch aim sensitivity curves (Linear, Exponential, Dual-Zone S-Curve).
    /// </summary>
    public static class AimCurveEvaluator
    {
        public static float Evaluate(float normalizedInputMagnitude, AimResponseCurveType curveType, float exponent = 1.6f)
        {
            float sign = normalizedInputMagnitude < 0f ? -1f : 1f;
            float x = Math.Min(1f, Math.Max(0f, Math.Abs(normalizedInputMagnitude)));
            float exp = Math.Min(3f, Math.Max(1f, exponent));

            float shaped;
            switch (curveType)
            {
                case AimResponseCurveType.Exponential:
                    shaped = (float)Math.Pow(x, exp);
                    break;

                case AimResponseCurveType.DualZoneSCurve:
                    // Precise fine-aim zone for 0..0.70, rapid 180-turn acceleration above 0.70.
                    if (x <= 0.70f)
                    {
                        float t = x / 0.70f;
                        shaped = 0.42f * (t * t * (3f - (2f * t)));
                    }
                    else
                    {
                        float t = (x - 0.70f) / 0.30f;
                        shaped = 0.42f + (0.58f * (float)Math.Pow(t, 1.35f));
                    }
                    break;

                default:
                    shaped = x;
                    break;
            }

            return sign * shaped;
        }
    }

    /// <summary>
    /// Deterministic HUD preset transforms (Left-Handed Mirror & One-Handed Assist)
    /// guaranteed to stay clamped within <see cref="SafeAreaBounds"/> via <see cref="HudLayoutValidator"/>.
    /// </summary>
    public static class HudLayoutPresetFactory
    {
        public static IReadOnlyList<HudElementLayout> MirrorHorizontally(
            IReadOnlyList<HudElementLayout> sourceLayouts,
            in SafeAreaBounds safeArea)
        {
            if (sourceLayouts == null) throw new ArgumentNullException(nameof(sourceLayouts));

            float centerSum = safeArea.MinX + safeArea.MaxX;
            var mirrored = new HudElementLayout[sourceLayouts.Count];

            for (int i = 0; i < sourceLayouts.Count; i++)
            {
                HudElementLayout el = sourceLayouts[i];
                var flipped = new HudElementLayout(
                    el.ElementId,
                    centerSum - el.PosX,
                    el.PosY,
                    el.Scale,
                    el.Opacity,
                    el.HalfWidth,
                    el.HalfHeight);
                mirrored[i] = HudLayoutValidator.ValidateAndClamp(flipped, safeArea);
            }

            return mirrored;
        }

        public static IReadOnlyList<HudElementLayout> BuildOneHandedAssistLayout(
            IReadOnlyList<HudElementLayout> sourceLayouts,
            in SafeAreaBounds safeArea,
            bool rightHandPrimary = true)
        {
            if (sourceLayouts == null) throw new ArgumentNullException(nameof(sourceLayouts));

            float width = safeArea.MaxX - safeArea.MinX;
            float height = safeArea.MaxY - safeArea.MinY;
            float anchorX = rightHandPrimary
                ? safeArea.MinX + (width * 0.78f)
                : safeArea.MinX + (width * 0.22f);

            var result = new HudElementLayout[sourceLayouts.Count];
            for (int i = 0; i < sourceLayouts.Count; i++)
            {
                HudElementLayout el = sourceLayouts[i];
                float row = i % 3;
                float col = i / 3;
                float xOffset = (rightHandPrimary ? -1f : 1f) * (col * (width * 0.11f));
                float yPos = safeArea.MinY + (height * (0.20f + (row * 0.16f)));

                var compact = new HudElementLayout(
                    el.ElementId,
                    anchorX + xOffset,
                    yPos,
                    Math.Min(1.0f, Math.Max(HudLayoutValidator.MinScale, el.Scale * 0.9f)),
                    el.Opacity,
                    el.HalfWidth,
                    el.HalfHeight);

                result[i] = HudLayoutValidator.ValidateAndClamp(compact, safeArea);
            }

            return result;
        }
    }
}
