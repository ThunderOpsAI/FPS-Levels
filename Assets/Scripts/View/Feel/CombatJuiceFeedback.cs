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
        [SerializeField] private float damageArcDurationSec = 0.85f;

        [SerializeField] private bool autoTickInUpdate = true;

        [Header("Recoil & FOV Kick Curves")]
        [SerializeField] private AnimationCurve recoilKickCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.04f, 1.00f),
            new Keyframe(0.18f, 0.00f));

        [SerializeField] private AnimationCurve fovKickCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.05f, 1.00f),
            new Keyframe(0.22f, 0.00f));

        private readonly List<DamageArcEntry> _damageArcs = new List<DamageArcEntry>(8);

        private float _recoilElapsedSec = -1f;
        private float _recoilStrength;
        private float _fovKickElapsedSec = -1f;
        private float _fovKickDegrees;

        public HitmarkerKind ActiveHitmarker { get; private set; }
        public float HitmarkerRemainingSec { get; private set; }
        public float HitmarkerAlpha01 =>
            hitmarkerDurationSec <= 0f ? 0f : Mathf.Clamp01(HitmarkerRemainingSec / hitmarkerDurationSec);

        public float CurrentRecoilOffset { get; private set; }
        public float CurrentFovOffsetDegrees { get; private set; }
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
            HitmarkerRemainingSec = hitmarkerDurationSec;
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
            var entry = new DamageArcEntry
            {
                AngleDegrees = Mathf.Repeat(sourceAngleDegrees, 360f),
                Intensity = Mathf.Clamp(normalizedIntensity, 0.1f, 1.0f),
                RemainingSeconds = damageArcDurationSec,
                TotalSeconds = damageArcDurationSec
            };

            _damageArcs.Add(entry);
            OnDamageArcAdded?.Invoke(entry);

            if (dispatchAudio)
            {
                DispatchSfx(SfxDamageTaken, Mathf.Clamp(normalizedIntensity, 0.4f, 1.0f));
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
            _recoilStrength = Mathf.Max(0f, recoilStrength);

            _fovKickElapsedSec = 0f;
            _fovKickDegrees = Mathf.Max(0f, fovKickDegrees);

            EvaluateCurves();

            if (dispatchAudio)
            {
                DispatchSfx(SfxWeaponFireKick, 0.8f);
            }
        }

        public void PlayUiClickSfx()
        {
            DispatchSfx(SfxUiClick, 0.65f);
        }

        public void Tick(float deltaTime)
        {
            float dt = Mathf.Max(0f, deltaTime);

            if (HitmarkerRemainingSec > 0f)
            {
                HitmarkerRemainingSec = Mathf.Max(0f, HitmarkerRemainingSec - dt);
                if (HitmarkerRemainingSec <= 0f)
                {
                    ActiveHitmarker = HitmarkerKind.None;
                }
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

            EvaluateCurves();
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
            CurrentRecoilOffset = _recoilElapsedSec >= 0f
                ? recoilKickCurve.Evaluate(_recoilElapsedSec) * _recoilStrength
                : 0f;

            CurrentFovOffsetDegrees = _fovKickElapsedSec >= 0f
                ? fovKickCurve.Evaluate(_fovKickElapsedSec) * _fovKickDegrees
                : 0f;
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
