using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using InputTouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace VanguardBreach.View.Feel
{
    /// <summary>
    /// Dual-thumb Android Landscape touch processor built exclusively on UnityEngine.InputSystem.
    /// Left zone drives a floating virtual MoveStick with >85% radius sprint lock.
    /// Right zone drives swipe-look rotation with configurable sensitivity and aim-assist friction.
    /// </summary>
    public sealed class TouchInputBridge : MonoBehaviour
    {
        public const float DefaultSprintLockThreshold = 0.85f;
        public const float DefaultMoveDeadzone = 0.12f;
        public const float DefaultStickRadiusPx = 120f;
        public const float DefaultLeftZoneMaxNormalizedX = 0.50f;
        public const float DefaultAimAssistFriction = 0.45f;

        [Header("Zones & Ergonomics")]
        [Range(0.25f, 0.65f)]
        [SerializeField] private float leftZoneMaxNormalizedX = DefaultLeftZoneMaxNormalizedX;

        [Min(32f)]
        [SerializeField] private float moveStickRadiusPx = DefaultStickRadiusPx;

        [Range(0.0f, 0.4f)]
        [SerializeField] private float moveDeadzone = DefaultMoveDeadzone;

        [Range(0.5f, 0.99f)]
        [SerializeField] private float sprintRadiusThreshold = DefaultSprintLockThreshold;

        [SerializeField] private bool floatingMoveStick = true;

        [Header("Look & Aim Assist")]
        [Range(0.1f, 5.0f)]
        [SerializeField] private float horizontalSensitivity = 1.15f;

        [Range(0.1f, 5.0f)]
        [SerializeField] private float verticalSensitivity = 1.00f;

        [SerializeField] private bool invertY;

        [Range(0.1f, 1.0f)]
        [SerializeField] private float aimAssistFrictionMultiplier = DefaultAimAssistFriction;

        [Range(0.0f, 1.0f)]
        [SerializeField] private float aimAssistStrength = 0.65f;

        private int _moveTouchId = -1;
        private Vector2 _moveOriginScreenPos;
        private Vector2 _moveCurrentScreenPos;

        private int _aimTouchId = -1;
        private Vector2 _lastAimScreenPos;

        private bool _aimAssistTargetActive;
        private Func<bool> _aimAssistTargetHook;

        private bool _virtualFireHeld;
        private bool _virtualAdsHeld;
        private bool _virtualJumpQueued;
        private bool _virtualCrouchHeld;
        private bool _virtualReloadQueued;
        private bool _virtualAbilityQueued;
        private bool _virtualWeaponSwapQueued;

        public Vector2 MoveInput { get; private set; }
        public bool IsSprinting { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool HasActiveMoveTouch => _moveTouchId != -1;
        public bool HasActiveAimTouch => _aimTouchId != -1;
        public Vector2 MoveOriginScreenPos => _moveOriginScreenPos;
        public Vector2 MoveCurrentScreenPos => _moveCurrentScreenPos;

        public float HorizontalSensitivity
        {
            get => horizontalSensitivity;
            set => horizontalSensitivity = Mathf.Clamp(value, 0.1f, 5.0f);
        }

        public float VerticalSensitivity
        {
            get => verticalSensitivity;
            set => verticalSensitivity = Mathf.Clamp(value, 0.1f, 5.0f);
        }

        public float AimAssistStrength
        {
            get => aimAssistStrength;
            set => aimAssistStrength = Mathf.Clamp01(value);
        }

        public bool InvertY
        {
            get => invertY;
            set => invertY = value;
        }

        public bool FloatingMoveStick
        {
            get => floatingMoveStick;
            set => floatingMoveStick = value;
        }

        public float SprintRadiusThreshold => sprintRadiusThreshold;
        public float MoveStickRadiusPx => moveStickRadiusPx;

        public bool VirtualFireHeld => _virtualFireHeld;
        public bool VirtualAdsHeld => _virtualAdsHeld;
        public bool VirtualCrouchHeld => _virtualCrouchHeld;

        public event Action OnVirtualReload;
        public event Action OnVirtualAbility;
        public event Action OnVirtualJump;
        public event Action OnVirtualWeaponSwap;

        /// <summary>
        /// Registers a callback queried during aim swipes to apply magnetic aim-assist friction
        /// when the reticle overlaps a hostile actor within weapon range.
        /// </summary>
        public void SetAimAssistTargetHook(Func<bool> targetHook)
        {
            _aimAssistTargetHook = targetHook;
        }

        public void SetAimAssistTargetActive(bool active)
        {
            _aimAssistTargetActive = active;
        }

        public void SetFixedMoveAnchor(Vector2 screenPosition)
        {
            _moveOriginScreenPos = screenPosition;
        }

        public void SetVirtualFireHeld(bool held) => _virtualFireHeld = held;
        public void SetVirtualAdsHeld(bool held) => _virtualAdsHeld = held;
        public void SetVirtualCrouchHeld(bool held) => _virtualCrouchHeld = held;

        public void TriggerVirtualReload()
        {
            _virtualReloadQueued = true;
            OnVirtualReload?.Invoke();
        }

        public void TriggerVirtualAbility()
        {
            _virtualAbilityQueued = true;
            OnVirtualAbility?.Invoke();
        }

        public void TriggerVirtualJump()
        {
            _virtualJumpQueued = true;
            OnVirtualJump?.Invoke();
        }

        public void TriggerVirtualWeaponSwap()
        {
            _virtualWeaponSwapQueued = true;
            OnVirtualWeaponSwap?.Invoke();
        }

        public bool ConsumeJumpTriggered()
        {
            bool triggered = _virtualJumpQueued;
            _virtualJumpQueued = false;
            return triggered;
        }

        public bool ConsumeReloadTriggered()
        {
            bool triggered = _virtualReloadQueued;
            _virtualReloadQueued = false;
            return triggered;
        }

        public bool ConsumeAbilityTriggered()
        {
            bool triggered = _virtualAbilityQueued;
            _virtualAbilityQueued = false;
            return triggered;
        }

        public bool ConsumeWeaponSwapTriggered()
        {
            bool triggered = _virtualWeaponSwapQueued;
            _virtualWeaponSwapQueued = false;
            return triggered;
        }

        public void ResetAllTouches()
        {
            _moveTouchId = -1;
            _aimTouchId = -1;
            MoveInput = Vector2.zero;
            IsSprinting = false;
            LookDelta = Vector2.zero;
        }

        private void Update()
        {
            // Clear single-frame look delta before sampling active InputSystem touches.
            LookDelta = Vector2.zero;

            var touchscreen = Touchscreen.current;
            if (touchscreen == null)
            {
                return;
            }

            float screenWidth = Mathf.Max(1f, Screen.width);
            var touches = touchscreen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                TouchControl touch = touches[i];
                InputTouchPhase phase = touch.phase.ReadValue();
                if (phase == InputTouchPhase.None)
                {
                    continue;
                }

                int touchId = touch.touchId.ReadValue();
                Vector2 position = touch.position.ReadValue();
                bool isOverUi = IsPointerOverUi(touchId);

                ProcessTouchSample(touchId, phase, position, screenWidth, isOverUi);
            }
        }

        /// <summary>
        /// Processes a single touch event deterministically. Exposed publicly for EditMode tests
        /// and custom input replay without requiring live hardware touch input.
        /// </summary>
        public void ProcessTouchSample(
            int touchId,
            InputTouchPhase phase,
            Vector2 screenPosition,
            float screenWidthPx,
            bool isOverUi)
        {
            float safeWidth = Mathf.Max(1f, screenWidthPx);

            if (phase == InputTouchPhase.Began)
            {
                if (isOverUi)
                {
                    return;
                }

                float normalizedX = screenPosition.x / safeWidth;
                if (normalizedX <= leftZoneMaxNormalizedX && _moveTouchId == -1)
                {
                    _moveTouchId = touchId;
                    if (floatingMoveStick || _moveOriginScreenPos == Vector2.zero)
                    {
                        _moveOriginScreenPos = screenPosition;
                    }
                    _moveCurrentScreenPos = screenPosition;
                    UpdateMoveStickOutput();
                }
                else if (normalizedX > leftZoneMaxNormalizedX && _aimTouchId == -1)
                {
                    _aimTouchId = touchId;
                    _lastAimScreenPos = screenPosition;
                }

                return;
            }

            if (phase == InputTouchPhase.Moved || phase == InputTouchPhase.Stationary)
            {
                if (touchId == _moveTouchId)
                {
                    _moveCurrentScreenPos = screenPosition;
                    UpdateMoveStickOutput();
                }
                else if (touchId == _aimTouchId)
                {
                    Vector2 rawDelta = screenPosition - _lastAimScreenPos;
                    _lastAimScreenPos = screenPosition;
                    LookDelta += ComputeLookDelta(rawDelta);
                }

                return;
            }

            if (phase == InputTouchPhase.Ended || phase == InputTouchPhase.Canceled)
            {
                if (touchId == _moveTouchId)
                {
                    _moveTouchId = -1;
                    _moveCurrentScreenPos = _moveOriginScreenPos;
                    MoveInput = Vector2.zero;
                    IsSprinting = false;
                }
                else if (touchId == _aimTouchId)
                {
                    _aimTouchId = -1;
                }
            }
        }

        /// <summary>
        /// Clears accumulated LookDelta at the start of a manual simulation frame in tests.
        /// </summary>
        public void BeginSimulatedFrame()
        {
            LookDelta = Vector2.zero;
        }

        private void UpdateMoveStickOutput()
        {
            Vector2 offset = _moveCurrentScreenPos - _moveOriginScreenPos;
            float radius = Mathf.Max(1f, moveStickRadiusPx);
            float rawMagnitude01 = offset.magnitude / radius;

            if (rawMagnitude01 < moveDeadzone)
            {
                MoveInput = Vector2.zero;
                IsSprinting = false;
                return;
            }

            float clampedMagnitude01 = Mathf.Clamp01(rawMagnitude01);
            Vector2 direction = offset.normalized;
            MoveInput = direction * clampedMagnitude01;
            IsSprinting = rawMagnitude01 > sprintRadiusThreshold;
        }

        private Vector2 ComputeLookDelta(Vector2 rawPixelDelta)
        {
            float friction = 1f;
            bool assistEngaged = _aimAssistTargetActive || (_aimAssistTargetHook != null && _aimAssistTargetHook());
            if (assistEngaged && aimAssistStrength > 0f)
            {
                friction = Mathf.Lerp(1f, aimAssistFrictionMultiplier, aimAssistStrength);
            }

            float yaw = rawPixelDelta.x * horizontalSensitivity * friction;
            float pitch = rawPixelDelta.y * verticalSensitivity * friction * (invertY ? -1f : 1f);
            return new Vector2(yaw, pitch);
        }

        private static bool IsPointerOverUi(int touchId)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            return eventSystem.IsPointerOverGameObject(touchId);
        }
    }
}
