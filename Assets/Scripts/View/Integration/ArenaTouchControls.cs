using UnityEngine;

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

        public Vector2 MoveInput { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<ArenaFirstPersonController>();
        }

        private void Update()
        {
            if (Application.isMobilePlatform || Input.touchCount > 0)
            {
                ProcessTouches();
            }
        }

        private void ProcessTouches()
        {
            MoveInput = Vector2.zero;

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                Vector2 normalized = new Vector2(touch.position.x / Screen.width, touch.position.y / Screen.height);

                if (touch.phase == TouchPhase.Began)
                {
                    if (leftZone.Contains(normalized) && _moveTouchId < 0)
                    {
                        _moveTouchId = touch.fingerId;
                        _moveOrigin = touch.position;
                    }
                    else if (rightZone.Contains(normalized) && _lookTouchId < 0)
                    {
                        _lookTouchId = touch.fingerId;
                        _lookOrigin = touch.position;
                    }
                }

                if (touch.fingerId == _moveTouchId)
                {
                    Vector2 delta = touch.position - _moveOrigin;
                    MoveInput = Vector2.ClampMagnitude(delta / 120f, 1f);
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        _moveTouchId = -1;
                        MoveInput = Vector2.zero;
                    }
                }

                if (touch.fingerId == _lookTouchId)
                {
                    _lookDelta = touch.position - _lookOrigin;
                    _lookOrigin = touch.position;
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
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
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began)
                {
                    Vector2 normalized = new Vector2(touch.position.x / Screen.width, touch.position.y / Screen.height);
                    if (rightZone.Contains(normalized))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
