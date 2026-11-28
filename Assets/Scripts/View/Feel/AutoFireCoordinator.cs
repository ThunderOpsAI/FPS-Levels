using System;
using UnityEngine;

namespace VanguardBreach.View.Feel
{
    public enum FireMode
    {
        AutoFire = 0,
        ManualFire = 1
    }

    public struct TargetAcquisitionInfo
    {
        public bool HasTarget;
        public int TargetAffiliation;
        public float DistanceMeters;
        public bool HasLineOfSight;

        public TargetAcquisitionInfo(bool hasTarget, int targetAffiliation, float distanceMeters, bool hasLineOfSight)
        {
            HasTarget = hasTarget;
            TargetAffiliation = targetAffiliation;
            DistanceMeters = distanceMeters;
            HasLineOfSight = hasLineOfSight;
        }
    }

    /// <summary>
    /// Pure C# deterministic state machine governing Auto-Fire vs Manual-Fire.
    /// Enforces the 100ms target acquisition delay, range/LOS/affiliation checks,
    /// immediate reset on target loss, and manual trigger override.
    /// </summary>
    public sealed class AutoFireStateMachine
    {
        public const float DefaultAcquireDelaySec = 0.10f;
        public const float DefaultMaxRangeMeters = 38.0f;

        public FireMode CurrentFireMode { get; private set; } = FireMode.AutoFire;
        public float AcquireDelaySec { get; private set; } = DefaultAcquireDelaySec;
        public float MaxRangeMeters { get; private set; } = DefaultMaxRangeMeters;
        public bool AutoFireAllowedForWeapon { get; private set; } = true;
        public int LocalAffiliation { get; private set; } = 0;

        public float AcquireElapsedSec { get; private set; }
        public bool IsTargetAcquired { get; private set; }
        public bool IsManualFireHeld { get; private set; }
        public bool ShouldFireAuto { get; private set; }
        public bool ShouldFire => IsManualFireHeld || ShouldFireAuto;

        public float AcquireProgress01 =>
            AcquireDelaySec <= 0f
                ? (IsTargetAcquired ? 1f : 0f)
                : Mathf.Clamp01(AcquireElapsedSec / AcquireDelaySec);

        public event Action<FireMode> OnFireModeChanged;

        public void Configure(
            FireMode fireMode,
            int localAffiliation,
            float maxRangeMeters = DefaultMaxRangeMeters,
            bool autoFireAllowedForWeapon = true,
            float acquireDelaySec = DefaultAcquireDelaySec)
        {
            SetFireMode(fireMode);
            LocalAffiliation = localAffiliation;
            MaxRangeMeters = Mathf.Max(0f, maxRangeMeters);
            AutoFireAllowedForWeapon = autoFireAllowedForWeapon;
            AcquireDelaySec = Mathf.Max(0f, acquireDelaySec);
        }

        public void SetFireMode(FireMode mode)
        {
            if (CurrentFireMode == mode)
            {
                return;
            }

            CurrentFireMode = mode;
            ResetAcquisition();
            OnFireModeChanged?.Invoke(CurrentFireMode);
        }

        public FireMode ToggleFireMode()
        {
            FireMode next = CurrentFireMode == FireMode.AutoFire ? FireMode.ManualFire : FireMode.AutoFire;
            SetFireMode(next);
            return next;
        }

        public void SetLocalAffiliation(int affiliation)
        {
            LocalAffiliation = affiliation;
        }

        public void ConfigureWeapon(float maxRangeMeters, bool autoFireAllowed, float acquireDelaySec = -1f)
        {
            MaxRangeMeters = Mathf.Max(0f, maxRangeMeters);
            AutoFireAllowedForWeapon = autoFireAllowed;
            if (acquireDelaySec >= 0f)
            {
                AcquireDelaySec = acquireDelaySec;
            }

            if (!AutoFireAllowedForWeapon)
            {
                ResetAcquisition();
            }
        }

        public void SetManualFireHeld(bool held)
        {
            IsManualFireHeld = held;
        }

        public void ResetAcquisition()
        {
            AcquireElapsedSec = 0f;
            IsTargetAcquired = false;
            ShouldFireAuto = false;
        }

        public static bool IsHostileTarget(int localAffiliation, TargetAcquisitionInfo targetInfo)
        {
            return targetInfo.HasTarget
                && targetInfo.TargetAffiliation >= 0
                && targetInfo.TargetAffiliation != localAffiliation;
        }

        public bool EvaluateTick(float deltaTime, TargetAcquisitionInfo targetInfo)
        {
            float dt = Mathf.Max(0f, deltaTime);

            bool canAutoAcquire =
                CurrentFireMode == FireMode.AutoFire
                && AutoFireAllowedForWeapon
                && IsHostileTarget(LocalAffiliation, targetInfo)
                && targetInfo.HasLineOfSight
                && targetInfo.DistanceMeters >= 0f
                && targetInfo.DistanceMeters <= MaxRangeMeters;

            if (!canAutoAcquire)
            {
                ResetAcquisition();
                return ShouldFire;
            }

            AcquireElapsedSec += dt;
            if (AcquireElapsedSec >= AcquireDelaySec)
            {
                AcquireElapsedSec = AcquireDelaySec;
                IsTargetAcquired = true;
                ShouldFireAuto = true;
            }
            else
            {
                IsTargetAcquired = false;
                ShouldFireAuto = false;
            }

            return ShouldFire;
        }
    }

    /// <summary>
    /// MonoBehaviour wrapper for <see cref="AutoFireStateMachine"/> providing inspector defaults
    /// and runtime Auto-Fire / Manual-Fire switching.
    /// </summary>
    public sealed class AutoFireCoordinator : MonoBehaviour
    {
        [SerializeField] private FireMode initialFireMode = FireMode.AutoFire;
        [SerializeField] private int localAffiliation = 0;

        [Min(0f)]
        [SerializeField] private float autoFireAcquireDelaySec = AutoFireStateMachine.DefaultAcquireDelaySec;

        [Min(0f)]
        [SerializeField] private float autoFireMaxRangeMeters = AutoFireStateMachine.DefaultMaxRangeMeters;

        [SerializeField] private bool autoFireAllowedForWeapon = true;

        private readonly AutoFireStateMachine _stateMachine = new AutoFireStateMachine();
        private bool _initialized;

        public AutoFireStateMachine StateMachine
        {
            get
            {
                EnsureInitialized();
                return _stateMachine;
            }
        }

        public FireMode CurrentFireMode => StateMachine.CurrentFireMode;
        public float AutoFireAcquireDelaySec => StateMachine.AcquireDelaySec;
        public float AutoFireMaxRangeMeters => StateMachine.MaxRangeMeters;
        public bool AutoFireAllowedForWeapon => StateMachine.AutoFireAllowedForWeapon;
        public float AcquireElapsedSec => StateMachine.AcquireElapsedSec;
        public float AcquireProgress01 => StateMachine.AcquireProgress01;
        public bool IsTargetAcquired => StateMachine.IsTargetAcquired;
        public bool ShouldFireAuto => StateMachine.ShouldFireAuto;
        public bool IsManualFireHeld => StateMachine.IsManualFireHeld;
        public bool ShouldFire => StateMachine.ShouldFire;

        public event Action<FireMode> OnFireModeChanged
        {
            add => StateMachine.OnFireModeChanged += value;
            remove => StateMachine.OnFireModeChanged -= value;
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _stateMachine.Configure(
                initialFireMode,
                localAffiliation,
                autoFireMaxRangeMeters,
                autoFireAllowedForWeapon,
                autoFireAcquireDelaySec);
        }

        public void SetFireMode(FireMode mode)
        {
            initialFireMode = mode;
            StateMachine.SetFireMode(mode);
        }

        public FireMode ToggleFireMode()
        {
            FireMode next = StateMachine.ToggleFireMode();
            initialFireMode = next;
            return next;
        }

        public void SetLocalAffiliation(int affiliation)
        {
            localAffiliation = affiliation;
            StateMachine.SetLocalAffiliation(affiliation);
        }

        public void ConfigureWeapon(float maxRangeMeters, bool autoFireAllowed, float acquireDelaySec = -1f)
        {
            autoFireMaxRangeMeters = Mathf.Max(0f, maxRangeMeters);
            autoFireAllowedForWeapon = autoFireAllowed;
            if (acquireDelaySec >= 0f)
            {
                autoFireAcquireDelaySec = acquireDelaySec;
            }

            StateMachine.ConfigureWeapon(maxRangeMeters, autoFireAllowed, acquireDelaySec);
        }

        public void SetManualFireHeld(bool held) => StateMachine.SetManualFireHeld(held);

        public bool Tick(float deltaTime, TargetAcquisitionInfo targetInfo)
        {
            return StateMachine.EvaluateTick(deltaTime, targetInfo);
        }

        public void ResetAcquisition() => StateMachine.ResetAcquisition();
    }
}
