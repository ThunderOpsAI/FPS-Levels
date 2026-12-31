using System.Collections.Generic;
using NUnit.Framework;
using Studio.Core.Foundation;
using UnityEngine;
using VanguardBreach.View.Feel;

namespace VanguardBreach.Tests.FeelAndUi
{
    [TestFixture]
    public sealed class CombatAndTraversalJuiceTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
            ServiceLocator.Reset();
        }

        [Test]
        public void CombatJuice_HitVsHeadshotVsKill_HaveDistinctDurationsScalesAndTrauma()
        {
            CombatJuiceFeedback juice = CreateComponent<CombatJuiceFeedback>("CombatDiffTest");

            float normalDuration = juice.GetHitmarkerDuration(HitmarkerKind.Normal);
            float armorDuration = juice.GetHitmarkerDuration(HitmarkerKind.ArmorBreak);
            float headshotDuration = juice.GetHitmarkerDuration(HitmarkerKind.Headshot);
            float killDuration = juice.GetHitmarkerDuration(HitmarkerKind.Kill);

            Assert.Greater(headshotDuration, normalDuration);
            Assert.Greater(killDuration, headshotDuration);
            Assert.Greater(armorDuration, normalDuration);

            float normalPeak = juice.EvaluateHitmarkerScale(HitmarkerKind.Normal, 0f);
            float headshotPeak = juice.EvaluateHitmarkerScale(HitmarkerKind.Headshot, 0f);
            float killPeak = juice.EvaluateHitmarkerScale(HitmarkerKind.Kill, 0f);

            Assert.Greater(headshotPeak, normalPeak);
            Assert.Greater(killPeak, headshotPeak);

            Assert.Greater(CombatJuiceFeedback.GetHitmarkerTrauma(HitmarkerKind.Headshot), CombatJuiceFeedback.GetHitmarkerTrauma(HitmarkerKind.Normal));
            Assert.Greater(CombatJuiceFeedback.GetHitmarkerTrauma(HitmarkerKind.Kill), CombatJuiceFeedback.GetHitmarkerTrauma(HitmarkerKind.Headshot));

            juice.TriggerHitmarker(HitmarkerKind.Kill, dispatchAudio: false);
            Assert.AreEqual(HitmarkerKind.Kill, juice.ActiveHitmarker);
            Assert.AreEqual(killDuration, juice.ActiveHitmarkerDurationSec, 0.0001f);
            Assert.Greater(juice.HitmarkerScale, normalPeak);
            Assert.Greater(juice.Trauma01, 0f);
        }

        [Test]
        public void CombatJuice_TraumaClampsDecaysToZero_AndSanitizesNaN()
        {
            CombatJuiceFeedback juice = CreateComponent<CombatJuiceFeedback>("CombatTraumaTest");

            juice.AddTrauma(5.0f);
            Assert.AreEqual(1.0f, juice.Trauma01, 0.0001f);
            Assert.AreEqual(1.0f, juice.ShakeIntensity01, 0.0001f);

            juice.AddTrauma(float.NaN);
            juice.AddTrauma(float.PositiveInfinity);
            juice.AddTrauma(-10f);
            Assert.AreEqual(1.0f, juice.Trauma01, 0.0001f);

            for (int i = 0; i < 40; i++)
            {
                juice.Tick(0.05f);
                Assert.IsFalse(float.IsNaN(juice.CurrentShakePitchDegrees));
                Assert.IsFalse(float.IsNaN(juice.CurrentShakeYawDegrees));
                Assert.IsFalse(float.IsNaN(juice.CurrentShakeRollDegrees));
            }

            Assert.AreEqual(0f, juice.Trauma01, 0.0001f);
            Assert.AreEqual(0f, juice.CurrentShakePitchDegrees, 0.0001f);
            Assert.AreEqual(0f, juice.CurrentShakeYawDegrees, 0.0001f);
            Assert.AreEqual(0f, juice.CurrentShakeRollDegrees, 0.0001f);
        }

        [Test]
        public void CombatJuice_DamageVignetteSmoothsAndResetsCleanly_AndDamageArcsStayBounded()
        {
            CombatJuiceFeedback juice = CreateComponent<CombatJuiceFeedback>("CombatVignetteTest");

            for (int i = 0; i < 20; i++)
            {
                juice.TriggerDirectionalDamage(i * 25f, 1.2f, dispatchAudio: false);
            }

            Assert.LessOrEqual(juice.ActiveDamageArcs.Count, 8);
            Assert.LessOrEqual(juice.DamageVignetteTarget01, 1.0f);

            juice.Tick(0.03f);
            Assert.Greater(juice.DamageVignetteAlpha01, 0f);
            Assert.LessOrEqual(juice.DamageVignetteAlpha01, 1.0f);

            juice.ResetEffects();
            Assert.AreEqual(0, juice.ActiveDamageArcs.Count);
            Assert.AreEqual(0f, juice.DamageVignetteAlpha01, 0.0001f);
            Assert.AreEqual(0f, juice.DamageVignetteTarget01, 0.0001f);
            Assert.AreEqual(0f, juice.Trauma01, 0.0001f);
            Assert.AreEqual(HitmarkerKind.None, juice.ActiveHitmarker);
            Assert.AreEqual(0f, juice.CurrentRecoilOffset, 0.0001f);
            Assert.AreEqual(0f, juice.CurrentFovOffsetDegrees, 0.0001f);
        }

        [Test]
        public void TraversalJuice_FovEnvelopesAndLandingDip_ClampSafely_AndResetImmediately()
        {
            TraversalJuiceFeedback traversal = CreateComponent<TraversalJuiceFeedback>("TraversalClampTest");

            traversal.TriggerGrappleKick(2.0f, 12.0f, dispatchAudio: false);
            traversal.TriggerZiplineKick(2.0f, 12.0f, dispatchAudio: false);
            traversal.TriggerJetpackThrust(2.0f, 12.0f, dispatchAudio: false);
            traversal.TriggerBlinkDash(2.0f, 12.0f, dispatchAudio: false);
            traversal.TriggerJumpPadLaunch(2.5f, 12.0f, dispatchAudio: false);

            traversal.Tick(0.04f);
            Assert.GreaterOrEqual(traversal.CurrentTraversalFovOffsetDegrees, traversal.MinTraversalFovOffsetDegrees);
            Assert.LessOrEqual(traversal.CurrentTraversalFovOffsetDegrees, traversal.MaxTraversalFovOffsetDegrees);

            traversal.TriggerLandingDip(2.0f, dispatchAudio: false);
            traversal.Tick(0.05f);
            Assert.Less(traversal.CurrentLandingDipOffset, 0f);
            Assert.GreaterOrEqual(traversal.CurrentLandingDipOffset, -1.25f);

            // Sanitize NaN inputs.
            traversal.TriggerBlinkDash(float.NaN, float.PositiveInfinity, dispatchAudio: false);
            traversal.TriggerLandingDip(float.NaN, dispatchAudio: false);
            traversal.Tick(0.02f);
            Assert.IsFalse(float.IsNaN(traversal.CurrentTraversalFovOffsetDegrees));
            Assert.IsFalse(float.IsNaN(traversal.CurrentLandingDipOffset));

            // Instant reset clears every active envelope and offset.
            traversal.SetHazardZoneActive(true, 1.0f);
            traversal.ResetEffects();
            Assert.AreEqual(0f, traversal.CurrentTraversalFovOffsetDegrees, 0.0001f);
            Assert.AreEqual(0f, traversal.CurrentLandingDipOffset, 0.0001f);
            Assert.AreEqual(0f, traversal.CurrentGrappleFovOffset, 0.0001f);
            Assert.AreEqual(0f, traversal.CurrentZiplineFovOffset, 0.0001f);
            Assert.AreEqual(0f, traversal.CurrentJetpackFovOffset, 0.0001f);
            Assert.AreEqual(0f, traversal.CurrentBlinkFovOffset, 0.0001f);
            Assert.AreEqual(0f, traversal.HazardPulseAlpha01, 0.0001f);
            Assert.IsFalse(traversal.IsHazardZoneActive);
        }

        [Test]
        public void PooledSfxPlayer_EnforcesCapReuse_DeterministicVariation_AndSafeMissingClips()
        {
            PooledSfxPlayer player = CreateComponent<PooledSfxPlayer>("PooledSfxTest");

            // Missing or null clip handling must return null safely without throwing.
            player.RegisterClip("null_clip", null);
            Assert.IsFalse(player.HasClip("null_clip"));
            Assert.IsNull(player.PlayOneShot(null, Vector3.zero));
            Assert.IsNull(player.PlayOneShot("missing_sfx", Vector3.zero));
            Assert.IsNull(player.PlayOneShotWithVariation("missing_sfx", Vector3.zero));
            Assert.IsNull(player.PlayLoop("missing_sfx", Vector3.zero));

            AudioClip clip = AudioClip.Create("test_tone", 128, 1, 22050, false);
            _createdObjects.Add(clip);
            player.RegisterClip("sfx_test_shot", clip);
            Assert.IsTrue(player.HasClip("sfx_test_shot"));

            // Deterministic seed produces identical pitch and volume.
            AudioSource first = player.PlayOneShotWithVariation("sfx_test_shot", Vector3.zero, 0.9f, 0.05f, 0.06f, variationSeed: 42);
            float firstPitch = player.LastPlayedPitch;
            float firstVolume = player.LastPlayedVolume;

            AudioSource second = player.PlayOneShotWithVariation("sfx_test_shot", Vector3.zero, 0.9f, 0.05f, 0.06f, variationSeed: 42);
            Assert.NotNull(first);
            Assert.NotNull(second);
            Assert.AreEqual(firstPitch, player.LastPlayedPitch, 0.0001f);
            Assert.AreEqual(firstVolume, player.LastPlayedVolume, 0.0001f);

            // Spatial falloff defaults are safe.
            Assert.Greater(first.spatialBlend, 0f);
            Assert.Greater(first.minDistance, 0f);
            Assert.Greater(first.maxDistance, first.minDistance);
            Assert.AreEqual(0f, first.dopplerLevel, 0.0001f);

            // Pool strictly caps and reuses voices across many calls.
            for (int i = 0; i < 40; i++)
            {
                AudioSource voice = player.PlayOneShotWithVariation("sfx_test_shot", new Vector3(i, 0f, 0f), 0.8f, 0.06f, 0.06f);
                Assert.NotNull(voice);
            }

            Assert.AreEqual(player.MaxPoolSize, player.PoolSize);
            Assert.LessOrEqual(player.PoolSize, PooledSfxPlayer.MaxAllowedPoolSize);

            player.StopAll();
            Assert.AreEqual(0, player.ActiveVoiceCount);
        }

        private T CreateComponent<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            _createdObjects.Add(go);
            return go.AddComponent<T>();
        }
    }
}
