using NUnit.Framework;
using UnityEngine;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration.Editor
{
    public sealed class FirstPersonWeaponViewmodelTests
    {
        private GameObject _cameraGo;
        private FirstPersonWeaponViewmodel _viewmodel;

        [SetUp]
        public void SetUp()
        {
            _cameraGo = new GameObject("TestPlayerCamera");
            _viewmodel = _cameraGo.AddComponent<FirstPersonWeaponViewmodel>();
            _viewmodel.Initialize(_cameraGo.transform);
        }

        [TearDown]
        public void TearDown()
        {
            if (_viewmodel != null)
            {
                _viewmodel.ClearCurrentWeapon();
            }

            if (_cameraGo != null)
            {
                Object.DestroyImmediate(_cameraGo);
            }
        }

        [Test]
        public void EquipWeapon_AllSixFirearms_InstantiateWithMuzzleAndCleanSwap()
        {
            foreach (string weaponId in FirstPersonWeaponViewmodel.FirearmIds)
            {
                bool equipped = _viewmodel.EquipWeapon(weaponId);
                Assert.IsTrue(equipped, "Expected weapon prefab to load and equip: " + weaponId);
                Assert.IsNotNull(_viewmodel.CurrentInstance, "Expected instantiated viewmodel for: " + weaponId);
                Assert.IsNotNull(_viewmodel.MuzzleTransform, "Expected Muzzle socket on: " + weaponId);
                Assert.AreEqual(Vector3.one, _viewmodel.CurrentInstance.transform.localScale);
                Assert.AreEqual(Quaternion.identity, _viewmodel.CurrentInstance.transform.localRotation);
                Assert.AreEqual(1, _viewmodel.Socket.childCount, "Expected exactly 1 active weapon under socket after swap.");
            }
        }
    }
}
