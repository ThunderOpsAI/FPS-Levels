using FPS.Core.Hud;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class ControlProfileAndPresetTests
    {
        [Test]
        public void ControlProfileConfig_ClampsUnsafeValues()
        {
            var cfg = new ControlProfileConfig
            {
                AimSensitivity = 99f,
                GyroSensitivity = -5f,
                StickyAimAssistStrength = 3.5f,
                FireHoldDragRadiusPx = 2f
            };
            cfg.ClampToSafeRanges();

            Assert.AreEqual(3.0f, cfg.AimSensitivity);
            Assert.AreEqual(0.2f, cfg.GyroSensitivity);
            Assert.AreEqual(1.0f, cfg.StickyAimAssistStrength);
            Assert.AreEqual(8.0f, cfg.FireHoldDragRadiusPx);
        }

        [Test]
        public void AimCurveEvaluator_IsSymmetricAndMonotonicAcrossAllCurveTypes()
        {
            foreach (AimResponseCurveType curve in new[]
            {
                AimResponseCurveType.Linear,
                AimResponseCurveType.Exponential,
                AimResponseCurveType.DualZoneSCurve
            })
            {
                float low = AimCurveEvaluator.Evaluate(0.25f, curve);
                float mid = AimCurveEvaluator.Evaluate(0.60f, curve);
                float high = AimCurveEvaluator.Evaluate(0.95f, curve);
                float neg = AimCurveEvaluator.Evaluate(-0.60f, curve);

                Assert.Greater(low, 0f);
                Assert.Greater(mid, low);
                Assert.Greater(high, mid);
                Assert.AreEqual(-mid, neg, 0.0001f);
            }
        }

        [Test]
        public void HudLayoutPresetFactory_MirrorsLeftHandedAndBuildsOneHandedInsideSafeArea()
        {
            var safe = new SafeAreaBounds(40f, 20f, 1880f, 1060f);
            var defaults = new[]
            {
                new HudElementLayout("MoveStick", 240f, 240f, 1.0f, 0.85f, 90f, 90f),
                new HudElementLayout("FireButton", 1680f, 260f, 1.1f, 0.90f, 70f, 70f)
            };

            var mirrored = HudLayoutPresetFactory.MirrorHorizontally(defaults, safe);
            Assert.Greater(mirrored[0].PosX, 1500f);
            Assert.Less(mirrored[1].PosX, 400f);

            var oneHanded = HudLayoutPresetFactory.BuildOneHandedAssistLayout(defaults, safe, rightHandPrimary: true);
            for (int i = 0; i < oneHanded.Count; i++)
            {
                Assert.GreaterOrEqual(oneHanded[i].PosX - (oneHanded[i].HalfWidth * oneHanded[i].Scale), safe.MinX - 0.01f);
                Assert.LessOrEqual(oneHanded[i].PosX + (oneHanded[i].HalfWidth * oneHanded[i].Scale), safe.MaxX + 0.01f);
                Assert.GreaterOrEqual(oneHanded[i].PosY - (oneHanded[i].HalfHeight * oneHanded[i].Scale), safe.MinY - 0.01f);
                Assert.LessOrEqual(oneHanded[i].PosY + (oneHanded[i].HalfHeight * oneHanded[i].Scale), safe.MaxY + 0.01f);
            }
        }
    }
}
