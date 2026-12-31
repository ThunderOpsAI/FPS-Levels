using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using InputTouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace VanguardBreach.View.Integration
{
    public sealed class ArenaTouchControls : MonoBehaviour
    {
        public const float MaxTouchLookDeltaPx = 120f;

        [SerializeField] private Rect leftZone = new Rect(0f, 0f, 0.48f, 0.75f);
        [SerializeField] private Rect rightZone = new Rect(0.52f, 0f, 0.48f, 0.75f);

        private static int s_lastInteractFrame = -1;

        private ArenaFirstPersonController _controller;
        private int _moveTouchId = -1;
        private int _lookTouchId = -1;
        private Vector2 _moveOrigin;
        private Vector2 _lookOrigin;
        private Vector2 _lookDelta;
        private Rect _guiButtonsBoundsGuiSpace;

        private bool _meleePressed;
        private bool _grenadePressed;
        private bool _tacticalPressed;
        private bool _jumpPressed;
        private bool _jetpackHeld;
        private bool _adsHeld;
        private bool _grapplePressed;
        private bool _blinkPressed;
        private bool _interactPressed;

        public static bool IsTouchMobileActive => Application.isMobilePlatform || Touchscreen.current != null;
        public static bool WasInteractTriggeredThisFrame => s_lastInteractFrame == Time.frameCount;

        public Vector2 MoveInput { get; private set; }
        public bool IsJetpackHeld => _jetpackHeld;
        public bool IsAdsHeld => _adsHeld;
        public bool HasActiveTouch => _moveTouchId >= 0 || _lookTouchId >= 0;

        public static void NotifyInteractFromUi()
        {
            s_lastInteractFrame = Time.frameCount;
        }

        public void TriggerInteract()
        {
            _interactPressed = true;
            s_lastInteractFrame = Time.frameCount;
        }

        public void SetAdsHeldForTest(bool held)
        {
            _adsHeld = held;
        }

        public void ResetTouches()
        {
            _moveTouchId = -1;
            _lookTouchId = -1;
            MoveInput = Vector2.zero;
            _lookDelta = Vector2.zero;
        }

        private void Awake()
        {
            _controller = GetComponent<ArenaFirstPersonController>();
        }

        private void OnDisable()
        {
            ResetTouches();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ResetTouches();
            }
        }

        private void Update()
        {
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                ProcessTouches(touchscreen);
            }
            else if (HasActiveTouch)
            {
                ResetTouches();
            }
        }

        private void ProcessTouches(Touchscreen touchscreen)
        {
            MoveInput = Vector2.zero;
            _lookDelta = Vector2.zero;
            float screenWidth = Mathf.Max(1f, Screen.width);
            float screenHeight = Mathf.Max(1f, Screen.height);
            bool sawMoveTouch = false;
            bool sawLookTouch = false;

            var touches = touchscreen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                TouchControl touch = touches[i];
                InputTouchPhase phase = touch.phase.ReadValue();
                if (phase == InputTouchPhase.None)
                {
                    continue;
                }

                int fingerId = touch.touchId.ReadValue();
                Vector2 position = touch.position.ReadValue();
                Vector2 normalized = new Vector2(position.x / screenWidth, position.y / screenHeight);

                if (phase == InputTouchPhase.Began)
                {
                    if (IsTouchOverUiOrActionButtons(fingerId, position))
                    {
                        continue;
                    }

                    if (leftZone.Contains(normalized) && _moveTouchId < 0)
                    {
                        _moveTouchId = fingerId;
                        _moveOrigin = position;
                    }
                    else if (rightZone.Contains(normalized) && _lookTouchId < 0)
                    {
                        _lookTouchId = fingerId;
                        _lookOrigin = position;
                    }
                }

                if (fingerId == _moveTouchId)
                {
                    sawMoveTouch = true;
                    Vector2 delta = position - _moveOrigin;
                    MoveInput = Vector2.ClampMagnitude(delta / 120f, 1f);
                    if (phase == InputTouchPhase.Ended || phase == InputTouchPhase.Canceled)
                    {
                        _moveTouchId = -1;
                        MoveInput = Vector2.zero;
                    }
                }

                if (fingerId == _lookTouchId)
                {
                    sawLookTouch = true;
                    if (phase == InputTouchPhase.Moved)
                    {
                        Vector2 rawDelta = position - _lookOrigin;
                        _lookDelta += Vector2.ClampMagnitude(rawDelta, MaxTouchLookDeltaPx);
                    }
                    _lookOrigin = position;
                    if (phase == InputTouchPhase.Ended || phase == InputTouchPhase.Canceled)
                    {
                        _lookTouchId = -1;
                        _lookDelta = Vector2.zero;
                    }
                }
            }

            // Guard against missed Ended/Canceled frames (scene loads, overlays, WebGL focus loss).
            if (_moveTouchId >= 0 && !sawMoveTouch)
            {
                _moveTouchId = -1;
                MoveInput = Vector2.zero;
            }
            if (_lookTouchId >= 0 && !sawLookTouch)
            {
                _lookTouchId = -1;
                _lookDelta = Vector2.zero;
            }

            if (_controller != null && _lookDelta.sqrMagnitude > 0f)
            {
                _controller.ApplyTouchLook(_lookDelta * 0.18f);
                _lookDelta = Vector2.zero;
            }
        }

        private bool IsTouchOverUiOrActionButtons(int fingerId, Vector2 screenPos)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem != null && eventSystem.IsPointerOverGameObject(fingerId))
            {
                return true;
            }

            if (_guiButtonsBoundsGuiSpace.width > 0f && _guiButtonsBoundsGuiSpace.height > 0f)
            {
                Vector2 guiPos = new Vector2(screenPos.x, Screen.height - screenPos.y);
                if (_guiButtonsBoundsGuiSpace.Contains(guiPos))
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryConsumeFire()
        {
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null)
            {
                return false;
            }

            float screenWidth = Mathf.Max(1f, Screen.width);
            float screenHeight = Mathf.Max(1f, Screen.height);
            var touches = touchscreen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                TouchControl touch = touches[i];
                if (touch.phase.ReadValue() == InputTouchPhase.Began)
                {
                    int fingerId = touch.touchId.ReadValue();
                    Vector2 position = touch.position.ReadValue();
                    if (IsTouchOverUiOrActionButtons(fingerId, position))
                    {
                        continue;
                    }

                    Vector2 normalized = new Vector2(position.x / screenWidth, position.y / screenHeight);
                    if (rightZone.Contains(normalized))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public bool TryConsumeMelee() => ConsumeFlag(ref _meleePressed);
        public bool TryConsumeGrenade() => ConsumeFlag(ref _grenadePressed);
        public bool TryConsumeTactical() => ConsumeFlag(ref _tacticalPressed);
        public bool TryConsumeJump() => ConsumeFlag(ref _jumpPressed);
        public bool TryConsumeGrapple() => ConsumeFlag(ref _grapplePressed);
        public bool TryConsumeBlink() => ConsumeFlag(ref _blinkPressed);
        public bool TryConsumeInteract() => ConsumeFlag(ref _interactPressed);

        private static bool ConsumeFlag(ref bool flag)
        {
            if (!flag)
            {
                return false;
            }
            flag = false;
            return true;
        }

        private void OnGUI()
        {
            if (!IsTouchMobileActive)
            {
                _guiButtonsBoundsGuiSpace = Rect.zero;
                return;
            }

            float scale = Mathf.Clamp(Screen.height / 720f, 0.85f, 2.2f);
            float w = 104f * scale;
            float h = 50f * scale;
            float gap = 10f * scale;
            float margin = 16f * scale;

            float rightX = Screen.width - w - margin;
            float row1Y = Screen.height - 170f * scale;
            float row2Y = row1Y - (h + gap);

            float minX = rightX - 3f * (w + gap);
            _guiButtonsBoundsGuiSpace = new Rect(
                minX - gap,
                row2Y - gap,
                (Screen.width - margin) - minX + gap * 2f,
                (row1Y + h) - row2Y + gap * 2f);

            // Combat actions (bottom row)
            if (GUI.Button(new Rect(rightX, row1Y, w, h), "MELEE"))
            {
                _meleePressed = true;
            }
            if (GUI.Button(new Rect(rightX - (w + gap), row1Y, w, h), "GRENADE"))
            {
                _grenadePressed = true;
            }
            if (GUI.Button(new Rect(rightX - 2f * (w + gap), row1Y, w, h), "TACTICAL"))
            {
                _tacticalPressed = true;
            }
            _adsHeld = GUI.RepeatButton(new Rect(rightX - 3f * (w + gap), row1Y, w, h), "ADS");

            // Traversal actions (upper row)
            bool prevJetHeld = _jetpackHeld;
            _jetpackHeld = GUI.RepeatButton(new Rect(rightX, row2Y, w, h), "JUMP/JET");
            if (_jetpackHeld && !prevJetHeld)
            {
                _jumpPressed = true;
            }

            if (GUI.Button(new Rect(rightX - (w + gap), row2Y, w, h), "TETHER"))
            {
                _grapplePressed = true;
            }
            if (GUI.Button(new Rect(rightX - 2f * (w + gap), row2Y, w, h), "DASH"))
            {
                _blinkPressed = true;
            }
            if (GUI.Button(new Rect(rightX - 3f * (w + gap), row2Y, w, h), "USE / OPEN"))
            {
                TriggerInteract();
            }
        }
    }
}
