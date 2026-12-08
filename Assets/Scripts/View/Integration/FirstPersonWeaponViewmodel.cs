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
            "wpn_magnum_sidearm"
        };

        private static readonly Vector3 DefaultHipOffset = new Vector3(0.22f, -0.22f, 0.42f);

        private Transform _socket;
        private GameObject _currentInstance;
        private Transform _muzzleTransform;
        private string _equippedWeaponId;
        private float _kickOffsetZ;
        private float _kickPitchDegrees;

        public string EquippedWeaponId => _equippedWeaponId;
        public Transform Socket => _socket;
        public GameObject CurrentInstance => _currentInstance;
        public Transform MuzzleTransform => _muzzleTransform;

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
            if (string.IsNullOrEmpty(weaponId))
            {
                return false;
            }

            if (_socket == null)
            {
                Initialize(transform);
            }

            GameObject prefab = Resources.Load<GameObject>("Weapons/" + weaponId);
            if (prefab == null)
            {
                Debug.LogWarning("[FirstPersonWeaponViewmodel] Missing weapon prefab at Resources/Weapons/" + weaponId);
                return false;
            }

            ClearCurrentWeapon();

            _currentInstance = Instantiate(prefab, _socket, false);
            _currentInstance.name = weaponId;
            _currentInstance.transform.localPosition = Vector3.zero;
            _currentInstance.transform.localRotation = Quaternion.identity;
            _currentInstance.transform.localScale = Vector3.one;

            DisableColliders(_currentInstance);
            _muzzleTransform = FindChildRecursive(_currentInstance.transform, "Muzzle");
            _equippedWeaponId = weaponId;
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

        private void Update()
        {
            if (_socket == null)
            {
                return;
            }

            _kickOffsetZ = Mathf.Lerp(_kickOffsetZ, 0f, 16f * Time.deltaTime);
            _kickPitchDegrees = Mathf.Lerp(_kickPitchDegrees, 0f, 16f * Time.deltaTime);

            _socket.localPosition = DefaultHipOffset + new Vector3(0f, 0f, _kickOffsetZ);
            _socket.localRotation = Quaternion.Euler(_kickPitchDegrees, 0f, 0f);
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
