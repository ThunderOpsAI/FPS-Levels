using FPS.Core.Catalog;
using FPS.Core.Models;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace VanguardBreach.View.Integration
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ArenaFirstPersonController : MonoBehaviour
    {
        public static Transform ActivePlayerTransform { get; private set; }

        [SerializeField] private float moveSpeed = 7.0f;
        [SerializeField] private float airControlFactor = 0.72f;
        [SerializeField] private float mouseSensitivity = 2.0f;
        [SerializeField] private float jumpSpeed = 6.5f;
        [SerializeField] private float gravity = 19f;

        private CharacterController _characterController;
        private Camera _camera;
        private Animator _bodyAnimator;
        private ArenaTouchControls _touchControls;
        private FirstPersonWeaponViewmodel _weaponViewmodel;
        private WeaponMuzzleVfx _muzzleVfx;
        private ArenaEquipmentRuntime _equipmentRuntime;
        private ArenaTraversalController _traversalController;
        private DefaultCatalogRegistry _catalog;

        private int _currentWeaponIndex;
        private int _currentMeleeIndex;
        private int _currentGrenadeIndex;
        private int _currentTacticalIndex;
        private float _cameraPitch;
        private Vector3 _externalVelocity;
        private float _verticalVelocity;

        private int[] _weaponAmmo;
        private float _nextShotTime;
        private float _reloadEndTime;
        private bool _isReloading;

        public Camera ViewCamera => _camera;
        public FirstPersonWeaponViewmodel WeaponViewmodel => _weaponViewmodel;

        public void ApplyTouchLook(Vector2 delta)
        {
            transform.Rotate(0f, delta.x * mouseSensitivity * 0.12f, 0f);
            _cameraPitch = Mathf.Clamp(_cameraPitch - delta.y * mouseSensitivity * 0.12f, -82f, 82f);
            _camera.transform.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
        }

        public void SetExternalVelocity(Vector3 velocity)
        {
            _externalVelocity = new Vector3(velocity.x, 0f, velocity.z);
            _verticalVelocity = velocity.y;
        }

        public void AddVerticalThrust(float deltaUpSpeed, float maxUpSpeed)
        {
            _verticalVelocity = Mathf.Min(maxUpSpeed, _verticalVelocity + deltaUpSpeed);
        }

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _touchControls = GetComponent<ArenaTouchControls>() ?? gameObject.AddComponent<ArenaTouchControls>();
            _traversalController = GetComponent<ArenaTraversalController>();
            _characterController.height = 1.8f;
            _characterController.radius = 0.34f;
            _characterController.center = new Vector3(0f, 0.9f, 0f);

            var cameraGo = new GameObject("ArenaPlayerCamera");
            cameraGo.transform.SetParent(transform, false);
            cameraGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            _camera = cameraGo.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.Skybox;
            _camera.fieldOfView = 72f;
            _camera.nearClipPlane = 0.05f;
            _camera.farClipPlane = 500f;
            _camera.depth = 0f;
            _camera.enabled = true;
            UniversalAdditionalCameraData urpCamData = _camera.GetUniversalAdditionalCameraData();
            urpCamData.renderType = CameraRenderType.Base;
            urpCamData.renderShadows = true;
            urpCamData.renderPostProcessing = true;
            cameraGo.tag = "MainCamera";
            cameraGo.AddComponent<AudioListener>();

            _weaponViewmodel = cameraGo.AddComponent<FirstPersonWeaponViewmodel>();
            _weaponViewmodel.Initialize(cameraGo.transform);
            _muzzleVfx = cameraGo.AddComponent<WeaponMuzzleVfx>();
            _equipmentRuntime = gameObject.AddComponent<ArenaEquipmentRuntime>();
            _catalog = _equipmentRuntime.Catalog;

            InitializeWeaponAmmo();

            string initialWeapon = PlayerPrefs.GetString(
                StudioBootstrap.SelectedPrimaryWeaponPrefKey,
                FirstPersonWeaponViewmodel.FirearmIds[0]);
            EquipWeaponById(initialWeapon);
        }

        private void OnEnable()
        {
            ActivePlayerTransform = transform;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            if (ActivePlayerTransform == transform)
            {
                ActivePlayerTransform = null;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (_traversalController == null)
            {
                _traversalController = GetComponent<ArenaTraversalController>();
            }

            UpdateLook();
            UpdateMove();

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            UpdateReload();
            UpdateWeaponSwitch(keyboard, mouse);
            UpdateEquipmentActions(keyboard);
            UpdateFireInput(mouse);
        }

        private void InitializeWeaponAmmo()
        {
            string[] ids = FirstPersonWeaponViewmodel.FirearmIds;
            _weaponAmmo = new int[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                _weaponAmmo[i] = _catalog != null && _catalog.TryGetWeapon(ids[i], out WeaponDefinition def)
                    ? def.ClipSize
                    : 30;
            }
        }

        private WeaponDefinition GetActiveWeaponDefinition()
        {
            string weaponId = FirstPersonWeaponViewmodel.FirearmIds[_currentWeaponIndex];
            if (_catalog != null && _catalog.TryGetWeapon(weaponId, out WeaponDefinition def))
            {
                return def;
            }
            return null;
        }

        private void UpdateReload()
        {
            if (_isReloading && Time.time >= _reloadEndTime)
            {
                _isReloading = false;
                WeaponDefinition def = GetActiveWeaponDefinition();
                _weaponAmmo[_currentWeaponIndex] = def != null ? def.ClipSize : 30;
            }
        }

        private void StartReload()
        {
            if (_isReloading)
            {
                return;
            }

            WeaponDefinition def = GetActiveWeaponDefinition();
            int maxAmmo = def != null ? def.ClipSize : 30;
            if (_weaponAmmo[_currentWeaponIndex] >= maxAmmo)
            {
                return;
            }

            float duration = def != null ? Mathf.Max(0.4f, def.ReloadDurationSec) : 1.5f;
            _isReloading = true;
            _reloadEndTime = Time.time + duration;
        }

        private void UpdateFireInput(Mouse mouse)
        {
            WeaponDefinition def = GetActiveWeaponDefinition();
            bool isAuto = def != null && def.ShootType == WeaponShootType.Automatic;
            bool mouseLocked = mouse != null && Cursor.lockState == CursorLockMode.Locked;

            bool mouseTrigger = mouseLocked && (isAuto ? mouse.leftButton.isPressed : mouse.leftButton.wasPressedThisFrame);
            bool touchTrigger = _touchControls != null && _touchControls.TryConsumeFire();

            if (mouseTrigger || touchTrigger)
            {
                TryShoot(def);
            }
        }

        private void UpdateEquipmentActions(Keyboard keyboard)
        {
            if (_equipmentRuntime == null)
            {
                return;
            }

            if (keyboard != null)
            {
                if (keyboard.digit7Key.wasPressedThisFrame)
                {
                    _currentMeleeIndex = (_currentMeleeIndex + 1) % FirstPersonWeaponViewmodel.MeleeIds.Length;
                    _weaponViewmodel?.EquipResourcePrefab("Weapons/" + FirstPersonWeaponViewmodel.MeleeIds[_currentMeleeIndex], FirstPersonWeaponViewmodel.MeleeIds[_currentMeleeIndex]);
                }
                if (keyboard.digit8Key.wasPressedThisFrame)
                {
                    _currentGrenadeIndex = (_currentGrenadeIndex + 1) % FirstPersonWeaponViewmodel.GrenadeIds.Length;
                    _weaponViewmodel?.EquipResourcePrefab("Equipment/" + FirstPersonWeaponViewmodel.GrenadeIds[_currentGrenadeIndex], FirstPersonWeaponViewmodel.GrenadeIds[_currentGrenadeIndex]);
                }
                if (keyboard.digit9Key.wasPressedThisFrame)
                {
                    _currentTacticalIndex = (_currentTacticalIndex + 1) % FirstPersonWeaponViewmodel.TacticalIds.Length;
                    _weaponViewmodel?.EquipResourcePrefab("Equipment/" + FirstPersonWeaponViewmodel.TacticalIds[_currentTacticalIndex], FirstPersonWeaponViewmodel.TacticalIds[_currentTacticalIndex]);
                }
                if (keyboard.rKey.wasPressedThisFrame)
                {
                    EquipWeaponAtIndex(_currentWeaponIndex);
                    StartReload();
                }
            }

            bool meleeTrigger = (keyboard != null && keyboard.vKey.wasPressedThisFrame)
                || (_touchControls != null && _touchControls.TryConsumeMelee());
            if (meleeTrigger)
            {
                _equipmentRuntime.TryMelee(FirstPersonWeaponViewmodel.MeleeIds[_currentMeleeIndex], _camera.transform, _weaponViewmodel);
            }

            bool grenadeTrigger = (keyboard != null && keyboard.gKey.wasPressedThisFrame)
                || (_touchControls != null && _touchControls.TryConsumeGrenade());
            if (grenadeTrigger)
            {
                _equipmentRuntime.TryThrowGrenade(FirstPersonWeaponViewmodel.GrenadeIds[_currentGrenadeIndex], _camera.transform);
            }

            bool tacticalTrigger = (keyboard != null && keyboard.eKey.wasPressedThisFrame)
                || (_touchControls != null && _touchControls.TryConsumeTactical());
            if (tacticalTrigger)
            {
                _equipmentRuntime.TryDeployTactical(FirstPersonWeaponViewmodel.TacticalIds[_currentTacticalIndex], _camera.transform);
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
            if (_traversalController != null && _traversalController.IsOverridingMovement)
            {
                return;
            }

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

            Vector3 planar = (transform.right * horizontal + transform.forward * vertical);
            if (planar.sqrMagnitude > 1f)
            {
                planar.Normalize();
            }

            if (_bodyAnimator == null)
            {
                _bodyAnimator = GetComponentInChildren<Animator>();
            }
            if (_bodyAnimator != null)
            {
                _bodyAnimator.SetFloat("Speed", new Vector2(horizontal, vertical).magnitude);
            }

            float control = _characterController.isGrounded ? 1f : airControlFactor;
            Vector3 motion = planar * (moveSpeed * control) + _externalVelocity;

            if (_characterController.isGrounded && _verticalVelocity <= 0f)
            {
                _verticalVelocity = -1f;
                _externalVelocity = Vector3.Lerp(_externalVelocity, Vector3.zero, 12f * Time.deltaTime);

                bool jumpPressed = (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                    || (_touchControls != null && _touchControls.TryConsumeJump());
                if (jumpPressed)
                {
                    _verticalVelocity = jumpSpeed;
                }
            }
            else
            {
                _verticalVelocity -= gravity * Time.deltaTime;
                _externalVelocity = Vector3.Lerp(_externalVelocity, Vector3.zero, 1.8f * Time.deltaTime);
            }

            motion.y = _verticalVelocity;
            _characterController.Move(motion * Time.deltaTime);
        }

        private void TryShoot(WeaponDefinition def)
        {
            if (_isReloading || Time.time < _nextShotTime)
            {
                return;
            }

            if (_weaponAmmo[_currentWeaponIndex] <= 0)
            {
                StartReload();
                return;
            }

            float delay = def != null ? Mathf.Max(0.05f, def.DelayBetweenShots) : 0.12f;
            float bodyDamage = def != null ? def.BaseDamageBody : 28f;
            float headDamage = def != null ? def.BaseDamageHead : 48f;
            int pellets = def != null ? Mathf.Max(1, def.BulletsPerShot) : 1;
            float spreadAngle = def != null ? def.BulletSpreadAngle : 1.2f;

            _nextShotTime = Time.time + delay;
            _weaponAmmo[_currentWeaponIndex]--;

            Vector3 primaryTarget = _camera.transform.position + _camera.transform.forward * 120f;

            for (int p = 0; p < pellets; p++)
            {
                Vector3 dir = _camera.transform.forward;
                if (spreadAngle > 0.01f)
                {
                    dir = Quaternion.Euler(
                        Random.Range(-spreadAngle, spreadAngle),
                        Random.Range(-spreadAngle, spreadAngle),
                        0f) * dir;
                }

                Ray ray = new Ray(_camera.transform.position, dir);
                RaycastHit[] hits = Physics.RaycastAll(ray, 130f, ~0, QueryTriggerInteraction.Ignore);
                if (hits != null && hits.Length > 0)
                {
                    System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                    for (int h = 0; h < hits.Length; h++)
                    {
                        RaycastHit hit = hits[h];
                        if (hit.collider == null || hit.collider.transform.root == transform.root)
                        {
                            continue;
                        }

                        if (p == 0)
                        {
                            primaryTarget = hit.point;
                        }

                        var damageable = hit.collider.GetComponentInParent<BotCombatant>();
                        if (damageable != null)
                        {
                            bool isHeadshot = hit.point.y >= damageable.transform.position.y + 1.45f;
                            damageable.ApplyDamage(isHeadshot ? headDamage : bodyDamage, true);
                            FindFirstObjectByType<ArenaMatchRuntime>()?.NotifyHitMarker(isHeadshot);
                        }

                        if (hit.collider.GetComponentInParent<ArenaRuntimeBootstrap>() == null && p == 0)
                        {
                            var impact = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                            impact.name = "ShotImpact";
                            impact.transform.position = hit.point;
                            impact.transform.localScale = Vector3.one * 0.08f;
                            if (impact.TryGetComponent(out Collider col))
                            {
                                col.enabled = false;
                            }
                            Destroy(impact, 0.08f);
                        }

                        break;
                    }
                }
            }

            if (_weaponViewmodel != null)
            {
                _weaponViewmodel.NotifyFired();
                if (_muzzleVfx != null)
                {
                    Vector3 muzzleOrigin = _weaponViewmodel.GetMuzzleWorldOrigin(_camera.transform);
                    Vector3 muzzleForward = _weaponViewmodel.GetMuzzleWorldForward(_camera.transform);
                    _muzzleVfx.PlayShot(muzzleOrigin, muzzleForward, primaryTarget, new Color(0.18f, 1.0f, 0.35f, 1f));
                }
            }

            if (_weaponAmmo[_currentWeaponIndex] <= 0)
            {
                StartReload();
            }
        }

        private void UpdateWeaponSwitch(Keyboard keyboard, Mouse mouse)
        {
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) { EquipWeaponAtIndex(0); return; }
                if (keyboard.digit2Key.wasPressedThisFrame) { EquipWeaponAtIndex(1); return; }
                if (keyboard.digit3Key.wasPressedThisFrame) { EquipWeaponAtIndex(2); return; }
                if (keyboard.digit4Key.wasPressedThisFrame) { EquipWeaponAtIndex(3); return; }
                if (keyboard.digit5Key.wasPressedThisFrame) { EquipWeaponAtIndex(4); return; }
                if (keyboard.digit6Key.wasPressedThisFrame) { EquipWeaponAtIndex(5); return; }
                if (keyboard.qKey.wasPressedThisFrame)
                {
                    EquipWeaponAtIndex((_currentWeaponIndex + 1) % FirstPersonWeaponViewmodel.FirearmIds.Length);
                    return;
                }
            }

            if (mouse != null)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (scrollY > 0.1f)
                {
                    EquipWeaponAtIndex((_currentWeaponIndex + 1) % FirstPersonWeaponViewmodel.FirearmIds.Length);
                }
                else if (scrollY < -0.1f)
                {
                    int prev = (_currentWeaponIndex - 1 + FirstPersonWeaponViewmodel.FirearmIds.Length) % FirstPersonWeaponViewmodel.FirearmIds.Length;
                    EquipWeaponAtIndex(prev);
                }
            }
        }

        private void EquipWeaponAtIndex(int index)
        {
            if (index < 0 || index >= FirstPersonWeaponViewmodel.FirearmIds.Length)
            {
                return;
            }

            _currentWeaponIndex = index;
            _isReloading = false;
            if (_weaponViewmodel != null)
            {
                _weaponViewmodel.EquipWeapon(FirstPersonWeaponViewmodel.FirearmIds[index]);
            }
        }

        private void EquipWeaponById(string weaponId)
        {
            string[] ids = FirstPersonWeaponViewmodel.FirearmIds;
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] == weaponId)
                {
                    EquipWeaponAtIndex(i);
                    return;
                }
            }

            EquipWeaponAtIndex(0);
        }

        private void OnGUI()
        {
            WeaponDefinition def = GetActiveWeaponDefinition();
            string weaponName = def != null ? def.DisplayName : FirstPersonWeaponViewmodel.FirearmIds[_currentWeaponIndex];
            int clipMax = def != null ? def.ClipSize : 30;
            string ammoLabel = _isReloading
                ? weaponName + "  |  RELOADING..."
                : weaponName + "  |  AMMO " + _weaponAmmo[_currentWeaponIndex] + "/" + clipMax;

            GUI.Box(new Rect(Screen.width - 270f, Screen.height - 46f, 252f, 28f), ammoLabel);
        }
    }
}
