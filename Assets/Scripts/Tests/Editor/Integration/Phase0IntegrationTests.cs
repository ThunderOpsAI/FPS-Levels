using FPS.Core.Match;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class Phase0IntegrationTests
    {
        private bool _savedInvincible;
        private string _savedMapId;
        private int _savedLayout;
        private string _savedOperator;

        [SetUp]
        public void SetUp()
        {
            _savedInvincible = ArenaMatchRuntime.LocalPlayerInvincible;
            _savedMapId = PlayerPrefs.GetString(StudioBootstrap.SelectedMapIdPrefKey, string.Empty);
            _savedLayout = PlayerPrefs.GetInt(StudioBootstrap.SelectedMapLayoutPrefKey, -1);
            _savedOperator = PlayerPrefs.GetString(StudioBootstrap.SelectedOperatorPrefKey, string.Empty);
        }

        [TearDown]
        public void TearDown()
        {
            ArenaMatchRuntime.LocalPlayerInvincible = _savedInvincible;

            if (string.IsNullOrEmpty(_savedMapId)) PlayerPrefs.DeleteKey(StudioBootstrap.SelectedMapIdPrefKey);
            else PlayerPrefs.SetString(StudioBootstrap.SelectedMapIdPrefKey, _savedMapId);

            if (_savedLayout < 0) PlayerPrefs.DeleteKey(StudioBootstrap.SelectedMapLayoutPrefKey);
            else PlayerPrefs.SetInt(StudioBootstrap.SelectedMapLayoutPrefKey, _savedLayout);

            if (string.IsNullOrEmpty(_savedOperator)) PlayerPrefs.DeleteKey(StudioBootstrap.SelectedOperatorPrefKey);
            else PlayerPrefs.SetString(StudioBootstrap.SelectedOperatorPrefKey, _savedOperator);

            CharacterLoadoutSelectionScreen screen = Object.FindFirstObjectByType<CharacterLoadoutSelectionScreen>();
            if (screen != null) Object.DestroyImmediate(screen.gameObject);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void B1_MapDefinition_SkipsProceduralBuilderAndSuppliesBoundsSpawnsAndObjectives()
        {
            var mapGo = new GameObject("TestMapDef");
            var alphaSpawn = new GameObject("AlphaSpawn").transform;
            alphaSpawn.position = new Vector3(-80f, 2f, -60f);
            var bravoSpawn = new GameObject("BravoSpawn").transform;
            bravoSpawn.position = new Vector3(80f, 2f, 60f);
            var objAnchor = new GameObject("ObjA").transform;
            objAnchor.position = new Vector3(0f, 0f, 0f);

            MapDefinition mapDef = mapGo.AddComponent<MapDefinition>();
            mapDef.ConfigureForTest(
                id: "test_arena",
                name: "Test Arena",
                center: Vector3.zero,
                size: new Vector3(200f, 40f, 160f),
                minY: -12f,
                maxY: 28f,
                alphaSpawns: new[] { alphaSpawn },
                bravoSpawns: new[] { bravoSpawn },
                objectives: new[] { new DominationPointVolume { label = "A", anchor = objAnchor, size = new Vector3(10f, 6f, 10f) } });

            var bootstrapGo = new GameObject("Bootstrap");
            ArenaRuntimeBootstrap bootstrap = bootstrapGo.AddComponent<ArenaRuntimeBootstrap>();
            bootstrap.InitializeLayoutForTest(GameMode.Domination, MapLayout.Full);

            Assert.IsFalse(bootstrap.UsedProceduralBuilder, "ArenaLevelBuilder.Build must not run when MapDefinition exists.");
            Assert.IsNull(GameObject.Find("Arena_Level1_4x_Geometry"));
            Assert.AreEqual(1, bootstrap.AlphaSpawns.Count);
            Assert.AreEqual(1, bootstrap.BravoSpawns.Count);
            Assert.AreEqual(1, bootstrap.CapturePoints.Count);
            Assert.AreEqual(28f, bootstrap.MaxWalkableY, 0.001f);
            Assert.AreEqual(-12f, bootstrap.MinWalkableY, 0.001f);
            Assert.AreEqual(new Vector3(10f, 6f, 10f), bootstrap.GetCapturePointBounds(0).size);
        }

        [Test]
        public void B3_DynamicGrounding_SupportsElevatedFloorAndDeepFloorFromBounds()
        {
            // Elevated platform at y = 20m (above old 13.5m hard-coded ceiling).
            GameObject highFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            highFloor.transform.position = new Vector3(0f, 19.5f, 0f);
            highFloor.transform.localScale = new Vector3(10f, 1f, 10f);

            // Deep floor at y = -9m (below old -5.5m fallback).
            GameObject deepFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deepFloor.transform.position = new Vector3(30f, -9.5f, 0f);
            deepFloor.transform.localScale = new Vector3(10f, 1f, 10f);
            Physics.SyncTransforms();

            Vector3 highResolved = ArenaRuntimeBootstrap.ResolveSafeSpawnPosition(new Vector3(0f, 21f, 0f), maxWalkableY: 26f, minWalkableY: -12f);
            Assert.AreEqual(20f, highResolved.y, 0.1f);

            Vector3 deepResolved = ArenaRuntimeBootstrap.ResolveSafeSpawnPosition(new Vector3(30f, 0f, 0f), maxWalkableY: 26f, minWalkableY: -12f);
            Assert.AreEqual(-9f, deepResolved.y, 0.1f);
        }

        [Test]
        public void B4_B5_B9_StableSlots_HostileTargeting_AndBravoAndFfaScoring()
        {
            var rtGo = new GameObject("MatchRuntime");
            ArenaMatchRuntime runtime = rtGo.AddComponent<ArenaMatchRuntime>();
            runtime.InitializeForModeAndLayout(GameMode.TeamDeathmatch, MapLayout.Full, "arena_city_centre");

            Assert.AreEqual(12, runtime.TdmEngine.SlotCount);

            var alphaGo = new GameObject("AlphaBot");
            alphaGo.transform.position = new Vector3(0f, 0f, 0f);
            alphaGo.AddComponent<CapsuleCollider>().center = Vector3.up * 0.9f;
            BotCombatant alphaBot = alphaGo.AddComponent<BotCombatant>();
            alphaBot.Initialize(slotId: 2, TeamId.Alpha, alphaGo.transform.position, "wpn_ar9_pulse");

            var bravoGo = new GameObject("BravoBot");
            bravoGo.transform.position = new Vector3(0f, 0f, 20f);
            bravoGo.AddComponent<CapsuleCollider>().center = Vector3.up * 0.9f;
            BotCombatant bravoBot = bravoGo.AddComponent<BotCombatant>();
            bravoBot.Initialize(slotId: 10, TeamId.Bravo, bravoGo.transform.position, "wpn_ar9_pulse");
            Physics.SyncTransforms();

            Assert.IsTrue(bravoBot.AcquireBestHostileTargetForTest(GameMode.TeamDeathmatch));
            Assert.AreEqual(2, bravoBot.CurrentTargetSlotId);
            Assert.IsTrue(bravoBot.HasLastKnownTarget);

            // Bravo kills Alpha slot 2 -> Bravo scores using explicit SlotId (no hard-coded slot 7).
            alphaBot.ApplyDamageFromAttacker(120f, attackerSlotId: 10, attackerWeaponId: "wpn_ar9_pulse");
            Assert.AreEqual(1, runtime.TdmEngine.BravoScore);
            Assert.AreEqual(1, runtime.TdmEngine.Slots[10].Kills);
            Assert.AreEqual(1, runtime.TdmEngine.Slots[2].Deaths);

            // FFA (Full 12 slots): bots target any other combatant and score for themselves using explicit SlotIds.
            runtime.InitializeForModeAndLayout(GameMode.FreeForAll, MapLayout.Full, "arena_city_centre");
            Assert.AreEqual(12, runtime.FfaEngine.SlotCount);
            Assert.IsTrue(alphaBot.AcquireBestHostileTargetForTest(GameMode.FreeForAll));
            bravoBot.ApplyDamageFromAttacker(150f, attackerSlotId: 2, attackerWeaponId: "wpn_ar9_pulse");
            Assert.AreEqual(1, runtime.FfaEngine.Slots[2].Kills);
            Assert.AreEqual(1, runtime.FfaEngine.Slots[10].Deaths);
        }

        [Test]
        public void B8_LocalPlayerInvincible_DefaultsFalse()
        {
            Assert.IsFalse(_savedInvincible, "ArenaMatchRuntime.LocalPlayerInvincible must default to false.");

            ArenaMatchRuntime.LocalPlayerInvincible = false;
            var rtGo = new GameObject("MatchRuntime");
            ArenaMatchRuntime runtime = rtGo.AddComponent<ArenaMatchRuntime>();
            runtime.InitializeForModeAndLayout(GameMode.TeamDeathmatch, MapLayout.Core, "arena_foundry");

            runtime.ApplyLocalDamage(25f, attackerSlotId: 5, attackerWeaponId: "wpn_ar9_pulse");
            Assert.AreEqual(75f, runtime.LocalHealth, 0.001f);

            runtime.ApplyLocalDamage(100f, attackerSlotId: 5, attackerWeaponId: "wpn_ar9_pulse");
            Assert.AreEqual(1, runtime.TdmEngine.BravoScore);
        }

        [Test]
        public void B11_SpawnProtection_BlocksDamageAndEndsOnFire()
        {
            var rtGo = new GameObject("MatchRuntime");
            ArenaMatchRuntime runtime = rtGo.AddComponent<ArenaMatchRuntime>();
            runtime.InitializeForModeAndLayout(GameMode.TeamDeathmatch, MapLayout.Core, "arena_foundry");
            ArenaMatchRuntime.LocalPlayerInvincible = false;

            runtime.ActivateLocalSpawnProtection();
            Assert.AreEqual(1.5f, runtime.LocalSpawnProtectionRemaining, 0.001f);
            runtime.ApplyLocalDamage(50f, attackerSlotId: 4);
            Assert.AreEqual(100f, runtime.LocalHealth, 0.001f, "Spawn protection must absorb damage.");

            var playerGo = new GameObject("Local_Player");
            ArenaFirstPersonController fps = playerGo.AddComponent<ArenaFirstPersonController>();
            fps.EnsureInitialized();
            fps.FireActiveWeaponOnceForTest(ignoreSpread: true);

            Assert.IsFalse(runtime.IsLocalSpawnProtected, "Firing must immediately cancel spawn protection.");
        }

        [Test]
        public void Sprint_AutoTriggersAtFullForward_AndCancelsOnAimOrFire()
        {
            var playerGo = new GameObject("Local_Player");
            ArenaFirstPersonController fps = playerGo.AddComponent<ArenaFirstPersonController>();
            fps.EnsureInitialized();

            Assert.AreEqual(7.0f, fps.CurrentMoveSpeed, 0.001f);

            fps.UpdateSprintState(forwardInput: 1.0f, isAiming: false, firedThisFrame: false);
            Assert.IsTrue(fps.IsSprinting);
            Assert.AreEqual(9.5f, fps.CurrentMoveSpeed, 0.001f);

            // Aiming cancels sprint immediately.
            fps.StepAdsForTest(aiming: true, deltaTime: 0.05f);
            Assert.IsFalse(fps.IsSprinting);
            Assert.AreEqual(7.0f, fps.CurrentMoveSpeed, 0.001f);

            // Re-engage sprint then fire: firing cancels sprint immediately.
            fps.StepAdsForTest(aiming: false, deltaTime: 0.05f);
            fps.UpdateSprintState(forwardInput: 1.0f, isAiming: false, firedThisFrame: false);
            Assert.IsTrue(fps.IsSprinting);
            fps.FireActiveWeaponOnceForTest(ignoreSpread: true);
            Assert.IsFalse(fps.IsSprinting);
            Assert.AreEqual(7.0f, fps.CurrentMoveSpeed, 0.001f);
        }

        [Test]
        public void B14_ModeScreen_SupportsFoundryAndCityCentre_CoreAndFull_WithWarfrontDisabled()
        {
            CharacterLoadoutSelectionScreen.Open(GameMode.TeamDeathmatch);
            CharacterLoadoutSelectionScreen screen = Object.FindFirstObjectByType<CharacterLoadoutSelectionScreen>();
            Assert.IsNotNull(screen);

            Assert.IsFalse(screen.IsWarfrontEnabled, "Warfront must stay disabled in UI until Phase 6.");

            screen.SelectMap("arena_city_centre");
            screen.SelectLayout(MapLayout.Full);
            Assert.AreEqual("arena_city_centre", screen.SelectedMapId);
            Assert.AreEqual(MapLayout.Full, screen.SelectedLayout);
            Assert.AreEqual("arena_city_centre", PlayerPrefs.GetString(StudioBootstrap.SelectedMapIdPrefKey));
            Assert.AreEqual((int)MapLayout.Full, PlayerPrefs.GetInt(StudioBootstrap.SelectedMapLayoutPrefKey));

            // Attempt selecting Warfront should be ignored.
            screen.SelectLayout(MapLayout.Warfront);
            Assert.AreEqual(MapLayout.Full, screen.SelectedLayout);

            // Foundry training map remains selectable.
            screen.SelectMap("arena_foundry");
            Assert.AreEqual("arena_foundry", screen.SelectedMapId);
        }
    }
}
