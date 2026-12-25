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
            "wpn_needle_pulse"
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

        private static readonly Vector3 DefaultHipOffset = new Vector3(0.22f, -0.22f, 0.42f);
        private static readonly Vector3 DefaultAdsOffset = new Vector3(0.0f, -0.145f, 0.34f);

        private Transform _socket;
        private GameObject _currentInstance;
        private Transform _muzzleTransform;
        private Transform _hitEdgeTransform;
        private string _equippedWeaponId;
        private float _kickOffsetZ;
        private float _kickPitchDegrees;
        private float _swingRollDegrees;
        private bool _isAimingDownSights;
        private float _adsBlend;

        public string EquippedWeaponId => _equippedWeaponId;
        public Transform Socket => _socket;
        public GameObject CurrentInstance => _currentInstance;
        public Transform MuzzleTransform => _muzzleTransform;
        public Transform HitEdgeTransform => _hitEdgeTransform;
        public bool IsAimingDownSights => _isAimingDownSights;
        public float AdsBlend => _adsBlend;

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
            _muzzleTransform = FindChildRecursive(_currentInstance.transform, "Muzzle");
            _hitEdgeTransform = FindChildRecursive(_currentInstance.transform, "HitEdge");
            _equippedWeaponId = itemId;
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
        }

        public void NotifyMeleeSwing()
        {
            _kickOffsetZ = 0.16f;
            _kickPitchDegrees = 22f;
            _swingRollDegrees = -35f;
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

            _adsBlend = Mathf.MoveTowards(_adsBlend, _isAimingDownSights ? 1f : 0f, Mathf.Max(0f, deltaTime) / 0.14f);
            _kickOffsetZ = Mathf.Lerp(_kickOffsetZ, 0f, 16f * deltaTime);
            _kickPitchDegrees = Mathf.Lerp(_kickPitchDegrees, 0f, 16f * deltaTime);
            _swingRollDegrees = Mathf.Lerp(_swingRollDegrees, 0f, 14f * deltaTime);

            Vector3 baseOffset = Vector3.Lerp(DefaultHipOffset, DefaultAdsOffset, _adsBlend);
            _socket.localPosition = baseOffset + new Vector3(0f, 0f, _kickOffsetZ);
            _socket.localRotation = Quaternion.Euler(_kickPitchDegrees, 0f, _swingRollDegrees);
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
