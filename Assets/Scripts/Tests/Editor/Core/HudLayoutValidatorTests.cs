using System.Collections.Generic;
using FPS.Core.Hud;
using NUnit.Framework;

namespace FPS.Tests.Editor.Core
{
    public sealed class HudLayoutValidatorTests
    {
        [Test]
        public void ClampScale_EnforcesMinAndMax()
        {
            Assert.AreEqual(HudLayoutValidator.MinScale, HudLayoutValidator.ClampScale(0.1f), 0.0001f);
            Assert.AreEqual(HudLayoutValidator.MaxScale, HudLayoutValidator.ClampScale(2.5f), 0.0001f);
            Assert.AreEqual(1.1f, HudLayoutValidator.ClampScale(1.1f), 0.0001f);
            Assert.AreEqual(1.0f, HudLayoutValidator.ClampScale(float.NaN), 0.0001f);
        }

        [Test]
        public void ClampOpacity_EnforcesMinAndMax()
        {
            Assert.AreEqual(HudLayoutValidator.MinOpacity, HudLayoutValidator.ClampOpacity(0.0f), 0.0001f);
            Assert.AreEqual(HudLayoutValidator.MaxOpacity, HudLayoutValidator.ClampOpacity(1.5f), 0.0001f);
            Assert.AreEqual(0.75f, HudLayoutValidator.ClampOpacity(0.75f), 0.0001f);
        }

        [Test]
        public void ValidateAndClamp_ClampsPositionInsideSafeAreaWithScaledHalfSize()
        {
            var safeArea = new SafeAreaBounds(0.05f, 0.05f, 0.95f, 0.95f);
            var raw = new HudElementLayout("fire_btn", posX: 0.0f, posY: 1.0f, scale: 1.5f, opacity: 0.1f, halfWidth: 0.05f, halfHeight: 0.05f);

            HudElementLayout clamped = HudLayoutValidator.ValidateAndClamp(raw, safeArea);

            Assert.AreEqual(1.5f, clamped.Scale, 0.0001f);
            Assert.AreEqual(HudLayoutValidator.MinOpacity, clamped.Opacity, 0.0001f);
            // minX = 0.05 + 0.05 * 1.5 = 0.125; maxY = 0.95 - 0.075 = 0.875
            Assert.AreEqual(0.125f, clamped.PosX, 0.0001f);
            Assert.AreEqual(0.875f, clamped.PosY, 0.0001f);
        }

        [Test]
        public void ValidateAll_ReturnsClampedCollection()
        {
            var safeArea = SafeAreaBounds.NormalizedFull;
            var inputs = new[]
            {
                new HudElementLayout("a", -1f, 2f, 0.2f, 0.0f),
                new HudElementLayout("b", 0.5f, 0.5f, 1.0f, 0.8f)
            };

            IReadOnlyList<HudElementLayout> results = HudLayoutValidator.ValidateAll(inputs, safeArea);

            Assert.AreEqual(2, results.Count);
            Assert.AreEqual(0f, results[0].PosX, 0.0001f);
            Assert.AreEqual(1f, results[0].PosY, 0.0001f);
            Assert.AreEqual(HudLayoutValidator.MinScale, results[0].Scale, 0.0001f);
            Assert.AreEqual(HudLayoutValidator.MinOpacity, results[0].Opacity, 0.0001f);
            Assert.AreEqual(0.5f, results[1].PosX, 0.0001f);
        }
    }
}
