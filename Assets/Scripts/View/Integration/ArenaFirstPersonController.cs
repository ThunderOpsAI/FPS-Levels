using UnityEngine;
using UnityEngine.InputSystem;

namespace VanguardBreach.View.Integration
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ArenaFirstPersonController : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 5.2f;
        [SerializeField] private float sprintSpeed = 7.5f;
        [SerializeField] private float mouseSensitivity = 2.0f;
        [SerializeField] private float jumpSpeed = 6f;
        [SerializeField] private float gravity = 19f;

        private CharacterController _characterController;
        private Camera _camera;
        private Animator _bodyAnimator;
        private ArenaTouchControls _touchControls;
        private float _cameraPitch;
        private Vector3 _verticalVelocity;

        public Camera ViewCamera => _camera;

        public void ApplyTouchLook(Vector2 delta)
        {
            transform.Rotate(0f, delta.x * mouseSensitivity * 0.12f, 0f);
            _cameraPitch = Mathf.Clamp(_cameraPitch - delta.y * mouseSensitivity * 0.12f, -82f, 82f);
            _camera.transform.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
        }

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _touchControls = gameObject.AddComponent<ArenaTouchControls>();
            _characterController.height = 1.8f;
            _characterController.radius = 0.34f;
            _characterController.center = new Vector3(0f, 0.9f, 0f);

            var cameraGo = new GameObject("ArenaPlayerCamera");
            cameraGo.transform.SetParent(transform, false);
            cameraGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            _camera = cameraGo.AddComponent<Camera>();
            _camera.fieldOfView = 72f;
            _camera.nearClipPlane = 0.05f;
            cameraGo.tag = "MainCamera";
            cameraGo.AddComponent<AudioListener>();
        }

        private void OnEnable()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            UpdateLook();
            UpdateMove();

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if ((mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked)
                || (_touchControls != null && _touchControls.TryConsumeFire()))
            {
                TryShoot();
            }
        }

        private void UpdateLook()
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                return;
            }

            Vector2 pointerDelta = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
            float yaw = pointerDelta.x * mouseSensitivity * 0.02f;
            float pitch = pointerDelta.y * mouseSensitivity * 0.02f;

            transform.Rotate(0f, yaw, 0f);
            _cameraPitch = Mathf.Clamp(_cameraPitch - pitch, -82f, 82f);
            _camera.transform.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
        }

        private void UpdateMove()
        {
            Keyboard keyboard = Keyboard.current;
            float horizontal = keyboard == null ? 0f : (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
            float vertical = keyboard == null ? 0f : (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);

            if (_touchControls != null)
            {
                horizontal += _touchControls.MoveInput.x;
                vertical += _touchControls.MoveInput.y;
            }

            Vector3 planar = (transform.right * horizontal + transform.forward * vertical).normalized;

            if (_bodyAnimator == null)
            {
                _bodyAnimator = GetComponentInChildren<Animator>();
            }
            if (_bodyAnimator != null)
            {
                _bodyAnimator.SetFloat("Speed", new Vector2(horizontal, vertical).magnitude);
            }

            float speed = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed) ? sprintSpeed : moveSpeed;
            Vector3 motion = planar * speed;

            if (_characterController.isGrounded)
            {
                _verticalVelocity.y = -1f;
                if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame))
                {
                    _verticalVelocity.y = jumpSpeed;
                }
            }
            else
            {
                _verticalVelocity.y -= gravity * Time.deltaTime;
            }

            motion.y = _verticalVelocity.y;
            _characterController.Move(motion * Time.deltaTime);
        }

        private void TryShoot()
        {
            Ray ray = _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, 120f))
            {
                var damageable = hit.collider.GetComponentInParent<BotCombatant>();
                if (damageable != null)
                {
                    damageable.ApplyDamage(34f, true);
                }

                if (hit.collider.GetComponentInParent<ArenaRuntimeBootstrap>() == null)
                {
                    var impact = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    impact.name = "ShotImpact";
                    impact.transform.position = hit.point;
                    impact.transform.localScale = Vector3.one * 0.08f;
                    Destroy(impact, 0.08f);
                }
            }
        }
    }
}
