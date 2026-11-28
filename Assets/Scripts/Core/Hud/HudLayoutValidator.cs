using System;
using System.Collections.Generic;

namespace FPS.Core.Hud
{
    /// <summary>
    /// Pure C# representation of normalized or pixel safe-area bounds.
    /// </summary>
    public readonly struct SafeAreaBounds
    {
        public float MinX { get; }
        public float MinY { get; }
        public float MaxX { get; }
        public float MaxY { get; }

        public SafeAreaBounds(float minX, float minY, float maxX, float maxY)
        {
            if (maxX < minX)
            {
                throw new ArgumentException("MaxX must be >= MinX.", nameof(maxX));
            }

            if (maxY < minY)
            {
                throw new ArgumentException("MaxY must be >= MinY.", nameof(maxY));
            }

            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
        }

        public static SafeAreaBounds NormalizedFull => new SafeAreaBounds(0f, 0f, 1f, 1f);
    }

    /// <summary>
    /// Pure C# HUD element layout state for the Hold-and-Drag HUD Layout Customizer.
    /// </summary>
    public readonly struct HudElementLayout
    {
        public string ElementId { get; }
        public float PosX { get; }
        public float PosY { get; }
        public float Scale { get; }
        public float Opacity { get; }
        public float HalfWidth { get; }
        public float HalfHeight { get; }

        public HudElementLayout(
            string elementId,
            float posX,
            float posY,
            float scale,
            float opacity,
            float halfWidth = 0f,
            float halfHeight = 0f)
        {
            ElementId = elementId ?? string.Empty;
            PosX = posX;
            PosY = posY;
            Scale = scale;
            Opacity = opacity;
            HalfWidth = Math.Max(0f, halfWidth);
            HalfHeight = Math.Max(0f, halfHeight);
        }
    }

    /// <summary>
    /// Pure C# deterministic validator for the Hold-and-Drag HUD Layout Customizer:
    /// clamps scale (0.6x-1.6x), opacity (20%-100%), and safe-area bounds.
    /// </summary>
    public static class HudLayoutValidator
    {
        public const float MinScale = 0.6f;
        public const float MaxScale = 1.6f;
        public const float MinOpacity = 0.2f;
        public const float MaxOpacity = 1.0f;
        public const float LongPressDurationSec = 0.5f;

        public static float ClampScale(float scale)
        {
            if (float.IsNaN(scale) || float.IsInfinity(scale))
            {
                return 1.0f;
            }

            return Math.Max(MinScale, Math.Min(MaxScale, scale));
        }

        public static float ClampOpacity(float opacity)
        {
            if (float.IsNaN(opacity) || float.IsInfinity(opacity))
            {
                return MaxOpacity;
            }

            return Math.Max(MinOpacity, Math.Min(MaxOpacity, opacity));
        }

        public static HudElementLayout ValidateAndClamp(in HudElementLayout layout, in SafeAreaBounds safeArea)
        {
            float clampedScale = ClampScale(layout.Scale);
            float clampedOpacity = ClampOpacity(layout.Opacity);

            float scaledHalfW = layout.HalfWidth * clampedScale;
            float scaledHalfH = layout.HalfHeight * clampedScale;

            float minX = safeArea.MinX + scaledHalfW;
            float maxX = safeArea.MaxX - scaledHalfW;
            float clampedX = minX > maxX
                ? (safeArea.MinX + safeArea.MaxX) * 0.5f
                : Math.Max(minX, Math.Min(maxX, float.IsNaN(layout.PosX) ? minX : layout.PosX));

            float minY = safeArea.MinY + scaledHalfH;
            float maxY = safeArea.MaxY - scaledHalfH;
            float clampedY = minY > maxY
                ? (safeArea.MinY + safeArea.MaxY) * 0.5f
                : Math.Max(minY, Math.Min(maxY, float.IsNaN(layout.PosY) ? minY : layout.PosY));

            return new HudElementLayout(
                layout.ElementId,
                clampedX,
                clampedY,
                clampedScale,
                clampedOpacity,
                layout.HalfWidth,
                layout.HalfHeight);
        }

        public static IReadOnlyList<HudElementLayout> ValidateAll(
            IReadOnlyList<HudElementLayout> layouts,
            in SafeAreaBounds safeArea)
        {
            if (layouts == null)
            {
                throw new ArgumentNullException(nameof(layouts));
            }

            var result = new HudElementLayout[layouts.Count];
            for (int i = 0; i < layouts.Count; i++)
            {
                result[i] = ValidateAndClamp(layouts[i], safeArea);
            }

            return result;
        }
    }
}
