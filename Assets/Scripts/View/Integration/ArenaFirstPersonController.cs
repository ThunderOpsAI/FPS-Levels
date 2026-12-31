using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Combat;
using FPS.Core.Match;
using FPS.Core.Meta;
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

        public const string AutoFireEnabledPrefKey = "vanguard_auto_fire_enabled";
        public const float AimAssistMaxConeDegrees = 8.0f;
        public const float AimAssistMaxRangeMeters = 45.0f;
        public const float AimAssistMagnetismStrength = 6.5f;
        public const float AutoFireAcquireDelaySec = 0.14f;
        public const float AutoFireCrosshairConeDegrees = 2.6f;

        public const float WalkSpeedMetersPerSec = 7.0f;
        public const float SprintSpeedMetersPerSec = 9.5f;
        public const float SprintForwardInputThreshold = 0.92f;

        [SerializeField] private float moveSpeed = WalkSpeedMetersPerSec;
        [SerializeField] private float sprintSpeed = SprintSpeedMetersPerSec;
        [SerializeField] private float airControlFactor = 0.72f;
        [SerializeField] private float mouseSensitivity = 2.0f;
        [SerializeField] private float jumpSpeed = 6.5f;
        [SerializeField] private float gravity = 19f;
        [SerializeField] private float baseFieldOfView = 72f;

        private CharacterController _characterController;
        private Camera _camera;
        private Animator _bodyAnimator;
        private bool _bodyHasSpeedParam;
        private ArenaTouchControls _touchControls;
        private FirstPersonWeaponViewmodel _weaponViewmodel;
        private WeaponMuzzleVfx _muzzleVfx;
        private ArenaEquipmentRuntime _equipmentRuntime;
        private ArenaTraversalController _traversalController;
        private ArenaMatchRuntime _matchRuntime;
        private DefaultCatalogRegistry _catalog;
        private PlayerProfileRecord _profile;

        private ResolvedWeaponStats _activeWeaponStats;
        private WeaponHandlingProfile _activeHandlingProfile;
        private readonly RaycastHit[] _raycastBuffer = new RaycastHit[32];

        private int _currentWeaponIndex;
        private int _currentMeleeIndex;
        private int _currentGrenadeIndex;
        private int _currentTacticalIndex;
        private float _cameraPitch;
        private Vector3 _externalVelocity;
        private float _verticalVelocity;
        private bool _isMoving;
        private bool _isSprinting;
        private bool _isAimingDownSights;
        private bool _firedThisFrame;
        private float _autoFireAcquireTimer;
        private int _slotId;

        private int[] _weaponAmmo;
        private float _nextShotTime;
        private float _reloadStartTime;
        private float _reloadEndTime;
        private bool _isReloading;
        private bool _initialized;
        private bool _pistolOnlyMode;
        private readonly Dictionary<string, IReadOnlyDictionary<AttachmentMountSlot, string>> _runtimeAttachmentsByWeapon =
            new Dictionary<string, IReadOnlyDictionary<AttachmentMountSlot, string>>();

        public const string SidearmWeaponId = "wpn_magnum_sidearm";
        public bool PistolOnlyMode => _pistolOnlyMode;
        public string ActiveWeaponId => FirstPersonWeaponViewmodel.FirearmIds != null && _currentWeaponIndex >= 0 && _currentWeaponIndex < FirstPersonWeaponViewmodel.FirearmIds.Length
            ? FirstPersonWeaponViewmodel.FirearmIds[_currentWeaponIndex]
            : string.Empty;
        public string ActiveWeaponDisplayName => _activeWeaponStats != null ? _activeWeaponStats.DisplayName : ActiveWeaponId;
        public int CurrentAmmo => (_weaponAmmo != null && _currentWeaponIndex >= 0 && _currentWeaponIndex < _weaponAmmo.Length)
            ? _weaponAmmo[_currentWeaponIndex]
            : 0;
        public int ActiveClipSize => GetActiveClipSize();
        public bool IsReloading => _isReloading;
        public float ReloadRemainingSec => _isReloading ? Mathf.Max(0f, _reloadEndTime - Time.time) : 0f;
        public float ReloadProgress
        {
            get
            {
                if (!_isReloading) return 0f;
                float duration = Mathf.Max(0.01f, _reloadEndTime - _reloadStartTime);
                return Mathf.Clamp01((Time.time - _reloadStartTime) / duration);
            }
        }
        public string EquippedMeleeId => FirstPersonWeaponViewmodel.MeleeIds != null && _currentMeleeIndex >= 0 && _currentMeleeIndex < FirstPersonWeaponViewmodel.MeleeIds.Length
            ? FirstPersonWeaponViewmodel.MeleeIds[_currentMeleeIndex]
            : string.Empty;
        public string EquippedGrenadeId => FirstPersonWeaponViewmodel.GrenadeIds != null && _currentGrenadeIndex >= 0 && _currentGrenadeIndex < FirstPersonWeaponViewmodel.GrenadeIds.Length
            ? FirstPersonWeaponViewmodel.GrenadeIds[_currentGrenadeIndex]
            : string.Empty;
        public string EquippedTacticalId => FirstPersonWeaponViewmodel.TacticalIds != null && _currentTacticalIndex >= 0 && _currentTacticalIndex < FirstPersonWeaponViewmodel.TacticalIds.Length
            ? FirstPersonWeaponViewmodel.TacticalIds[_currentTacticalIndex]
            : string.Empty;

        public Camera ViewCamera
        {
            get
            {
                EnsureInitialized();
                return _camera;
            }
        }
        public FirstPersonWeaponViewmodel WeaponViewmodel => _weaponViewmodel;
        public ResolvedWeaponStats ActiveWeaponStats => _activeWeaponStats;
        public bool IsAimingDownSights => _isAimingDownSights;
        public bool IsSprinting => _isSprinting;
        public float CurrentMoveSpeed => _isSprinting ? sprintSpeed : moveSpeed;
        public int SlotId { get => _slotId; set => _slotId = value; }
        public bool AutoFireEnabled { get; set; } = true;
        public bool AimAssistEnabled { get; set; } = true;
        public float AutoFireAcquireProgress => _autoFireAcquireTimer;

        public void SetAutoFireEnabled(bool enabled)
        {
            AutoFireEnabled = enabled;
            PlayerPrefs.SetInt(AutoFireEnabledPrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void ApplyTouchLook(Vector2 delta)
        {
            float sensScale = GetAdsSensitivityScale();
            transform.Rotate(0f, delta.x * mouseSensitivity * 0.12f * sensScale, 0f);
            _cameraPitch = Mathf.Clamp(_cameraPitch - delta.y * mouseSensitivity * 0.12f * sensScale, -82f, 82f);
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
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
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
            _camera.fieldOfView = baseFieldOfView;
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
            _profile = PlayerProfileStore.Load();
            AutoFireEnabled = PlayerPrefs.GetInt(AutoFireEnabledPrefKey, 1) != 0;

            InitializeEquipmentIndicesFromProfile();
            InitializeWeaponAmmo();

            string initialWeapon = !string.IsNullOrEmpty(_profile.EquippedPrimaryWeaponId)
                ? _profile.EquippedPrimaryWeaponId
                : PlayerPrefs.GetString(
                    StudioBootstrap.SelectedPrimaryWeaponPrefKey,
                    FirstPersonWeaponViewmodel.FirearmIds[0]);
            EquipWeaponById(initialWeapon);
        }

        private void OnEnable()
        {
            ActivePlayerTransform = transform;
            if (!Application.isMobilePlatform)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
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

            UpdateAdsState(mouse, Time.deltaTime);
            UpdateReload();
            if (!_pistolOnlyMode)
            {
                UpdateWeaponSwitch(keyboard, mouse);
                UpdateEquipmentActions(keyboard);
            }
            bool firedManual = UpdateFireInput(mouse);
            UpdateCombatAssist(Time.deltaTime, firedManual);
        }

        private void InitializeEquipmentIndicesFromProfile()
        {
            if (_profile == null)
            {
                return;
            }

            _currentMeleeIndex = FindIndexOrDefault(FirstPersonWeaponViewmodel.MeleeIds, _profile.EquippedMeleeId);
            _currentGrenadeIndex = FindIndexOrDefault(FirstPersonWeaponViewmodel.GrenadeIds, _profile.EquippedGrenadeId);
            _currentTacticalIndex = FindIndexOrDefault(FirstPersonWeaponViewmodel.TacticalIds, _profile.EquippedTacticalId);
        }

        private static int FindIndexOrDefault(string[] ids, string targetId)
        {
            if (string.IsNullOrEmpty(targetId))
            {
                return 0;
            }

            for (int i = 0; i < ids.Length; i++)
            {
                if (string.Equals(ids[i], targetId, System.StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return 0;
        }

        private void InitializeWeaponAmmo()
        {
            string[] ids = FirstPersonWeaponViewmodel.FirearmIds;
            _weaponAmmo = new int[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                ResolvedWeaponStats stats = ResolveStatsForWeaponId(ids[i]);
                _weaponAmmo[i] = stats != null ? stats.ClipSize : 30;
            }
        }

        private ResolvedWeaponStats ResolveStatsForWeaponId(string weaponId)
        {
            if (_catalog == null || !_catalog.TryGetWeapon(weaponId, out WeaponDefinition def))
            {
                return null;
            }

            if (_runtimeAttachmentsByWeapon.TryGetValue(weaponId, out IReadOnlyDictionary<AttachmentMountSlot, string> runtimeAtts)
                && runtimeAtts != null && runtimeAtts.Count > 0)
            {
                return AttachmentStatAggregator.ResolveEffectiveStats(def, runtimeAtts, _catalog);
            }

            IReadOnlyList<WeaponAttachmentMod> mods = _profile != null
                ? _profile.ResolveEquippedMods(weaponId, _catalog, requireUnlocked: true)
                : null;
            return WeaponStatResolver.Resolve(def, mods);
        }

        public void SetPistolOnlyMode(bool enabled)
        {
            EnsureInitialized();
            _pistolOnlyMode = enabled;
            if (enabled)
            {
                int sidearmIndex = FindIndexOrDefault(FirstPersonWeaponViewmodel.FirearmIds, SidearmWeaponId);
                _currentWeaponIndex = sidearmIndex;
                _isReloading = false;
                if (_weaponAmmo != null && sidearmIndex < _weaponAmmo.Length)
                {
                    ResolvedWeaponStats stats = ResolveStatsForWeaponId(SidearmWeaponId);
                    _weaponAmmo[sidearmIndex] = stats != null ? stats.ClipSize : 12;
                }
                _weaponViewmodel?.EquipWeapon(SidearmWeaponId);
                RefreshActiveWeaponStats();
            }
        }

        public void ApplyRuntimeLoadout(
            string primaryWeaponId,
            string sidearmWeaponId,
            string meleeId,
            string grenadeId,
            string tacticalId,
            IReadOnlyDictionary<AttachmentMountSlot, string> selectedAttachmentIds = null)
        {
            EnsureInitialized();
            _pistolOnlyMode = false;
            _isReloading = false;

            string chosenPrimary = string.IsNullOrEmpty(primaryWeaponId)
                ? FirstPersonWeaponViewmodel.FirearmIds[0]
                : primaryWeaponId;

            if (selectedAttachmentIds != null && selectedAttachmentIds.Count > 0)
            {
                var copy = new Dictionary<AttachmentMountSlot, string>(selectedAttachmentIds.Count);
                foreach (KeyValuePair<AttachmentMountSlot, string> kv in selectedAttachmentIds)
                {
                    if (!string.IsNullOrEmpty(kv.Value))
                    {
                        copy[kv.Key] = kv.Value;
                    }
                }
                _runtimeAttachmentsByWeapon[chosenPrimary] = copy;
            }
            else
            {
                _runtimeAttachmentsByWeapon.Remove(chosenPrimary);
            }

            if (_profile != null)
            {
                if (!string.IsNullOrEmpty(meleeId)) _profile.EquippedMeleeId = meleeId;
                if (!string.IsNullOrEmpty(grenadeId)) _profile.EquippedGrenadeId = grenadeId;
                if (!string.IsNullOrEmpty(tacticalId)) _profile.EquippedTacticalId = tacticalId;
            }

            _currentWeaponIndex = FindIndexOrDefault(FirstPersonWeaponViewmodel.FirearmIds, chosenPrimary);
            _currentMeleeIndex = FindIndexOrDefault(FirstPersonWeaponViewmodel.MeleeIds, meleeId);
            _currentGrenadeIndex = FindIndexOrDefault(FirstPersonWeaponViewmodel.GrenadeIds, grenadeId);
            _currentTacticalIndex = FindIndexOrDefault(FirstPersonWeaponViewmodel.TacticalIds, tacticalId);

            InitializeWeaponAmmo();
            _weaponViewmodel?.EquipWeapon(FirstPersonWeaponViewmodel.FirearmIds[_currentWeaponIndex]);
            RefreshActiveWeaponStats();
        }

        public void RefreshActiveWeaponStats()
        {
            string weaponId = FirstPersonWeaponViewmodel.FirearmIds[_currentWeaponIndex];
            _activeWeaponStats = ResolveStatsForWeaponId(weaponId);
            _activeHandlingProfile = _activeWeaponStats != null
                ? WeaponHandlingResolver.Resolve(_activeWeaponStats)
                : default;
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

        private int GetActiveClipSize()
        {
            if (_activeWeaponStats != null)
            {
                return _activeWeaponStats.ClipSize;
            }

            WeaponDefinition def = GetActiveWeaponDefinition();
            return def != null ? def.ClipSize : 30;
        }

        private float GetAdsSensitivityScale()
        {
            if (!_isAimingDownSights)
            {
                return 1f;
            }

            float zoomRatio = _activeWeaponStats != null ? _activeWeaponStats.AimZoomRatio : 0.78f;
            return Mathf.Clamp(zoomRatio, 0.35f, 0.85f);
        }

        public float GetCurrentDynamicSpread()
        {
            EnsureInitialized();
            if (_activeWeaponStats == null)
            {
                WeaponDefinition def = GetActiveWeaponDefinition();
                return def != null ? def.BulletSpreadAngle : 1.2f;
            }

            bool isAirborne = _characterController != null && !_characterController.isGrounded;
            return WeaponHandlingResolver.ComputeDynamicSpread(
                _activeWeaponStats,
                _activeHandlingProfile,
                _isAimingDownSights,
                isSliding: false,
                isAirborne: isAirborne,
                isMoving: _isMoving);
        }

        public void UpdateSprintState(float forwardInput, bool isAiming, bool firedThisFrame)
        {
            if (isAiming || firedThisFrame || forwardInput < SprintForwardInputThreshold)
            {
                _isSprinting = false;
                return;
            }

            _isSprinting = true;
        }

        public void StepAdsForTest(bool aiming, float deltaTime)
        {
            EnsureInitialized();
            _isAimingDownSights = aiming;
            if (_isAimingDownSights)
            {
                _isSprinting = false;
            }
            ApplyAdsFovAndViewmodel(deltaTime);
        }

        private void UpdateAdsState(Mouse mouse, float deltaTime)
        {
            bool mouseLocked = mouse != null && Cursor.lockState == CursorLockMode.Locked;
            bool desktopAds = mouseLocked && mouse.rightButton.isPressed;
            bool touchAds = _touchControls != null && _touchControls.IsAdsHeld;
            _isAimingDownSights = desktopAds || touchAds;
            if (_isAimingDownSights)
            {
                _isSprinting = false;
            }
            ApplyAdsFovAndViewmodel(deltaTime);
        }

        private void ApplyAdsFovAndViewmodel(float deltaTime)
        {
            float zoomRatio = _weaponViewmodel != null
                ? _weaponViewmodel.AdsZoomRatio
                : (_activeWeaponStats != null ? _activeWeaponStats.AimZoomRatio : 0.78f);
            float targetFov = _isAimingDownSights ? baseFieldOfView * zoomRatio : baseFieldOfView;
            if (_camera != null)
            {
                _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, targetFov, Mathf.Clamp01(14f * deltaTime));
            }

            if (_weaponViewmodel != null)
            {
                _weaponViewmodel.SetAimDownSights(_isAimingDownSights);
                UpdateScopeOverlay(_weaponViewmodel.ScopeOverlayAlpha);
            }
        }

        private GameObject _scopeOverlayRoot;
        private CanvasGroup _scopeOverlayCanvasGroup;
        private Texture2D _scopeVignetteTexture;

        private void UpdateScopeOverlay(float alpha)
        {
            if (alpha <= 0.01f)
            {
                if (_scopeOverlayRoot != null && _scopeOverlayRoot.activeSelf)
                {
                    _scopeOverlayRoot.SetActive(false);
                }
                return;
            }

            if (_scopeOverlayRoot == null)
            {
                BuildScopeOverlay();
            }

            if (!_scopeOverlayRoot.activeSelf)
            {
                _scopeOverlayRoot.SetActive(true);
            }

            if (_scopeOverlayCanvasGroup != null)
            {
                _scopeOverlayCanvasGroup.alpha = alpha;
            }
        }

        private void BuildScopeOverlay()
        {
            _scopeOverlayRoot = new GameObject("AdsScopeOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            Canvas canvas = _scopeOverlayRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            _scopeOverlayCanvasGroup = _scopeOverlayRoot.GetComponent<CanvasGroup>();
            _scopeOverlayCanvasGroup.interactable = false;
            _scopeOverlayCanvasGroup.blocksRaycasts = false;
            _scopeOverlayCanvasGroup.alpha = 0f;

            // Single procedural radial vignette mask (256x256, zero external textures, mobile-cheap).
            _scopeVignetteTexture = CreateScopeVignetteTexture(256);
            Sprite vignetteSprite = Sprite.Create(
                _scopeVignetteTexture,
                new Rect(0f, 0f, _scopeVignetteTexture.width, _scopeVignetteTexture.height),
                new Vector2(0.5f, 0.5f));

            var vignetteGo = new GameObject("ScopeVignette", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            vignetteGo.transform.SetParent(_scopeOverlayRoot.transform, false);
            RectTransform vRt = vignetteGo.GetComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero;
            vRt.anchorMax = Vector2.one;
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = Vector2.zero;
            UnityEngine.UI.Image vImg = vignetteGo.GetComponent<UnityEngine.UI.Image>();
            vImg.sprite = vignetteSprite;
            vImg.raycastTarget = false;
            vImg.preserveAspect = false;

            // Crisp tactical reticle lines (non-raycast).
            Color reticleColor = new Color(0.75f, 0.96f, 1f, 0.92f);
            CreateScopeBar("ReticleH_Left", new Vector2(-150f, 0f), new Vector2(220f, 2f), reticleColor);
            CreateScopeBar("ReticleH_Right", new Vector2(150f, 0f), new Vector2(220f, 2f), reticleColor);
            CreateScopeBar("ReticleV_Top", new Vector2(0f, 130f), new Vector2(2f, 180f), reticleColor);
            CreateScopeBar("ReticleV_Bottom", new Vector2(0f, -130f), new Vector2(2f, 180f), reticleColor);
            CreateScopeBar("ReticleDot", Vector2.zero, new Vector2(4f, 4f), new Color(0.18f, 0.96f, 1f, 1f));
        }

        private void CreateScopeBar(string name, Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(_scopeOverlayRoot.transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private static Texture2D CreateScopeVignetteTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = "ScopeVignetteProcedural",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            const float innerRadius = 0.70f;
            const float outerRadius = 0.76f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float t = Mathf.Clamp01((dist - innerRadius) / (outerRadius - innerRadius));
                    // Smoothstep into solid black outside the lens.
                    float alpha = t * t * (3f - 2f * t);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(0, 0, 0, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return tex;
        }

        private void UpdateReload()
        {
            if (_isReloading && Time.time >= _reloadEndTime)
            {
                _isReloading = false;
                _weaponAmmo[_currentWeaponIndex] = GetActiveClipSize();
            }
        }

        private void StartReload()
        {
            if (_isReloading)
            {
                return;
            }

            int maxAmmo = GetActiveClipSize();
            if (_weaponAmmo[_currentWeaponIndex] >= maxAmmo)
            {
                return;
            }

            float duration = _activeWeaponStats != null
                ? Mathf.Max(0.25f, _activeWeaponStats.ReloadDurationSec)
                : 1.5f;
            _isReloading = true;
            _reloadStartTime = Time.time;
            _reloadEndTime = Time.time + duration;
        }

        private bool UpdateFireInput(Mouse mouse)
        {
            WeaponShootType shootType = _activeWeaponStats != null
                ? _activeWeaponStats.ShootType
                : (GetActiveWeaponDefinition()?.ShootType ?? WeaponShootType.Automatic);
            bool isAuto = shootType == WeaponShootType.Automatic;
            bool mouseLocked = mouse != null && Cursor.lockState == CursorLockMode.Locked;

            bool mouseTrigger = mouseLocked && (isAuto ? mouse.leftButton.isPressed : mouse.leftButton.wasPressedThisFrame);
            bool touchTrigger = _touchControls != null && _touchControls.TryConsumeFire();

            if (mouseTrigger || touchTrigger)
            {
                return TryShoot();
            }

            return false;
        }

        public bool StepCombatAssistForTest(float deltaTime)
        {
            EnsureInitialized();
            return UpdateCombatAssist(deltaTime, firedManualThisFrame: false);
        }

        private bool UpdateCombatAssist(float deltaTime, bool firedManualThisFrame)
        {
            if (_camera == null)
            {
                return false;
            }

            if (_matchRuntime == null)
            {
                _matchRuntime = FindFirstObjectByType<ArenaMatchRuntime>();
            }

            BotCombatant bestAimTarget = null;
            float bestAimAngle = AimAssistMaxConeDegrees;
            BotCombatant bestAutoFireTarget = null;
            float bestAutoFireAngle = AutoFireCrosshairConeDegrees;

            float maxAutoFireRange = _activeWeaponStats != null && _activeWeaponStats.AutoFireAllowed
                ? _activeWeaponStats.AutoFireMaxRangeMeters
                : 0f;

            Vector3 camOrigin = _camera.transform.position;
            Vector3 camForward = _camera.transform.forward;

            IReadOnlyList<BotCombatant> bots = BotCombatant.ActiveBots;
            for (int i = 0; i < bots.Count; i++)
            {
                BotCombatant bot = bots[i];
                if (bot == null || !bot.IsAlive)
                {
                    continue;
                }

                bool isHostile = bot.Team != TeamId.Alpha
                    || (_matchRuntime != null && _matchRuntime.Mode == GameMode.FreeForAll);
                if (!isHostile)
                {
                    continue;
                }

                Vector3 aimPoint = bot.transform.position + Vector3.up * 1.3f;
                Vector3 toBot = aimPoint - camOrigin;
                float distance = toBot.magnitude;
                if (distance <= 0.05f || distance > AimAssistMaxRangeMeters)
                {
                    continue;
                }

                Vector3 dir = toBot / distance;
                float angle = Vector3.Angle(camForward, dir);
                if (angle > AimAssistMaxConeDegrees)
                {
                    continue;
                }

                if (!HasUnobstructedLineOfSightToBot(bot, camOrigin, aimPoint))
                {
                    continue;
                }

                if (angle < bestAimAngle)
                {
                    bestAimAngle = angle;
                    bestAimTarget = bot;
                }

                if (maxAutoFireRange > 0f && distance <= maxAutoFireRange && angle <= bestAutoFireAngle)
                {
                    bestAutoFireAngle = angle;
                    bestAutoFireTarget = bot;
                }
            }

            if (AimAssistEnabled && bestAimTarget != null && deltaTime > 0f)
            {
                Vector3 aimPoint = bestAimTarget.transform.position + Vector3.up * 1.3f;
                Vector3 desiredDir = (aimPoint - camOrigin).normalized;
                Vector3 flatDir = new Vector3(desiredDir.x, 0f, desiredDir.z);
                if (flatDir.sqrMagnitude > 0.0001f)
                {
                    Quaternion targetYaw = Quaternion.LookRotation(flatDir.normalized);
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        targetYaw,
                        Mathf.Clamp01(AimAssistMagnetismStrength * deltaTime));
                }

                float desiredPitch = -Mathf.Asin(Mathf.Clamp(desiredDir.y, -0.99f, 0.99f)) * Mathf.Rad2Deg;
                _cameraPitch = Mathf.Lerp(
                    _cameraPitch,
                    Mathf.Clamp(desiredPitch, -82f, 82f),
                    Mathf.Clamp01(AimAssistMagnetismStrength * deltaTime));
                _camera.transform.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
            }

            if (!AutoFireEnabled || _activeWeaponStats == null || !_activeWeaponStats.AutoFireAllowed || _isReloading)
            {
                _autoFireAcquireTimer = 0f;
                return false;
            }

            if (bestAutoFireTarget != null)
            {
                _autoFireAcquireTimer += deltaTime;
                if (!firedManualThisFrame && _autoFireAcquireTimer >= AutoFireAcquireDelaySec)
                {
                    return TryShoot();
                }
            }
            else
            {
                _autoFireAcquireTimer = 0f;
            }

            return false;
        }

        private bool HasUnobstructedLineOfSightToBot(BotCombatant bot, Vector3 origin, Vector3 targetPoint)
        {
            Vector3 toTarget = targetPoint - origin;
            float dist = toTarget.magnitude;
            if (dist <= 0.001f)
            {
                return false;
            }

            int hitCount = Physics.RaycastNonAlloc(
                origin,
                toTarget / dist,
                _raycastBuffer,
                dist + 0.5f,
                ~0,
                QueryTriggerInteraction.Ignore);

            if (hitCount <= 0)
            {
                return false;
            }

            float closestDist = float.MaxValue;
            Collider closestCol = null;
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _raycastBuffer[i].collider;
                if (col == null || col.transform.root == transform.root)
                {
                    continue;
                }

                if (_raycastBuffer[i].distance < closestDist)
                {
                    closestDist = _raycastBuffer[i].distance;
                    closestCol = col;
                }
            }

            if (closestCol == null)
            {
                return false;
            }

            return closestCol.GetComponentInParent<BotCombatant>() == bot;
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
            if (Application.isMobilePlatform)
            {
                return;
            }

            if (_touchControls != null && _touchControls.HasActiveTouch)
            {
                return;
            }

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
            // Guard against WebGL/Chrome PointerLock delta spikes on scene load or lock transitions.
            pointerDelta.x = Mathf.Clamp(pointerDelta.x, -250f, 250f);
            pointerDelta.y = Mathf.Clamp(pointerDelta.y, -250f, 250f);
            float sensScale = GetAdsSensitivityScale();
            float yaw = pointerDelta.x * mouseSensitivity * 0.02f * sensScale;
            float pitch = pointerDelta.y * mouseSensitivity * 0.02f * sensScale;

            transform.Rotate(0f, yaw, 0f);
            _cameraPitch = Mathf.Clamp(_cameraPitch - pitch, -82f, 82f);
            _camera.transform.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
        }

        private void UpdateMove()
        {
            if (_traversalController != null && _traversalController.IsOverridingMovement)
            {
                _isMoving = true;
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

            _isMoving = planar.sqrMagnitude > 0.01f;
            UpdateSprintState(vertical, _isAimingDownSights, _firedThisFrame);
            _firedThisFrame = false;

            if (_bodyAnimator == null)
            {
                _bodyAnimator = GetComponentInChildren<Animator>();
                _bodyHasSpeedParam = ArenaRuntimeBootstrap.AnimatorHasFloatParameter(_bodyAnimator, "Speed");
            }
            if (_bodyAnimator != null && _bodyHasSpeedParam)
            {
                _bodyAnimator.SetFloat("Speed", _isSprinting ? 1.35f : new Vector2(horizontal, vertical).magnitude);
            }

            float control = _characterController.isGrounded ? 1f : airControlFactor;
            float weaponMoveMult = _activeWeaponStats != null ? _activeWeaponStats.MoveSpeedMultiplier : 1f;
            Vector3 motion = planar * (CurrentMoveSpeed * weaponMoveMult * control) + _externalVelocity;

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

        public bool FireActiveWeaponOnceForTest(bool ignoreSpread = true)
        {
            EnsureInitialized();
            _nextShotTime = 0f;
            _isReloading = false;
            return TryShoot(ignoreSpread);
        }

        private bool TryShoot(bool ignoreSpread = false)
        {
            if (_isReloading || Time.time < _nextShotTime)
            {
                return false;
            }

            if (_weaponAmmo[_currentWeaponIndex] <= 0)
            {
                StartReload();
                return false;
            }

            if (_activeWeaponStats == null)
            {
                RefreshActiveWeaponStats();
            }

            float delay = _activeWeaponStats != null ? Mathf.Max(0.03f, _activeWeaponStats.DelayBetweenShots) : 0.12f;
            float bodyDamage = _activeWeaponStats != null ? _activeWeaponStats.DamageBody : 38f;
            float headDamage = _activeWeaponStats != null ? _activeWeaponStats.DamageHead : 105f;
            int pellets = _activeWeaponStats != null ? Mathf.Max(1, _activeWeaponStats.BulletsPerShot) : 1;
            float spreadAngle = ignoreSpread ? 0f : GetCurrentDynamicSpread();

            _isSprinting = false;
            _firedThisFrame = true;
            _nextShotTime = Time.time + delay;
            _weaponAmmo[_currentWeaponIndex]--;
            if (_matchRuntime == null)
            {
                _matchRuntime = FindFirstObjectByType<ArenaMatchRuntime>();
            }
            _matchRuntime?.CancelLocalSpawnProtection();
            _matchRuntime?.RecordShotFired(pellets);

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
                int hitCount = Physics.RaycastNonAlloc(ray, _raycastBuffer, 130f, ~0, QueryTriggerInteraction.Ignore);
                if (hitCount > 0)
                {
                    float closestDist = float.MaxValue;
                    RaycastHit closestHit = default;
                    bool found = false;

                    for (int h = 0; h < hitCount; h++)
                    {
                        RaycastHit hit = _raycastBuffer[h];
                        if (hit.collider == null || hit.collider.transform.root == transform.root)
                        {
                            continue;
                        }

                        if (hit.distance < closestDist)
                        {
                            closestDist = hit.distance;
                            closestHit = hit;
                            found = true;
                        }
                    }

                    if (found)
                    {
                        if (p == 0)
                        {
                            primaryTarget = closestHit.point;
                        }

                        var damageable = closestHit.collider.GetComponentInParent<BotCombatant>();
                        if (damageable != null)
                        {
                            bool isHeadshot = closestHit.point.y >= damageable.transform.position.y + 1.45f;
                            string weaponId = ActiveWeaponId;
                            damageable.ApplyDamageFromAttacker(isHeadshot ? headDamage : bodyDamage, _slotId, weaponId, isHeadshot);
                            if (_matchRuntime == null)
                            {
                                _matchRuntime = FindFirstObjectByType<ArenaMatchRuntime>();
                            }
                            _matchRuntime?.NotifyHitMarker(isHeadshot);
                        }
                        else
                        {
                            var turret = closestHit.collider.GetComponentInParent<Level1SentryTurretActor>();
                            if (turret != null)
                            {
                                turret.ApplyDamage(bodyDamage);
                                if (_matchRuntime == null)
                                {
                                    _matchRuntime = FindFirstObjectByType<ArenaMatchRuntime>();
                                }
                                _matchRuntime?.NotifyHitMarker(isHeadshot: false);
                            }
                            else
                            {
                                var powerCore = closestHit.collider.GetComponentInParent<Level2DestructibleCoreActor>();
                                if (powerCore != null)
                                {
                                    powerCore.ApplyDamage(bodyDamage);
                                    if (_matchRuntime == null)
                                    {
                                        _matchRuntime = FindFirstObjectByType<ArenaMatchRuntime>();
                                    }
                                    _matchRuntime?.NotifyHitMarker(isHeadshot: false);
                                }
                                else
                                {
                                    var destructibleProp = closestHit.collider.GetComponentInParent<Level2DestructiblePropActor>();
                                    if (destructibleProp != null)
                                    {
                                        destructibleProp.ApplyDamage(bodyDamage);
                                        if (_matchRuntime == null)
                                        {
                                            _matchRuntime = FindFirstObjectByType<ArenaMatchRuntime>();
                                        }
                                        _matchRuntime?.NotifyHitMarker(isHeadshot: false);
                                    }
                                }
                            }
                        }

                        if (closestHit.collider.GetComponentInParent<ArenaRuntimeBootstrap>() == null && p == 0)
                        {
                            var impact = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                            impact.name = "ShotImpact";
                            impact.transform.position = closestHit.point;
                            impact.transform.localScale = Vector3.one * 0.08f;
                            if (impact.TryGetComponent(out Collider col))
                            {
                                col.enabled = false;
                            }
                            if (Application.isPlaying)
                            {
                                Destroy(impact, 0.08f);
                            }
                            else
                            {
                                DestroyImmediate(impact);
                            }
                        }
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

            return true;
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
            _autoFireAcquireTimer = 0f;
            if (_weaponViewmodel != null)
            {
                _weaponViewmodel.EquipWeapon(FirstPersonWeaponViewmodel.FirearmIds[index]);
            }

            RefreshActiveWeaponStats();
        }

        public void EquipWeaponById(string weaponId)
        {
            EnsureInitialized();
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
            if (VanguardBreach.View.UI.CombatHudView.HasActiveInstance)
            {
                return;
            }

            string weaponName = _activeWeaponStats != null
                ? _activeWeaponStats.DisplayName
                : FirstPersonWeaponViewmodel.FirearmIds[_currentWeaponIndex];
            int clipMax = GetActiveClipSize();
            string ammoLabel = _isReloading
                ? weaponName + "  |  RELOADING..."
                : weaponName + "  |  AMMO " + _weaponAmmo[_currentWeaponIndex] + "/" + clipMax;

            GUI.Box(new Rect(Screen.width - 270f, Screen.height - 46f, 252f, 28f), ammoLabel);
        }
    }
}
