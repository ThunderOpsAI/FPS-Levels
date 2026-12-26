using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using InputTouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace VanguardBreach.View.Integration
{
    public sealed class ArenaTouchControls : MonoBehaviour
    {
        [SerializeField] private Rect leftZone = new Rect(0f, 0f, 0.48f, 0.75f);
        [SerializeField] private Rect rightZone = new Rect(0.52f, 0f, 0.48f, 0.75f);

        private ArenaFirstPersonController _controller;
        private int _moveTouchId = -1;
        private int _lookTouchId = -1;
        private Vector2 _moveOrigin;
        private Vector2 _lookOrigin;
        private Vector2 _lookDelta;

        private bool _meleePressed;
        private bool _grenadePressed;
        private bool _tacticalPressed;
        private bool _jumpPressed;
        private bool _jetpackHeld;
        private bool _adsHeld;
        private bool _grapplePressed;
        private bool _blinkPressed;
        private bool _interactPressed;

        public Vector2 MoveInput { get; private set; }
        public bool IsJetpackHeld => _jetpackHeld;
        public bool IsAdsHeld => _adsHeld;

        public void SetAdsHeldForTest(bool held)
        {
            _adsHeld = held;
        }

        private void Awake()
        {
            _controller = GetComponent<ArenaFirstPersonController>();
        }

        private void Update()
        {
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                ProcessTouches(touchscreen);
            }
        }

        private void ProcessTouches(Touchscreen touchscreen)
        {
            MoveInput = Vector2.zero;
            float screenWidth = Mathf.Max(1f, Screen.width);
            float screenHeight = Mathf.Max(1f, Screen.height);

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
                    _lookDelta = position - _lookOrigin;
                    _lookOrigin = position;
                    if (phase == InputTouchPhase.Ended || phase == InputTouchPhase.Canceled)
                    {
                        _lookTouchId = -1;
                        _lookDelta = Vector2.zero;
                    }
                }
            }

            if (_controller != null && _lookDelta.sqrMagnitude > 0f)
            {
                _controller.ApplyTouchLook(_lookDelta * 0.18f);
                _lookDelta = Vector2.zero;
            }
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
                    Vector2 position = touch.position.ReadValue();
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
            if (Touchscreen.current == null && Application.platform != RuntimePlatform.Android)
            {
                return;
            }

            float w = 96f;
            float h = 44f;
            float rightX = Screen.width - w - 16f;
            float row1Y = Screen.height - 170f;
            float row2Y = row1Y - (h + 10f);

            // Combat actions (bottom row)
            if (GUI.Button(new Rect(rightX, row1Y, w, h), "MELEE"))
            {
                _meleePressed = true;
            }
            if (GUI.Button(new Rect(rightX - (w + 10f), row1Y, w, h), "GRENADE"))
            {
                _grenadePressed = true;
            }
            if (GUI.Button(new Rect(rightX - 2f * (w + 10f), row1Y, w, h), "TACTICAL"))
            {
                _tacticalPressed = true;
            }
            _adsHeld = GUI.RepeatButton(new Rect(rightX - 3f * (w + 10f), row1Y, w, h), "ADS");

            // Traversal actions (upper row)
            bool prevJetHeld = _jetpackHeld;
            _jetpackHeld = GUI.RepeatButton(new Rect(rightX, row2Y, w, h), "JUMP/JET");
            if (_jetpackHeld && !prevJetHeld)
            {
                _jumpPressed = true;
            }

            if (GUI.Button(new Rect(rightX - (w + 10f), row2Y, w, h), "TETHER DRONE"))
            {
                _grapplePressed = true;
            }
            if (GUI.Button(new Rect(rightX - 2f * (w + 10f), row2Y, w, h), "VECTOR DASH"))
            {
                _blinkPressed = true;
            }
            if (GUI.Button(new Rect(rightX - 3f * (w + 10f), row2Y, w, h), "USE"))
            {
                _interactPressed = true;
            }
        }
    }
}
