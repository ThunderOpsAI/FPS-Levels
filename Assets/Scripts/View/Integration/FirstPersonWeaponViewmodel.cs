using System;
using System.Collections.Generic;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Manages the first-person weapon viewmodel attached to the player camera,
    /// handling weapon prefab loading, clean swapping, Muzzle socket resolution,
    /// and lightweight procedural fire kickback.
    /// </summary>
    public sealed class FirstPersonWeaponViewmodel : MonoBehaviour
    {
        public static readonly string[] FirearmIds =
        {
            "wpn_ar9_pulse",
            "wpn_vectork_smg",
            "wpn_breacher12_shotgun",
            "wpn_longbow_rail",
            "wpn_thumper_plasma",
            "wpn_magnum_sidearm",
            "wpn_proxy_carbine",
            "wpn_lancer_ai",
            "wpn_chorus_pulse",
            "wpn_needle_pulse",
            "wpn_valkyrie_lmg",
            "wpn_spectre_pdw",
            "wpn_anvil_battle_rifle",
            "wpn_viper_machine_pistol",
            "wpn_talon_tac_9mm",
            "wpn_helix_burst_ar",
            "wpn_vortex_auto_shotgun",
            "wpn_obsidian_amr"
        };

        public static readonly string[] MeleeIds =
        {
            "mel_arc_tomahawk",
            "mel_fang_karambit",
            "mel_ironclad_maul",
            "mel_sentinel_baton"
        };

        public static readonly string[] GrenadeIds =
        {
            "gren_splitcore_bloom",
            "gren_ember_hound",
            "gren_gravwell",
            "gren_null_pulse",
            "gren_veil_canister"
        };

        public static readonly string[] TacticalIds =
        {
            "tac_viper_lattice",
            "tac_wisp_decoy",
            "tac_palisade_projector",
            "tac_seeker_eye",
            "tac_firefly_drone"
        };

        public readonly struct AdsConfig
        {
            public Vector3 AdsOffset { get; }
            public float ZoomRatio { get; }
            public bool UseScopeOverlay { get; }

            public AdsConfig(Vector3 adsOffset, float zoomRatio, bool useScopeOverlay)
            {
                AdsOffset = adsOffset;
                ZoomRatio = zoomRatio;
                UseScopeOverlay = useScopeOverlay;
            }
        }

        private static readonly Vector3 DefaultHipOffset = new Vector3(0.22f, -0.22f, 0.42f);
        private static readonly AdsConfig DefaultAdsConfig = new AdsConfig(
            new Vector3(0.0f, -0.205f, 0.48f),
            0.80f,
            useScopeOverlay: false);

        // Per-weapon ADS offsets keep Tier-A static meshes clear of the camera near-clip plane
        // so the rear receiver/housing does not block the center sight picture.
        private static readonly Dictionary<string, AdsConfig> WeaponAdsConfigs = new Dictionary<string, AdsConfig>
        {
            ["wpn_ar9_pulse"] = new AdsConfig(new Vector3(0.0f, -0.21f, 0.50f), 0.78f, false),
            ["wpn_vectork_smg"] = new AdsConfig(new Vector3(0.0f, -0.195f, 0.46f), 0.84f, false),
            ["wpn_breacher12_shotgun"] = new AdsConfig(new Vector3(0.0f, -0.215f, 0.52f), 0.86f, false),
            ["wpn_longbow_rail"] = new AdsConfig(new Vector3(0.0f, -0.20f, 0.48f), 0.40f, true),
            ["wpn_thumper_plasma"] = new AdsConfig(new Vector3(0.0f, -0.22f, 0.50f), 0.82f, false),
            ["wpn_magnum_sidearm"] = new AdsConfig(new Vector3(0.0f, -0.165f, 0.44f), 0.86f, false),
            ["wpn_proxy_carbine"] = new AdsConfig(new Vector3(0.0f, -0.205f, 0.48f), 0.78f, false),
            ["wpn_lancer_ai"] = new AdsConfig(new Vector3(0.0f, -0.20f, 0.50f), 0.60f, true),
            ["wpn_chorus_pulse"] = new AdsConfig(new Vector3(0.0f, -0.20f, 0.46f), 0.84f, false),
            ["wpn_needle_pulse"] = new AdsConfig(new Vector3(0.0f, -0.165f, 0.44f), 0.86f, false),
            ["wpn_valkyrie_lmg"] = new AdsConfig(new Vector3(0.0f, -0.22f, 0.50f), 0.82f, false),
            ["wpn_spectre_pdw"] = new AdsConfig(new Vector3(0.0f, -0.195f, 0.46f), 0.86f, false),
            ["wpn_anvil_battle_rifle"] = new AdsConfig(new Vector3(0.0f, -0.21f, 0.50f), 0.68f, false),
            ["wpn_viper_machine_pistol"] = new AdsConfig(new Vector3(0.0f, -0.17f, 0.44f), 0.88f, false),
            ["wpn_talon_tac_9mm"] = new AdsConfig(new Vector3(0.0f, -0.165f, 0.44f), 0.86f, false),
            ["wpn_helix_burst_ar"] = new AdsConfig(new Vector3(0.0f, -0.205f, 0.48f), 0.76f, false),
            ["wpn_vortex_auto_shotgun"] = new AdsConfig(new Vector3(0.0f, -0.215f, 0.52f), 0.88f, false),
            ["wpn_obsidian_amr"] = new AdsConfig(new Vector3(0.0f, -0.20f, 0.48f), 0.32f, true)
        };

        public static GameObject LoadAttachmentPrefab(string attachmentId)
        {
            if (string.IsNullOrEmpty(attachmentId)) return null;
            return Resources.Load<GameObject>($"Attachments/{attachmentId}");
        }

        private const float ScopeHideThreshold = 0.72f;
        private const float ScopeFadeStart = 0.55f;

        private Transform _socket;
        private GameObject _currentInstance;
        private Renderer[] _currentRenderers;
        private bool _renderersHiddenForScope;
        private Transform _muzzleTransform;
        private Transform _hitEdgeTransform;
        private string _equippedWeaponId;
        private float _kickOffsetZ;
        private float _kickPitchDegrees;
        private float _swingRollDegrees;
        private bool _isAimingDownSights;
        private float _adsBlend;
        private GameObject _fpArmsInstance;
        private ViewmodelPoseState _poseState = ViewmodelPoseState.Idle;
        private float _poseTimer;

        public enum ViewmodelPoseState
        {
            Idle,
            Fire,
            Reload,
            Sprint,
            Ads,
            Melee,
            Throw
        }

        public GameObject FpArmsInstance => _fpArmsInstance;
        public ViewmodelPoseState CurrentPoseState => _poseState;

        public string EquippedWeaponId => _equippedWeaponId;
        public Transform Socket => _socket;
        public GameObject CurrentInstance => _currentInstance;
        public Transform MuzzleTransform => _muzzleTransform;
        public Transform HitEdgeTransform => _hitEdgeTransform;
        public bool IsAimingDownSights => _isAimingDownSights;
        public float AdsBlend => _adsBlend;
        public bool UsesScopeOverlay => GetAdsConfig(_equippedWeaponId).UseScopeOverlay;
        public float AdsZoomRatio => GetAdsConfig(_equippedWeaponId).ZoomRatio;
        public float ScopeOverlayAlpha => UsesScopeOverlay
            ? Mathf.InverseLerp(ScopeFadeStart, 1f, _adsBlend)
            : 0f;

        public static AdsConfig GetAdsConfig(string weaponId)
        {
            if (!string.IsNullOrEmpty(weaponId) && WeaponAdsConfigs.TryGetValue(weaponId, out AdsConfig config))
            {
                return config;
            }

            return DefaultAdsConfig;
        }

        public void SetAimDownSights(bool isAiming)
        {
            _isAimingDownSights = isAiming;
        }

        public void StepAdsForTest(float deltaTime)
        {
            UpdateSocketTransform(deltaTime);
        }

        public void Initialize(Transform cameraTransform)
        {
            if (_socket != null)
            {
                return;
            }

            var socketGo = new GameObject("WeaponViewmodelSocket");
            socketGo.transform.SetParent(cameraTransform, false);
            socketGo.transform.localPosition = DefaultHipOffset;
            socketGo.transform.localRotation = Quaternion.identity;
            socketGo.transform.localScale = Vector3.one;
            _socket = socketGo.transform;
        }

        public bool EquipWeapon(string weaponId)
        {
            return EquipResourcePrefab("Weapons/" + weaponId, weaponId);
        }

        public bool EquipResourcePrefab(string resourcePath, string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || string.IsNullOrEmpty(resourcePath))
            {
                return false;
            }

            if (_socket == null)
            {
                Initialize(transform);
            }

            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                Debug.LogWarning("[FirstPersonWeaponViewmodel] Missing prefab at Resources/" + resourcePath);
                return false;
            }

            ClearCurrentWeapon();

            _currentInstance = Instantiate(prefab, _socket, false);
            _currentInstance.name = itemId;
            _currentInstance.transform.localPosition = Vector3.zero;
            _currentInstance.transform.localRotation = Quaternion.identity;
            _currentInstance.transform.localScale = Vector3.one;

            DisableColliders(_currentInstance);
            _currentRenderers = _currentInstance.GetComponentsInChildren<Renderer>(true);
            _renderersHiddenForScope = false;
            _muzzleTransform = FindChildRecursive(_currentInstance.transform, "Muzzle");
            _hitEdgeTransform = FindChildRecursive(_currentInstance.transform, "HitEdge");
            _equippedWeaponId = itemId;

            if (resourcePath.StartsWith("Weapons/", StringComparison.Ordinal))
            {
                EnsureFpArmsLoaded();
                if (_fpArmsInstance != null)
                {
                    _fpArmsInstance.SetActive(true);
                }
            }
            return true;
        }

        public void ClearCurrentWeapon()
        {
            if (_currentInstance != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_currentInstance);
                }
                else
                {
                    DestroyImmediate(_currentInstance);
                }

                _currentInstance = null;
            }

            _currentRenderers = null;
            _renderersHiddenForScope = false;
            _muzzleTransform = null;
            _hitEdgeTransform = null;
            _equippedWeaponId = null;
        }

        public Vector3 GetMuzzleWorldOrigin(Transform fallbackCamera)
        {
            if (_muzzleTransform != null)
            {
                return _muzzleTransform.position;
            }

            if (fallbackCamera != null)
            {
                return fallbackCamera.position + fallbackCamera.forward * 0.5f;
            }

            return _socket != null ? _socket.position : transform.position;
        }

        public Vector3 GetMuzzleWorldForward(Transform fallbackCamera)
        {
            if (_muzzleTransform != null)
            {
                return _muzzleTransform.forward;
            }

            if (fallbackCamera != null)
            {
                return fallbackCamera.forward;
            }

            return _socket != null ? _socket.forward : transform.forward;
        }

        public void NotifyFired()
        {
            _kickOffsetZ = -0.045f;
            _kickPitchDegrees = -3.5f;
            _poseState = ViewmodelPoseState.Fire;
            _poseTimer = 0.14f;
        }

        public void NotifyMeleeSwing()
        {
            _kickOffsetZ = 0.16f;
            _kickPitchDegrees = 22f;
            _swingRollDegrees = -35f;
            _poseState = ViewmodelPoseState.Melee;
            _poseTimer = 0.28f;
        }

        public void NotifyReload(float durationSec = 1.6f)
        {
            _kickOffsetZ = -0.06f;
            _kickPitchDegrees = -18f;
            _swingRollDegrees = 16f;
            _poseState = ViewmodelPoseState.Reload;
            _poseTimer = Mathf.Max(0.2f, durationSec);
        }

        public void NotifyThrow()
        {
            _kickOffsetZ = 0.12f;
            _kickPitchDegrees = 14f;
            _poseState = ViewmodelPoseState.Throw;
            _poseTimer = 0.35f;
        }

        public void SetSprinting(bool sprinting)
        {
            if (_poseTimer > 0f) return;
            _poseState = sprinting ? ViewmodelPoseState.Sprint : (_isAimingDownSights ? ViewmodelPoseState.Ads : ViewmodelPoseState.Idle);
        }

        public bool EnsureFpArmsLoaded()
        {
            if (_fpArmsInstance != null) return true;
            if (_socket == null) return false;
            GameObject armsPrefab = Resources.Load<GameObject>("Characters/fp_arms");
            if (armsPrefab == null) return false;
            _fpArmsInstance = Instantiate(armsPrefab, _socket, false);
            _fpArmsInstance.name = "fp_arms";
            _fpArmsInstance.transform.localPosition = new Vector3(-0.22f, -1.36f, -0.18f);
            _fpArmsInstance.transform.localRotation = Quaternion.identity;
            _fpArmsInstance.transform.localScale = Vector3.one;
            DisableColliders(_fpArmsInstance);
            return true;
        }

        private void Update()
        {
            UpdateSocketTransform(Time.deltaTime);
        }

        private void UpdateSocketTransform(float deltaTime)
        {
            if (_socket == null)
            {
                return;
            }

            if (_poseTimer > 0f)
            {
                _poseTimer -= Mathf.Max(0f, deltaTime);
                if (_poseTimer <= 0f)
                {
                    _poseState = _isAimingDownSights ? ViewmodelPoseState.Ads : ViewmodelPoseState.Idle;
                }
            }
            else
            {
                _poseState = _isAimingDownSights ? ViewmodelPoseState.Ads : _poseState;
            }

            float sprintBob = _poseState == ViewmodelPoseState.Sprint ? Mathf.Sin(Time.time * 10f) * 0.018f : 0f;
            float idleSway = _poseState == ViewmodelPoseState.Idle ? Mathf.Sin(Time.time * 1.6f) * 0.004f : 0f;

            _adsBlend = Mathf.MoveTowards(_adsBlend, _isAimingDownSights ? 1f : 0f, Mathf.Max(0f, deltaTime) / 0.14f);
            _kickOffsetZ = Mathf.Lerp(_kickOffsetZ, 0f, 16f * deltaTime);
            _kickPitchDegrees = Mathf.Lerp(_kickPitchDegrees, 0f, 16f * deltaTime);
            _swingRollDegrees = Mathf.Lerp(_swingRollDegrees, 0f, 14f * deltaTime);

            AdsConfig adsConfig = GetAdsConfig(_equippedWeaponId);
            Vector3 baseOffset = Vector3.Lerp(DefaultHipOffset, adsConfig.AdsOffset, _adsBlend);
            _socket.localPosition = baseOffset + new Vector3(0f, sprintBob + idleSway, _kickOffsetZ);
            _socket.localRotation = Quaternion.Euler(_kickPitchDegrees, 0f, _swingRollDegrees);

            bool shouldHideForScope = adsConfig.UseScopeOverlay && _adsBlend >= ScopeHideThreshold;
            if (shouldHideForScope != _renderersHiddenForScope)
            {
                SetCurrentRenderersVisible(!shouldHideForScope);
                _renderersHiddenForScope = shouldHideForScope;
            }
        }

        private void SetCurrentRenderersVisible(bool visible)
        {
            if (_currentRenderers == null)
            {
                return;
            }

            for (int i = 0; i < _currentRenderers.Length; i++)
            {
                if (_currentRenderers[i] != null)
                {
                    _currentRenderers[i].enabled = visible;
                }
            }
        }

        private static void DisableColliders(GameObject root)
        {
            var colliders = new List<Collider>();
            root.GetComponentsInChildren(true, colliders);
            for (int i = 0; i < colliders.Count; i++)
            {
                colliders[i].enabled = false;
            }
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null)
            {
                return null;
            }

            if (root.name == targetName)
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), targetName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
