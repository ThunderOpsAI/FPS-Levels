using FPS.Core.Match;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class CombatAndLosTests
    {
        private GameObject _playerGo;
        private GameObject _botGo;
        private GameObject _wallGo;

        [TearDown]
        public void TearDown()
        {
            if (_playerGo != null) Object.DestroyImmediate(_playerGo);
            if (_botGo != null) Object.DestroyImmediate(_botGo);
            if (_wallGo != null) Object.DestroyImmediate(_wallGo);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private void SpawnPlayerAndBot(float distance = 12f)
        {
            _playerGo = new GameObject("Local_Player");
            _playerGo.transform.position = Vector3.zero;
            var controller = _playerGo.AddComponent<ArenaFirstPersonController>();
            controller.EnsureInitialized();
            var playerCol = _playerGo.AddComponent<CapsuleCollider>();
            playerCol.height = 1.8f;
            playerCol.radius = 0.34f;
            playerCol.center = new Vector3(0f, 0.9f, 0f);

            _botGo = new GameObject("BOT_Test");
            _botGo.transform.position = new Vector3(0f, 0f, distance);
            var capsule = _botGo.AddComponent<CapsuleCollider>();
            capsule.height = 1.8f;
            capsule.radius = 0.36f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            var bot = _botGo.AddComponent<BotCombatant>();
            bot.Initialize(TeamId.Bravo, _botGo.transform.position);
            Physics.SyncTransforms();
        }

        private void SpawnBlockingWall(float zPos = 6f)
        {
            _wallGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _wallGo.name = "TestBlockingWall";
            _wallGo.transform.position = new Vector3(0f, 1.5f, zPos);
            _wallGo.transform.localScale = new Vector3(8f, 4f, 0.6f);
            Physics.SyncTransforms();
        }

        [Test]
        public void BotCombatant_DoesNotFireThroughWalls()
        {
            SpawnPlayerAndBot(12f);
            BotCombatant bot = _botGo.GetComponent<BotCombatant>();

            Assert.IsTrue(bot.HasUnobstructedLineOfSight(out _));

            SpawnBlockingWall(6f);
            Assert.IsFalse(bot.HasUnobstructedLineOfSight(out _));
            Assert.IsFalse(bot.TryFireAtLocalPlayer(), "Bot must not fire or spawn VFX when a wall blocks LOS.");
        }

        [Test]
        public void PlayerShots_BlockedByWall_AndOneShotHeadshotWhenUnobstructed()
        {
            SpawnPlayerAndBot(12f);
            ArenaFirstPersonController controller = _playerGo.GetComponent<ArenaFirstPersonController>();
            BotCombatant bot = _botGo.GetComponent<BotCombatant>();
            controller.EquipWeaponById("wpn_ar9_pulse");

            // Aim at bot head height (bot feet at y=0, head threshold is +1.45 -> y=1.45..1.8)
            controller.ViewCamera.transform.LookAt(_botGo.transform.position + Vector3.up * 1.6f);
            Physics.SyncTransforms();

            SpawnBlockingWall(6f);
            Assert.IsTrue(controller.FireActiveWeaponOnceForTest(ignoreSpread: true));
            Assert.AreEqual(100f, bot.Health, 0.001f, "Wall must block player shots from damaging bot.");

            Object.DestroyImmediate(_wallGo);
            _wallGo = null;
            Physics.SyncTransforms();

            Assert.IsTrue(controller.FireActiveWeaponOnceForTest(ignoreSpread: true));
            Assert.IsFalse(bot.IsAlive, "AR-9 headshot (105 dmg) must kill 100 HP bot in 1 hit.");
        }

        [Test]
        public void Ads_ModifiesCameraFovAndReducesSpread()
        {
            SpawnPlayerAndBot(12f);
            ArenaFirstPersonController controller = _playerGo.GetComponent<ArenaFirstPersonController>();
            controller.EquipWeaponById("wpn_ar9_pulse");

            float hipFov = controller.ViewCamera.fieldOfView;
            float hipSpread = controller.GetCurrentDynamicSpread();

            for (int i = 0; i < 20; i++)
            {
                controller.StepAdsForTest(aiming: true, deltaTime: 0.05f);
            }

            float adsFov = controller.ViewCamera.fieldOfView;
            float adsSpread = controller.GetCurrentDynamicSpread();

            Assert.Less(adsFov, hipFov - 5f, "ADS must zoom camera FOV inward.");
            Assert.Less(adsSpread, hipSpread, "ADS must tighten dynamic weapon spread.");
        }

        [Test]
        public void AutoFire_RespectsLineOfSightAndAutoFireAllowed()
        {
            SpawnPlayerAndBot(5f);
            ArenaFirstPersonController controller = _playerGo.GetComponent<ArenaFirstPersonController>();
            BotCombatant bot = _botGo.GetComponent<BotCombatant>();
            controller.AutoFireEnabled = true;

            controller.ViewCamera.transform.LookAt(_botGo.transform.position + Vector3.up * 1.3f);

            // Sniper/Charge weapon must NEVER auto-fire even with clear LOS
            controller.EquipWeaponById("wpn_longbow_rail");
            Assert.IsFalse(controller.ActiveWeaponStats.AutoFireAllowed);
            Assert.IsFalse(controller.StepCombatAssistForTest(0.25f), "Longbow Railgun must never auto-fire.");
            Assert.AreEqual(100f, bot.Health, 0.001f);

            // AR-9 with wall blocking LOS must NOT auto-fire
            controller.EquipWeaponById("wpn_ar9_pulse");
            SpawnBlockingWall(2.5f);
            Assert.IsFalse(controller.StepCombatAssistForTest(0.25f), "Auto-fire must not trigger through walls.");
            Assert.AreEqual(100f, bot.Health, 0.001f);

            // AR-9 with clear LOS after acquire delay MUST auto-fire
            Object.DestroyImmediate(_wallGo);
            _wallGo = null;
            Physics.SyncTransforms();
            Assert.IsTrue(controller.StepCombatAssistForTest(0.25f), "Auto-fire must trigger after acquire delay with clear LOS.");
            Assert.Less(bot.Health, 100f);
        }
    }
}
