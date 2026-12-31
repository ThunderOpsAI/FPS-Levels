using System;
using System.Collections.Generic;
using Studio.Core.Foundation;
using UnityEngine;

namespace VanguardBreach.View.Feel
{
    public enum HitmarkerKind
    {
        None = 0,
        Normal = 1,
        Headshot = 2,
        ArmorBreak = 3,
        Kill = 4
    }

    public struct DamageArcEntry
    {
        public float AngleDegrees;
        public float Intensity;
        public float RemainingSeconds;
        public float TotalSeconds;

        public float NormalizedOpacity =>
            TotalSeconds <= 0f ? 0f : Mathf.Clamp01(RemainingSeconds / TotalSeconds) * Mathf.Clamp01(Intensity);
    }

    /// <summary>
    /// Manages combat game feel: hitmarkers (normal/headshot/armor break/kill),
    /// directional damage arcs, recoil & FOV kick curves, and Studio.Core.Foundation IAudioService SFX dispatch.
    /// </summary>
    public sealed class CombatJuiceFeedback : MonoBehaviour
    {
        public const string SfxHitmarkerNormal = "sfx_hitmarker_normal";
        public const string SfxHitmarkerHeadshot = "sfx_hitmarker_headshot";
        public const string SfxHitmarkerArmorBreak = "sfx_hitmarker_armor_break";
        public const string SfxHitmarkerKill = "sfx_hitmarker_kill";
        public const string SfxDamageTaken = "sfx_damage_taken";
        public const string SfxWeaponFireKick = "sfx_weapon_fire_kick";
        public const string SfxUiClick = "sfx_ui_click";

        [Header("Hitmarker Timings")]
        [Min(0.05f)]
        [SerializeField] private float hitmarkerDurationSec = 0.18f;

        [Min(0.05f)]
        [SerializeField] private float headshotDurationSec = 0.24f;

        [Min(0.05f)]
        [SerializeField] private float armorBreakDurationSec = 0.22f;

        [Min(0.05f)]
        [SerializeField] private float killDurationSec = 0.34f;

        [Min(0.05f)]
        [SerializeField] private float damageArcDurationSec = 0.85f;

        [Range(1, 16)]
        [SerializeField] private int maxDamageArcs = 8;

        [SerializeField] private bool autoTickInUpdate = true;

        [Header("Hitmarker Differentiation Curves")]
        [SerializeField] private AnimationCurve normalHitmarkerCurve = new AnimationCurve(
            new Keyframe(0.00f, 1.00f),
            new Keyframe(0.35f, 0.78f),
            new Keyframe(1.00f, 0.00f));

        [SerializeField] private AnimationCurve headshotHitmarkerCurve = new AnimationCurve(
            new Keyframe(0.00f, 1.45f),
            new Keyframe(0.20f, 1.15f),
            new Keyframe(1.00f, 0.00f));

        [SerializeField] private AnimationCurve armorBreakHitmarkerCurve = new AnimationCurve(
            new Keyframe(0.00f, 1.25f),
            new Keyframe(0.25f, 1.00f),
            new Keyframe(1.00f, 0.00f));

        [SerializeField] private AnimationCurve killHitmarkerCurve = new AnimationCurve(
            new Keyframe(0.00f, 1.75f),
            new Keyframe(0.18f, 1.35f),
            new Keyframe(0.55f, 0.85f),
            new Keyframe(1.00f, 0.00f));

        [Header("Recoil & FOV Kick Curves")]
        [SerializeField] private AnimationCurve recoilKickCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.04f, 1.00f),
            new Keyframe(0.18f, 0.00f));

        [SerializeField] private AnimationCurve fovKickCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.05f, 1.00f),
            new Keyframe(0.22f, 0.00f));

        [Min(0.1f)]
        [SerializeField] private float maxRecoilOffset = 4.0f;

        [Min(0.1f)]
        [SerializeField] private float maxFovKickDegrees = 8.0f;

        [Header("Micro-Shake Trauma")]
        [Min(0.1f)]
        [SerializeField] private float traumaDecayPerSec = 2.4f;

        [Range(0f, 6f)]
        [SerializeField] private float maxShakePitchDegrees = 2.2f;

        [Range(0f, 6f)]
        [SerializeField] private float maxShakeYawDegrees = 1.6f;

        [Range(0f, 4f)]
        [SerializeField] private float maxShakeRollDegrees = 1.2f;

        [Min(1f)]
        [SerializeField] private float shakeFrequencyHz = 28f;

        [Header("Damage Vignette Smoothing")]
        [Min(0.5f)]
        [SerializeField] private float vignetteAttackSpeed = 16f;

        [Min(0.2f)]
        [SerializeField] private float vignetteDecaySpeed = 2.2f;

        [Range(0.1f, 1f)]
        [SerializeField] private float maxVignetteAlpha = 0.85f;

        private const float ZeroEpsilon = 0.0005f;

        private readonly List<DamageArcEntry> _damageArcs = new List<DamageArcEntry>(8);

        private float _activeHitmarkerDurationSec;
        private float _recoilElapsedSec = -1f;
        private float _recoilStrength;
        private float _fovKickElapsedSec = -1f;
        private float _fovKickDegrees;

        private float _trauma01;
        private float _shakePhaseSec;
        private float _vignetteTarget01;

        public HitmarkerKind ActiveHitmarker { get; private set; }
        public float HitmarkerRemainingSec { get; private set; }
        public float ActiveHitmarkerDurationSec => _activeHitmarkerDurationSec;
        public float HitmarkerAlpha01 =>
            _activeHitmarkerDurationSec <= 0f ? 0f : Mathf.Clamp01(HitmarkerRemainingSec / _activeHitmarkerDurationSec);
        public float HitmarkerScale { get; private set; }

        public float CurrentRecoilOffset { get; private set; }
        public float CurrentFovOffsetDegrees { get; private set; }

        public float Trauma01 => _trauma01;
        public float ShakeIntensity01 => _trauma01 * _trauma01;
        public float CurrentShakePitchDegrees { get; private set; }
        public float CurrentShakeYawDegrees { get; private set; }
        public float CurrentShakeRollDegrees { get; private set; }
        public Vector3 CurrentShakeOffsetEuler =>
            new Vector3(CurrentShakePitchDegrees, CurrentShakeYawDegrees, CurrentShakeRollDegrees);

        public float DamageVignetteTarget01 => _vignetteTarget01;
        public float DamageVignetteAlpha01 { get; private set; }

        public IReadOnlyList<DamageArcEntry> ActiveDamageArcs => _damageArcs;

        public event Action<HitmarkerKind> OnHitmarkerTriggered;
        public event Action<DamageArcEntry> OnDamageArcAdded;

        private void Update()
        {
            if (autoTickInUpdate)
            {
                Tick(Time.deltaTime);
            }
        }

        public void TriggerHitmarker(HitmarkerKind kind, bool dispatchAudio = true)
        {
            if (kind == HitmarkerKind.None)
            {
                return;
            }

            ActiveHitmarker = kind;
            _activeHitmarkerDurationSec = GetHitmarkerDuration(kind);
            HitmarkerRemainingSec = _activeHitmarkerDurationSec;
            HitmarkerScale = EvaluateHitmarkerScale(kind, 0f);

            float hitTrauma = GetHitmarkerTrauma(kind);
            if (hitTrauma > 0f)
            {
                AddTrauma(hitTrauma);
            }

            OnHitmarkerTriggered?.Invoke(kind);

            if (dispatchAudio)
            {
                string sfxId = ResolveHitmarkerSfxId(kind);
                float volumeScale = kind == HitmarkerKind.Headshot || kind == HitmarkerKind.Kill ? 1.0f : 0.85f;
                DispatchSfx(sfxId, volumeScale);
            }
        }

        public void TriggerDirectionalDamage(float sourceAngleDegrees, float normalizedIntensity = 1.0f, bool dispatchAudio = true)
        {
            float safeAngle = SanitizeFinite(sourceAngleDegrees, 0f);
            float clampedIntensity = Mathf.Clamp(SanitizeFinite(normalizedIntensity, 0.1f), 0.1f, 1.0f);
            float safeDuration = Mathf.Max(0.05f, damageArcDurationSec);

            var entry = new DamageArcEntry
            {
                AngleDegrees = Mathf.Repeat(safeAngle, 360f),
                Intensity = clampedIntensity,
                RemainingSeconds = safeDuration,
                TotalSeconds = safeDuration
            };

            int cap = Mathf.Clamp(maxDamageArcs, 1, 16);
            if (_damageArcs.Count >= cap)
            {
                _damageArcs.RemoveAt(0);
            }

            _damageArcs.Add(entry);
            AddTrauma(0.28f * clampedIntensity);
            _vignetteTarget01 = Mathf.Clamp(
                Mathf.Max(_vignetteTarget01, clampedIntensity * maxVignetteAlpha),
                0f,
                Mathf.Clamp01(maxVignetteAlpha));

            OnDamageArcAdded?.Invoke(entry);

            if (dispatchAudio)
            {
                DispatchSfx(SfxDamageTaken, Mathf.Clamp(clampedIntensity, 0.4f, 1.0f));
            }
        }

        public void TriggerDirectionalDamageFromWorld(
            Vector3 listenerPosition,
            Vector3 listenerForward,
            Vector3 attackerPosition,
            float normalizedIntensity = 1.0f,
            bool dispatchAudio = true)
        {
            Vector3 flatToAttacker = attackerPosition - listenerPosition;
            flatToAttacker.y = 0f;

            Vector3 flatForward = listenerForward;
            flatForward.y = 0f;

            if (flatToAttacker.sqrMagnitude < 0.0001f || flatForward.sqrMagnitude < 0.0001f)
            {
                TriggerDirectionalDamage(0f, normalizedIntensity, dispatchAudio);
                return;
            }

            float signedAngle = Vector3.SignedAngle(flatForward.normalized, flatToAttacker.normalized, Vector3.up);
            TriggerDirectionalDamage(signedAngle, normalizedIntensity, dispatchAudio);
        }

        public void TriggerFireKick(float recoilStrength = 1.0f, float fovKickDegrees = 2.5f, bool dispatchAudio = false)
        {
            _recoilElapsedSec = 0f;
            _recoilStrength = Mathf.Clamp(SanitizeFinite(recoilStrength, 0f), 0f, Mathf.Max(0.1f, maxRecoilOffset));

            _fovKickElapsedSec = 0f;
            _fovKickDegrees = Mathf.Clamp(SanitizeFinite(fovKickDegrees, 0f), 0f, Mathf.Max(0.1f, maxFovKickDegrees));

            AddTrauma(0.10f * Mathf.Clamp01(_recoilStrength));
            EvaluateCurves();

            if (dispatchAudio)
            {
                DispatchSfx(SfxWeaponFireKick, 0.8f);
            }
        }

        public void AddTrauma(float amount)
        {
            float safeAmount = SanitizeFinite(amount, 0f);
            if (safeAmount <= 0f)
            {
                return;
            }

            _trauma01 = Mathf.Clamp01(_trauma01 + safeAmount);
            UpdateShakeOffsets();
        }

        public void ResetEffects()
        {
            ActiveHitmarker = HitmarkerKind.None;
            HitmarkerRemainingSec = 0f;
            _activeHitmarkerDurationSec = 0f;
            HitmarkerScale = 0f;

            _damageArcs.Clear();

            _recoilElapsedSec = -1f;
            _recoilStrength = 0f;
            CurrentRecoilOffset = 0f;

            _fovKickElapsedSec = -1f;
            _fovKickDegrees = 0f;
            CurrentFovOffsetDegrees = 0f;

            _trauma01 = 0f;
            _shakePhaseSec = 0f;
            CurrentShakePitchDegrees = 0f;
            CurrentShakeYawDegrees = 0f;
            CurrentShakeRollDegrees = 0f;

            _vignetteTarget01 = 0f;
            DamageVignetteAlpha01 = 0f;
        }

        public void PlayUiClickSfx()
        {
            DispatchSfx(SfxUiClick, 0.65f);
        }

        public void Tick(float deltaTime)
        {
            float dt = Mathf.Clamp(SanitizeFinite(deltaTime, 0f), 0f, 1.0f);

            if (HitmarkerRemainingSec > 0f)
            {
                HitmarkerRemainingSec = Mathf.Max(0f, HitmarkerRemainingSec - dt);
                if (HitmarkerRemainingSec <= ZeroEpsilon)
                {
                    HitmarkerRemainingSec = 0f;
                    ActiveHitmarker = HitmarkerKind.None;
                    _activeHitmarkerDurationSec = 0f;
                    HitmarkerScale = 0f;
                }
                else
                {
                    float progress01 = 1f - HitmarkerAlpha01;
                    HitmarkerScale = EvaluateHitmarkerScale(ActiveHitmarker, progress01);
                }
            }
            else
            {
                HitmarkerScale = 0f;
            }

            for (int i = _damageArcs.Count - 1; i >= 0; i--)
            {
                DamageArcEntry arc = _damageArcs[i];
                arc.RemainingSeconds -= dt;
                if (arc.RemainingSeconds <= 0f)
                {
                    _damageArcs.RemoveAt(i);
                }
                else
                {
                    _damageArcs[i] = arc;
                }
            }

            if (_recoilElapsedSec >= 0f)
            {
                _recoilElapsedSec += dt;
                float maxTime = GetCurveEndTime(recoilKickCurve);
                if (_recoilElapsedSec >= maxTime)
                {
                    _recoilElapsedSec = -1f;
                    CurrentRecoilOffset = 0f;
                }
            }

            if (_fovKickElapsedSec >= 0f)
            {
                _fovKickElapsedSec += dt;
                float maxTime = GetCurveEndTime(fovKickCurve);
                if (_fovKickElapsedSec >= maxTime)
                {
                    _fovKickElapsedSec = -1f;
                    CurrentFovOffsetDegrees = 0f;
                }
            }

            if (_trauma01 > 0f)
            {
                _trauma01 = Mathf.Max(0f, _trauma01 - Mathf.Max(0.1f, traumaDecayPerSec) * dt);
                if (_trauma01 <= ZeroEpsilon)
                {
                    _trauma01 = 0f;
                    _shakePhaseSec = 0f;
                }
                else
                {
                    _shakePhaseSec += dt * Mathf.Max(1f, shakeFrequencyHz);
                }
            }

            UpdateShakeOffsets();
            UpdateDamageVignette(dt);
            EvaluateCurves();
        }

        public float GetHitmarkerDuration(HitmarkerKind kind)
        {
            switch (kind)
            {
                case HitmarkerKind.Headshot:
                    return Mathf.Max(0.05f, headshotDurationSec);
                case HitmarkerKind.ArmorBreak:
                    return Mathf.Max(0.05f, armorBreakDurationSec);
                case HitmarkerKind.Kill:
                    return Mathf.Max(0.05f, killDurationSec);
                case HitmarkerKind.Normal:
                    return Mathf.Max(0.05f, hitmarkerDurationSec);
                default:
                    return 0f;
            }
        }

        public float EvaluateHitmarkerScale(HitmarkerKind kind, float normalizedProgress01)
        {
            float t = Mathf.Clamp01(SanitizeFinite(normalizedProgress01, 0f));
            AnimationCurve curve;
            switch (kind)
            {
                case HitmarkerKind.Headshot:
                    curve = headshotHitmarkerCurve;
                    break;
                case HitmarkerKind.ArmorBreak:
                    curve = armorBreakHitmarkerCurve;
                    break;
                case HitmarkerKind.Kill:
                    curve = killHitmarkerCurve;
                    break;
                case HitmarkerKind.Normal:
                    curve = normalHitmarkerCurve;
                    break;
                default:
                    return 0f;
            }

            if (curve == null || curve.length == 0)
            {
                return 0f;
            }

            return Mathf.Max(0f, SanitizeFinite(curve.Evaluate(t), 0f));
        }

        public static float GetHitmarkerTrauma(HitmarkerKind kind)
        {
            switch (kind)
            {
                case HitmarkerKind.Headshot:
                    return 0.22f;
                case HitmarkerKind.ArmorBreak:
                    return 0.16f;
                case HitmarkerKind.Kill:
                    return 0.32f;
                case HitmarkerKind.Normal:
                    return 0.06f;
                default:
                    return 0f;
            }
        }

        public static string ResolveHitmarkerSfxId(HitmarkerKind kind)
        {
            switch (kind)
            {
                case HitmarkerKind.Headshot:
                    return SfxHitmarkerHeadshot;
                case HitmarkerKind.ArmorBreak:
                    return SfxHitmarkerArmorBreak;
                case HitmarkerKind.Kill:
                    return SfxHitmarkerKill;
                case HitmarkerKind.Normal:
                default:
                    return SfxHitmarkerNormal;
            }
        }

        private void EvaluateCurves()
        {
            float rawRecoil = _recoilElapsedSec >= 0f && recoilKickCurve != null
                ? recoilKickCurve.Evaluate(_recoilElapsedSec) * _recoilStrength
                : 0f;
            CurrentRecoilOffset = Mathf.Clamp(SanitizeFinite(rawRecoil, 0f), 0f, Mathf.Max(0.1f, maxRecoilOffset));

            float rawFov = _fovKickElapsedSec >= 0f && fovKickCurve != null
                ? fovKickCurve.Evaluate(_fovKickElapsedSec) * _fovKickDegrees
                : 0f;
            CurrentFovOffsetDegrees = Mathf.Clamp(SanitizeFinite(rawFov, 0f), 0f, Mathf.Max(0.1f, maxFovKickDegrees));
        }

        private void UpdateShakeOffsets()
        {
            if (_trauma01 <= 0f)
            {
                CurrentShakePitchDegrees = 0f;
                CurrentShakeYawDegrees = 0f;
                CurrentShakeRollDegrees = 0f;
                return;
            }

            float intensity = _trauma01 * _trauma01;
            float pitchWave = Mathf.Sin(_shakePhaseSec * 1.13f + 0.7f);
            float yawWave = Mathf.Cos(_shakePhaseSec * 0.97f + 1.9f);
            float rollWave = Mathf.Sin(_shakePhaseSec * 1.41f + 2.8f);

            CurrentShakePitchDegrees = Mathf.Clamp(
                SanitizeFinite(pitchWave * maxShakePitchDegrees * intensity, 0f),
                -maxShakePitchDegrees,
                maxShakePitchDegrees);
            CurrentShakeYawDegrees = Mathf.Clamp(
                SanitizeFinite(yawWave * maxShakeYawDegrees * intensity, 0f),
                -maxShakeYawDegrees,
                maxShakeYawDegrees);
            CurrentShakeRollDegrees = Mathf.Clamp(
                SanitizeFinite(rollWave * maxShakeRollDegrees * intensity, 0f),
                -maxShakeRollDegrees,
                maxShakeRollDegrees);
        }

        private void UpdateDamageVignette(float dt)
        {
            if (_vignetteTarget01 > 0f)
            {
                _vignetteTarget01 = Mathf.Max(0f, _vignetteTarget01 - Mathf.Max(0.2f, vignetteDecaySpeed) * dt);
                if (_vignetteTarget01 <= ZeroEpsilon)
                {
                    _vignetteTarget01 = 0f;
                }
            }

            float speed = _vignetteTarget01 > DamageVignetteAlpha01
                ? Mathf.Max(0.5f, vignetteAttackSpeed)
                : Mathf.Max(0.2f, vignetteDecaySpeed);

            DamageVignetteAlpha01 = Mathf.Clamp01(
                SanitizeFinite(Mathf.MoveTowards(DamageVignetteAlpha01, _vignetteTarget01, speed * dt), 0f));

            if (DamageVignetteAlpha01 <= ZeroEpsilon && _vignetteTarget01 <= 0f)
            {
                DamageVignetteAlpha01 = 0f;
            }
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
