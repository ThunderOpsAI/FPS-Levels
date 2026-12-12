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

        [SerializeField] private bool autoTickInUpdate = true;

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

        [Header("Hazard Zone Pulse")]
        [Min(0.1f)]
        [SerializeField] private float hazardPulsePeriodSec = 0.75f;

        private float _climbElapsedSec = -1f;
        private float _climbStrength;

        private float _mantleElapsedSec = -1f;
        private float _mantleStrength;

        private float _jumpPadElapsedSec = -1f;
        private float _jumpPadStrength;
        private float _jumpPadFovDegrees;

        private float _hazardPulseTimerSec;
        private float _hazardOneShotRemainingSec;

        public int ClimbRungTickCount { get; private set; }
        public float CurrentClimbBobOffset { get; private set; }
        public float CurrentMantleDipOffset { get; private set; }
        public float CurrentJumpPadBurstOffset { get; private set; }
        public float CurrentTraversalFovOffsetDegrees { get; private set; }

        public bool IsHazardZoneActive { get; private set; }
        public float HazardIntensity { get; private set; }
        public float HazardPulseAlpha01 { get; private set; }

        public event Action<int> OnClimbRungTicked;
        public event Action<bool> OnMantleVaultTriggered;
        public event Action<float> OnJumpPadLaunched;
        public event Action<float> OnHazardPulse;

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
            _climbStrength = Mathf.Clamp(normalizedSpeed, 0.25f, 2.0f);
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
            _mantleStrength = Mathf.Clamp(strength, 0.25f, 2.0f) * (isVault ? 1.15f : 1.0f);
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
            _jumpPadStrength = Mathf.Clamp(strength, 0.25f, 2.5f);
            _jumpPadFovDegrees = Mathf.Max(0f, fovBurstDegrees);
            EvaluateCurves();

            OnJumpPadLaunched?.Invoke(_jumpPadStrength);

            if (dispatchAudio)
            {
                DispatchSfx(SfxJumpPadLaunch, 0.95f);
            }
        }

        public void SetHazardZoneActive(bool active, float intensity = 1.0f)
        {
            bool becameActive = active && !IsHazardZoneActive;
            IsHazardZoneActive = active;
            HazardIntensity = active ? Mathf.Clamp(intensity, 0.1f, 1.0f) : 0f;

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
            float clamped = Mathf.Clamp(intensity, 0.1f, 1.0f);
            HazardIntensity = Mathf.Max(HazardIntensity, clamped);
            _hazardOneShotRemainingSec = hazardPulsePeriodSec;
            HazardPulseAlpha01 = clamped;

            OnHazardPulse?.Invoke(clamped);

            if (dispatchAudio)
            {
                DispatchSfx(SfxHazardZonePulse, Mathf.Clamp(clamped, 0.4f, 1.0f));
            }
        }

        public void ResetAll()
        {
            _climbElapsedSec = -1f;
            _mantleElapsedSec = -1f;
            _jumpPadElapsedSec = -1f;
            _hazardPulseTimerSec = 0f;
            _hazardOneShotRemainingSec = 0f;
            IsHazardZoneActive = false;
            HazardIntensity = 0f;
            HazardPulseAlpha01 = 0f;
            CurrentClimbBobOffset = 0f;
            CurrentMantleDipOffset = 0f;
            CurrentJumpPadBurstOffset = 0f;
            CurrentTraversalFovOffsetDegrees = 0f;
        }

        public void Tick(float deltaTime)
        {
            float dt = Mathf.Max(0f, deltaTime);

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
                HazardPulseAlpha01 = Mathf.Lerp(0.25f, 1.0f, wave) * HazardIntensity;
            }
            else if (_hazardOneShotRemainingSec > 0f)
            {
                _hazardOneShotRemainingSec = Mathf.Max(0f, _hazardOneShotRemainingSec - dt);
                float period = Mathf.Max(0.1f, hazardPulsePeriodSec);
                HazardPulseAlpha01 = (_hazardOneShotRemainingSec / period) * HazardIntensity;
            }
            else
            {
                HazardPulseAlpha01 = 0f;
            }

            EvaluateCurves();
        }

        private void EvaluateCurves()
        {
            CurrentClimbBobOffset = _climbElapsedSec >= 0f
                ? climbRungCurve.Evaluate(_climbElapsedSec) * _climbStrength
                : 0f;

            CurrentMantleDipOffset = _mantleElapsedSec >= 0f
                ? mantleDipSurgeCurve.Evaluate(_mantleElapsedSec) * _mantleStrength
                : 0f;

            float jumpPadSample = _jumpPadElapsedSec >= 0f
                ? jumpPadBurstCurve.Evaluate(_jumpPadElapsedSec)
                : 0f;

            CurrentJumpPadBurstOffset = jumpPadSample * _jumpPadStrength;

            float mantleFov = _mantleElapsedSec >= 0f ? Mathf.Max(0f, CurrentMantleDipOffset) * 2.0f : 0f;
            float jumpFov = jumpPadSample * _jumpPadFovDegrees;
            CurrentTraversalFovOffsetDegrees = mantleFov + jumpFov;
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
