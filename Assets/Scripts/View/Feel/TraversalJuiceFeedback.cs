using System;
using Studio.Core.Foundation;
using UnityEngine;

namespace VanguardBreach.View.Feel
{
    /// <summary>
    /// Manages traversal and obstacle game feel: climb rung ticks, mantle/vault camera dip & surge,
    /// jump-pad launch bursts, and hazard zone warning pulses, with IAudioService SFX dispatch.
    /// </summary>
    public sealed class TraversalJuiceFeedback : MonoBehaviour
    {
        public const string SfxClimbRungTick = "sfx_climb_rung_tick";
        public const string SfxMantleVaultSurge = "sfx_mantle_vault_surge";
        public const string SfxJumpPadLaunch = "sfx_jump_pad_launch";
        public const string SfxHazardZonePulse = "sfx_hazard_zone_pulse";
        public const string SfxGrappleKick = "sfx_grapple_kick";
        public const string SfxZiplineKick = "sfx_zipline_kick";
        public const string SfxJetpackThrust = "sfx_jetpack_thrust";
        public const string SfxBlinkDash = "sfx_blink_dash";
        public const string SfxLandingDip = "sfx_landing_dip";

        [SerializeField] private bool autoTickInUpdate = true;

        [Header("Safe Clamps")]
        [Range(-8f, 0f)]
        [SerializeField] private float minTraversalFovOffsetDegrees = -4.0f;

        [Range(1f, 20f)]
        [SerializeField] private float maxTraversalFovOffsetDegrees = 12.0f;

        [Min(0.1f)]
        [SerializeField] private float maxLandingDipOffset = 1.25f;

        [Header("Climb Rung Tick")]
        [Min(0.05f)]
        [SerializeField] private float climbRungDurationSec = 0.14f;

        [SerializeField] private AnimationCurve climbRungCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.04f, 1.00f),
            new Keyframe(0.14f, 0.00f));

        [Header("Mantle / Vault Dip & Surge")]
        [SerializeField] private AnimationCurve mantleDipSurgeCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.08f, -0.65f),
            new Keyframe(0.22f, 1.00f),
            new Keyframe(0.38f, 0.00f));

        [Header("Jump-Pad Launch Burst")]
        [SerializeField] private AnimationCurve jumpPadBurstCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.06f, 1.00f),
            new Keyframe(0.35f, 0.00f));

        [Header("Grapple / Zipline / Jetpack / Blink FOV Envelopes")]
        [SerializeField] private AnimationCurve grappleFovCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.06f, 1.00f),
            new Keyframe(0.24f, 0.65f),
            new Keyframe(0.45f, 0.00f));

        [SerializeField] private AnimationCurve ziplineFovCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.08f, 1.00f),
            new Keyframe(0.30f, 0.70f),
            new Keyframe(0.55f, 0.00f));

        [SerializeField] private AnimationCurve jetpackFovCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.07f, 1.00f),
            new Keyframe(0.28f, 0.45f),
            new Keyframe(0.42f, 0.00f));

        [SerializeField] private AnimationCurve blinkFovCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.03f, 1.00f),
            new Keyframe(0.12f, -0.22f),
            new Keyframe(0.24f, 0.00f));

        [Header("Landing Dip Envelope")]
        [SerializeField] private AnimationCurve landingDipCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.05f, -1.00f),
            new Keyframe(0.18f, -0.20f),
            new Keyframe(0.28f, 0.00f));

        [Header("Hazard Zone Pulse")]
        [Min(0.1f)]
        [SerializeField] private float hazardPulsePeriodSec = 0.75f;

        private const float ZeroEpsilon = 0.0005f;

        private float _climbElapsedSec = -1f;
        private float _climbStrength;

        private float _mantleElapsedSec = -1f;
        private float _mantleStrength;

        private float _jumpPadElapsedSec = -1f;
        private float _jumpPadStrength;
        private float _jumpPadFovDegrees;

        private float _grappleElapsedSec = -1f;
        private float _grappleFovDegrees;

        private float _ziplineElapsedSec = -1f;
        private float _ziplineFovDegrees;

        private float _jetpackElapsedSec = -1f;
        private float _jetpackFovDegrees;

        private float _blinkElapsedSec = -1f;
        private float _blinkFovDegrees;

        private float _landingDipElapsedSec = -1f;
        private float _landingDipStrength;

        private float _hazardPulseTimerSec;
        private float _hazardOneShotRemainingSec;

        public int ClimbRungTickCount { get; private set; }
        public float CurrentClimbBobOffset { get; private set; }
        public float CurrentMantleDipOffset { get; private set; }
        public float CurrentJumpPadBurstOffset { get; private set; }
        public float CurrentLandingDipOffset { get; private set; }
        public float CurrentGrappleFovOffset { get; private set; }
        public float CurrentZiplineFovOffset { get; private set; }
        public float CurrentJetpackFovOffset { get; private set; }
        public float CurrentBlinkFovOffset { get; private set; }
        public float CurrentTraversalFovOffsetDegrees { get; private set; }
        public float CurrentCameraVerticalOffset =>
            CurrentClimbBobOffset + CurrentMantleDipOffset + CurrentLandingDipOffset;

        public float MinTraversalFovOffsetDegrees => minTraversalFovOffsetDegrees;
        public float MaxTraversalFovOffsetDegrees => maxTraversalFovOffsetDegrees;

        public bool IsHazardZoneActive { get; private set; }
        public float HazardIntensity { get; private set; }
        public float HazardPulseAlpha01 { get; private set; }

        public event Action<int> OnClimbRungTicked;
        public event Action<bool> OnMantleVaultTriggered;
        public event Action<float> OnJumpPadLaunched;
        public event Action<float> OnHazardPulse;
        public event Action<float> OnLandingDipped;

        private void Update()
        {
            if (autoTickInUpdate)
            {
                Tick(Time.deltaTime);
            }
        }

        public void TriggerClimbRungTick(float normalizedSpeed = 1.0f, bool dispatchAudio = true)
        {
            ClimbRungTickCount++;
            _climbElapsedSec = 0f;
            _climbStrength = Mathf.Clamp(SanitizeFinite(normalizedSpeed, 1.0f), 0.25f, 2.0f);
            EvaluateCurves();

            OnClimbRungTicked?.Invoke(ClimbRungTickCount);

            if (dispatchAudio)
            {
                DispatchSfx(SfxClimbRungTick, Mathf.Clamp(0.65f * _climbStrength, 0.35f, 1.0f));
            }
        }

        public void TriggerMantleVault(bool isVault = false, float strength = 1.0f, bool dispatchAudio = true)
        {
            _mantleElapsedSec = 0f;
            _mantleStrength = Mathf.Clamp(SanitizeFinite(strength, 1.0f), 0.25f, 2.0f) * (isVault ? 1.15f : 1.0f);
            EvaluateCurves();

            OnMantleVaultTriggered?.Invoke(isVault);

            if (dispatchAudio)
            {
                DispatchSfx(SfxMantleVaultSurge, 0.85f);
            }
        }

        public void TriggerJumpPadLaunch(float strength = 1.0f, float fovBurstDegrees = 6.0f, bool dispatchAudio = true)
        {
            _jumpPadElapsedSec = 0f;
            _jumpPadStrength = Mathf.Clamp(SanitizeFinite(strength, 1.0f), 0.25f, 2.5f);
            _jumpPadFovDegrees = Mathf.Clamp(SanitizeFinite(fovBurstDegrees, 0f), 0f, maxTraversalFovOffsetDegrees);
            EvaluateCurves();

            OnJumpPadLaunched?.Invoke(_jumpPadStrength);

            if (dispatchAudio)
            {
                DispatchSfx(SfxJumpPadLaunch, 0.95f);
            }
        }

        public void TriggerGrappleKick(float strength = 1.0f, float fovKickDegrees = 7.0f, bool dispatchAudio = true)
        {
            float safeStrength = Mathf.Clamp(SanitizeFinite(strength, 1.0f), 0.25f, 2.0f);
            float safeFov = Mathf.Clamp(SanitizeFinite(fovKickDegrees, 0f), 0f, maxTraversalFovOffsetDegrees);
            _grappleElapsedSec = 0f;
            _grappleFovDegrees = Mathf.Clamp(safeFov * safeStrength, 0f, maxTraversalFovOffsetDegrees);
            EvaluateCurves();

            if (dispatchAudio)
            {
                DispatchSfx(SfxGrappleKick, Mathf.Clamp(0.8f * safeStrength, 0.4f, 1.0f));
            }
        }

        public void TriggerZiplineKick(float strength = 1.0f, float fovKickDegrees = 5.5f, bool dispatchAudio = true)
        {
            float safeStrength = Mathf.Clamp(SanitizeFinite(strength, 1.0f), 0.25f, 2.0f);
            float safeFov = Mathf.Clamp(SanitizeFinite(fovKickDegrees, 0f), 0f, maxTraversalFovOffsetDegrees);
            _ziplineElapsedSec = 0f;
            _ziplineFovDegrees = Mathf.Clamp(safeFov * safeStrength, 0f, maxTraversalFovOffsetDegrees);
            EvaluateCurves();

            if (dispatchAudio)
            {
                DispatchSfx(SfxZiplineKick, Mathf.Clamp(0.75f * safeStrength, 0.4f, 1.0f));
            }
        }

        public void TriggerJetpackThrust(float strength = 1.0f, float fovKickDegrees = 4.5f, bool dispatchAudio = true)
        {
            float safeStrength = Mathf.Clamp(SanitizeFinite(strength, 1.0f), 0.25f, 2.0f);
            float safeFov = Mathf.Clamp(SanitizeFinite(fovKickDegrees, 0f), 0f, maxTraversalFovOffsetDegrees);
            _jetpackElapsedSec = 0f;
            _jetpackFovDegrees = Mathf.Clamp(safeFov * safeStrength, 0f, maxTraversalFovOffsetDegrees);
            EvaluateCurves();

            if (dispatchAudio)
            {
                DispatchSfx(SfxJetpackThrust, Mathf.Clamp(0.7f * safeStrength, 0.35f, 1.0f));
            }
        }

        public void TriggerBlinkDash(float strength = 1.0f, float fovKickDegrees = 9.0f, bool dispatchAudio = true)
        {
            float safeStrength = Mathf.Clamp(SanitizeFinite(strength, 1.0f), 0.25f, 2.0f);
            float safeFov = Mathf.Clamp(SanitizeFinite(fovKickDegrees, 0f), 0f, maxTraversalFovOffsetDegrees);
            _blinkElapsedSec = 0f;
            _blinkFovDegrees = Mathf.Clamp(safeFov * safeStrength, 0f, maxTraversalFovOffsetDegrees);
            EvaluateCurves();

            if (dispatchAudio)
            {
                DispatchSfx(SfxBlinkDash, Mathf.Clamp(0.9f * safeStrength, 0.45f, 1.0f));
            }
        }

        public void TriggerLandingDip(float impactIntensity = 1.0f, bool dispatchAudio = true)
        {
            float safeImpact = Mathf.Clamp(SanitizeFinite(impactIntensity, 0f), 0.1f, 2.0f);
            _landingDipElapsedSec = 0f;
            _landingDipStrength = Mathf.Clamp(safeImpact * 0.55f, 0.05f, Mathf.Max(0.1f, maxLandingDipOffset));
            EvaluateCurves();

            OnLandingDipped?.Invoke(_landingDipStrength);

            if (dispatchAudio)
            {
                DispatchSfx(SfxLandingDip, Mathf.Clamp(0.55f * safeImpact, 0.3f, 1.0f));
            }
        }

        public void SetHazardZoneActive(bool active, float intensity = 1.0f)
        {
            bool becameActive = active && !IsHazardZoneActive;
            IsHazardZoneActive = active;
            HazardIntensity = active ? Mathf.Clamp(SanitizeFinite(intensity, 0.1f), 0.1f, 1.0f) : 0f;

            if (!active)
            {
                _hazardPulseTimerSec = 0f;
                if (_hazardOneShotRemainingSec <= 0f)
                {
                    HazardPulseAlpha01 = 0f;
                }
                return;
            }

            if (becameActive)
            {
                TriggerHazardPulse(HazardIntensity, dispatchAudio: true);
            }
        }

        public void TriggerHazardPulse(float intensity = 1.0f, bool dispatchAudio = true)
        {
            float clamped = Mathf.Clamp(SanitizeFinite(intensity, 0.1f), 0.1f, 1.0f);
            HazardIntensity = Mathf.Max(HazardIntensity, clamped);
            _hazardOneShotRemainingSec = hazardPulsePeriodSec;
            HazardPulseAlpha01 = clamped;

            OnHazardPulse?.Invoke(clamped);

            if (dispatchAudio)
            {
                DispatchSfx(SfxHazardZonePulse, Mathf.Clamp(clamped, 0.4f, 1.0f));
            }
        }

        /// <summary>
        /// Immediately zeroes all active traversal FOV kicks, camera dips, and hazard pulses.
        /// Safe to call on player respawn or scene teardown.
        /// </summary>
        public void ResetEffects()
        {
            _climbElapsedSec = -1f;
            _climbStrength = 0f;
            _mantleElapsedSec = -1f;
            _mantleStrength = 0f;
            _jumpPadElapsedSec = -1f;
            _jumpPadStrength = 0f;
            _jumpPadFovDegrees = 0f;
            _grappleElapsedSec = -1f;
            _grappleFovDegrees = 0f;
            _ziplineElapsedSec = -1f;
            _ziplineFovDegrees = 0f;
            _jetpackElapsedSec = -1f;
            _jetpackFovDegrees = 0f;
            _blinkElapsedSec = -1f;
            _blinkFovDegrees = 0f;
            _landingDipElapsedSec = -1f;
            _landingDipStrength = 0f;
            _hazardPulseTimerSec = 0f;
            _hazardOneShotRemainingSec = 0f;
            IsHazardZoneActive = false;
            HazardIntensity = 0f;
            HazardPulseAlpha01 = 0f;
            CurrentClimbBobOffset = 0f;
            CurrentMantleDipOffset = 0f;
            CurrentJumpPadBurstOffset = 0f;
            CurrentLandingDipOffset = 0f;
            CurrentGrappleFovOffset = 0f;
            CurrentZiplineFovOffset = 0f;
            CurrentJetpackFovOffset = 0f;
            CurrentBlinkFovOffset = 0f;
            CurrentTraversalFovOffsetDegrees = 0f;
        }

        public void ResetAll()
        {
            ResetEffects();
        }

        public void Tick(float deltaTime)
        {
            float dt = Mathf.Clamp(SanitizeFinite(deltaTime, 0f), 0f, 1.0f);

            if (_climbElapsedSec >= 0f)
            {
                _climbElapsedSec += dt;
                float end = Mathf.Max(climbRungDurationSec, GetCurveEndTime(climbRungCurve));
                if (_climbElapsedSec >= end)
                {
                    _climbElapsedSec = -1f;
                    CurrentClimbBobOffset = 0f;
                }
            }

            if (_mantleElapsedSec >= 0f)
            {
                _mantleElapsedSec += dt;
                if (_mantleElapsedSec >= GetCurveEndTime(mantleDipSurgeCurve))
                {
                    _mantleElapsedSec = -1f;
                    CurrentMantleDipOffset = 0f;
                }
            }

            if (_jumpPadElapsedSec >= 0f)
            {
                _jumpPadElapsedSec += dt;
                if (_jumpPadElapsedSec >= GetCurveEndTime(jumpPadBurstCurve))
                {
                    _jumpPadElapsedSec = -1f;
                    CurrentJumpPadBurstOffset = 0f;
                }
            }

            if (_grappleElapsedSec >= 0f)
            {
                _grappleElapsedSec += dt;
                if (_grappleElapsedSec >= GetCurveEndTime(grappleFovCurve))
                {
                    _grappleElapsedSec = -1f;
                    CurrentGrappleFovOffset = 0f;
                }
            }

            if (_ziplineElapsedSec >= 0f)
            {
                _ziplineElapsedSec += dt;
                if (_ziplineElapsedSec >= GetCurveEndTime(ziplineFovCurve))
                {
                    _ziplineElapsedSec = -1f;
                    CurrentZiplineFovOffset = 0f;
                }
            }

            if (_jetpackElapsedSec >= 0f)
            {
                _jetpackElapsedSec += dt;
                if (_jetpackElapsedSec >= GetCurveEndTime(jetpackFovCurve))
                {
                    _jetpackElapsedSec = -1f;
                    CurrentJetpackFovOffset = 0f;
                }
            }

            if (_blinkElapsedSec >= 0f)
            {
                _blinkElapsedSec += dt;
                if (_blinkElapsedSec >= GetCurveEndTime(blinkFovCurve))
                {
                    _blinkElapsedSec = -1f;
                    CurrentBlinkFovOffset = 0f;
                }
            }

            if (_landingDipElapsedSec >= 0f)
            {
                _landingDipElapsedSec += dt;
                if (_landingDipElapsedSec >= GetCurveEndTime(landingDipCurve))
                {
                    _landingDipElapsedSec = -1f;
                    CurrentLandingDipOffset = 0f;
                }
            }

            if (IsHazardZoneActive)
            {
                _hazardPulseTimerSec += dt;
                float period = Mathf.Max(0.1f, hazardPulsePeriodSec);
                if (_hazardPulseTimerSec >= period)
                {
                    _hazardPulseTimerSec -= period;
                    OnHazardPulse?.Invoke(HazardIntensity);
                }

                float wave = 0.5f + 0.5f * Mathf.Sin((_hazardPulseTimerSec / period) * Mathf.PI * 2f);
                HazardPulseAlpha01 = Mathf.Clamp01(Mathf.Lerp(0.25f, 1.0f, wave) * HazardIntensity);
            }
            else if (_hazardOneShotRemainingSec > 0f)
            {
                _hazardOneShotRemainingSec = Mathf.Max(0f, _hazardOneShotRemainingSec - dt);
                float period = Mathf.Max(0.1f, hazardPulsePeriodSec);
                HazardPulseAlpha01 = Mathf.Clamp01((_hazardOneShotRemainingSec / period) * HazardIntensity);
                if (HazardPulseAlpha01 <= ZeroEpsilon)
                {
                    HazardPulseAlpha01 = 0f;
                }
            }
            else
            {
                HazardPulseAlpha01 = 0f;
            }

            EvaluateCurves();
        }

        private void EvaluateCurves()
        {
            CurrentClimbBobOffset = _climbElapsedSec >= 0f && climbRungCurve != null
                ? SanitizeFinite(climbRungCurve.Evaluate(_climbElapsedSec) * _climbStrength, 0f)
                : 0f;

            CurrentMantleDipOffset = _mantleElapsedSec >= 0f && mantleDipSurgeCurve != null
                ? SanitizeFinite(mantleDipSurgeCurve.Evaluate(_mantleElapsedSec) * _mantleStrength, 0f)
                : 0f;

            float jumpPadSample = _jumpPadElapsedSec >= 0f && jumpPadBurstCurve != null
                ? SanitizeFinite(jumpPadBurstCurve.Evaluate(_jumpPadElapsedSec), 0f)
                : 0f;
            CurrentJumpPadBurstOffset = jumpPadSample * _jumpPadStrength;

            float rawDip = _landingDipElapsedSec >= 0f && landingDipCurve != null
                ? SanitizeFinite(landingDipCurve.Evaluate(_landingDipElapsedSec) * _landingDipStrength, 0f)
                : 0f;
            CurrentLandingDipOffset = Mathf.Clamp(rawDip, -Mathf.Max(0.1f, maxLandingDipOffset), 0f);

            CurrentGrappleFovOffset = _grappleElapsedSec >= 0f && grappleFovCurve != null
                ? SanitizeFinite(grappleFovCurve.Evaluate(_grappleElapsedSec) * _grappleFovDegrees, 0f)
                : 0f;

            CurrentZiplineFovOffset = _ziplineElapsedSec >= 0f && ziplineFovCurve != null
                ? SanitizeFinite(ziplineFovCurve.Evaluate(_ziplineElapsedSec) * _ziplineFovDegrees, 0f)
                : 0f;

            CurrentJetpackFovOffset = _jetpackElapsedSec >= 0f && jetpackFovCurve != null
                ? SanitizeFinite(jetpackFovCurve.Evaluate(_jetpackElapsedSec) * _jetpackFovDegrees, 0f)
                : 0f;

            CurrentBlinkFovOffset = _blinkElapsedSec >= 0f && blinkFovCurve != null
                ? SanitizeFinite(blinkFovCurve.Evaluate(_blinkElapsedSec) * _blinkFovDegrees, 0f)
                : 0f;

            float mantleFov = _mantleElapsedSec >= 0f ? Mathf.Max(0f, CurrentMantleDipOffset) * 2.0f : 0f;
            float jumpFov = jumpPadSample * _jumpPadFovDegrees;
            float totalFov = mantleFov + jumpFov + CurrentGrappleFovOffset + CurrentZiplineFovOffset
                + CurrentJetpackFovOffset + CurrentBlinkFovOffset;

            CurrentTraversalFovOffsetDegrees = Mathf.Clamp(
                SanitizeFinite(totalFov, 0f),
                minTraversalFovOffsetDegrees,
                maxTraversalFovOffsetDegrees);
        }

        private static float SanitizeFinite(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;
        }

        private static float GetCurveEndTime(AnimationCurve curve)
        {
            if (curve == null || curve.length == 0)
            {
                return 0f;
            }

            return curve.keys[curve.length - 1].time;
        }

        private static void DispatchSfx(string sfxId, float volumeScale)
        {
            if (string.IsNullOrEmpty(sfxId))
            {
                return;
            }

            if (ServiceLocator.TryGet<IAudioService>(out IAudioService audioService))
            {
                audioService.PlaySfx(sfxId, volumeScale);
            }
        }
    }
}
