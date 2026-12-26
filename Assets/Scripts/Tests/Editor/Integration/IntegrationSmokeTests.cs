using System.IO;
using System.Threading.Tasks;
using FPS.Core.Match;
using FPS.Core.Models;
using FPS.Online.Matchmaking;
using NUnit.Framework;
using Studio.Core.Ads;
using Studio.Core.Billing;
using Studio.Core.Firebase;
using Studio.Core.Foundation;
using Studio.Core.PlayGames;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VanguardBreach.Editor;
using VanguardBreach.View.Art;
using VanguardBreach.View.Feel;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    public sealed class IntegrationSmokeTests
    {
        [TearDown]
        public void TearDown()
        {
            ServiceLocator.Reset();
        }

        private static void AssertColorApproximately(Color expected, Color actual)
        {
            const float tolerance = 0.001f;
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(tolerance));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(tolerance));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(tolerance));
            Assert.That(actual.a, Is.EqualTo(expected.a).Within(tolerance));
        }

        [Test]
        public void StudioBootstrap_RegistersAllStudioServicesAndGathersConsent()
        {
            var go = new GameObject("TestBootstrap");
            try
            {
                StudioBootstrap bootstrap = go.AddComponent<StudioBootstrap>();
                Task<bool> initTask = bootstrap.InitializeServicesAsync(useMemorySave: true);
                Assert.IsTrue(initTask.GetAwaiter().GetResult());
                Assert.IsTrue(bootstrap.ServicesReady);

                Assert.IsNotNull(ServiceLocator.Get<ISaveService>());
                Assert.IsNotNull(ServiceLocator.Get<IAudioService>());
                Assert.IsNotNull(ServiceLocator.Get<IBillingService>());
                Assert.IsNotNull(ServiceLocator.Get<IAdsService>());
                Assert.IsNotNull(ServiceLocator.Get<IFirebaseService>());
                Assert.IsNotNull(ServiceLocator.Get<IPlayGamesService>());

                IAdsService ads = ServiceLocator.Get<IAdsService>();
                Assert.IsTrue(ads.CanRequestAds);
                Assert.IsNotNull(bootstrap.LoadedHudProfile);
                Assert.IsNotNull(bootstrap.ProgressionService);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void VanguardTdmDirector_WiresCoreOnlineArtFeelAndUiEndToEnd()
        {
            ServiceLocator.Register<ISaveService>(new MemorySaveService());
            ServiceLocator.Register<IAudioService>(new MockAudioService());

            var go = new GameObject("TestTdmDirector");
            try
            {
                VanguardTdmDirector director = go.AddComponent<VanguardTdmDirector>();
                director.InitializeOfflineMatch(
                    operatorId: "op_vanguard",
                    primaryWeaponId: "wpn_ar9_pulse",
                    skinTier: MasterySkinTier.GodfallGold,
                    equippedModIds: new[] { "sig_ar9_ricochet" });

                Assert.AreEqual(10, director.Catalog.GetAllOperators().Count);
                Assert.AreEqual(14, director.Catalog.GetAllWeapons().Count); // 6 MVP + 8 P1 Round 3 weapons
                Assert.AreEqual(SignatureBehavior.RicochetOnce, director.ResolvedWeaponStats.ActiveSignatureBehavior);

                Assert.IsTrue(director.BackfillCoordinator.IsFull4v4());
                Assert.AreEqual(1, director.BackfillCoordinator.GetTeamHumanCount(FPS.Online.Matchmaking.BotBackfillCoordinator.TeamAlpha)
                                    + director.BackfillCoordinator.GetTeamHumanCount(FPS.Online.Matchmaking.BotBackfillCoordinator.TeamBravo));

                Assert.IsNotNull(director.ActiveWeaponMaterial);
                Assert.IsNotNull(director.ActiveBarrierMaterial);
                Assert.IsNotNull(director.ActiveSilhouetteMaterial);
                Assert.IsNotNull(director.HudRefs);
                Assert.AreEqual(9, director.HudRefs.Widgets.Count);

                director.RecordEliminationAndSyncHud(0, 4, "wpn_ar9_pulse", isHeadshot: true, isSignatureKill: true);
                Assert.AreEqual(1, director.MatchEngine.AlphaScore);
                Assert.IsTrue(director.HudRefs.ScoreBarText.text.Contains("ALPHA 1"));
                Assert.AreEqual(HitmarkerKind.Headshot, director.HudRefs.CombatJuiceFeedback.ActiveHitmarker);

                director.Dispose();
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void BootScene_ExistsAndIsBuildIndexZero()
        {
            if (!File.Exists(BootSceneGenerator.BootScenePath))
            {
                BootSceneGenerator.GenerateBootSceneAndBuildSettings();
            }

            Assert.IsTrue(File.Exists(BootSceneGenerator.BootScenePath));
            Assert.GreaterOrEqual(EditorBuildSettings.scenes.Length, 1);
            Assert.AreEqual(BootSceneGenerator.BootScenePath, EditorBuildSettings.scenes[0].path);
            Assert.IsTrue(EditorBuildSettings.scenes[0].enabled);
        }

        [Test]
        public void BootScene_ButtonsSerializePersistentListeners_IncludingSoloStoryMode()
        {
            BootSceneGenerator.GenerateBootSceneAndBuildSettings();
            EditorSceneManager.OpenScene(BootSceneGenerator.BootScenePath, OpenSceneMode.Single);

            (string ButtonName, string MethodName)[] expectedButtons =
            {
                ("Btn_PlaySoloStory", nameof(StudioBootstrap.LaunchStoryMode)),
                ("Btn_PlayBotTdm", nameof(StudioBootstrap.LaunchBotTdmArena)),
                ("Btn_PlayBotFFA", nameof(StudioBootstrap.LaunchBotFreeForAllArena)),
                ("Btn_PlayBotDomination", nameof(StudioBootstrap.LaunchBotDominationArena)),
                ("Btn_PrivacyOptions", nameof(StudioBootstrap.OpenPrivacyOptionsForm))
            };

            foreach ((string btnName, string methodName) in expectedButtons)
            {
                GameObject btnGo = GameObject.Find(btnName);
                Assert.IsNotNull(btnGo, "Expected button on BootHubCanvas: " + btnName);
                Button btn = btnGo.GetComponent<Button>();
                Assert.IsNotNull(btn, "Expected Button component on: " + btnName);
                Assert.AreEqual(1, btn.onClick.GetPersistentEventCount(),
                    "Expected serialized persistent onClick listener on: " + btnName);
                Assert.IsInstanceOf<StudioBootstrap>(btn.onClick.GetPersistentTarget(0),
                    "Expected StudioBootstrap target on: " + btnName);
                Assert.AreEqual(methodName, btn.onClick.GetPersistentMethodName(0),
                    "Expected bound method on: " + btnName);
            }

            Button soloButton = GameObject.Find("Btn_PlaySoloStory").GetComponent<Button>();
            var bootstrap = (StudioBootstrap)soloButton.onClick.GetPersistentTarget(0);
            bootstrap.LaunchStoryMode();

            CharacterLoadoutSelectionScreen screen = Object.FindFirstObjectByType<CharacterLoadoutSelectionScreen>();
            try
            {
                Assert.IsNotNull(screen, "Expected LaunchStoryMode to open CharacterLoadoutSelectionScreen.");
                Assert.AreEqual(GameMode.Story, screen.SelectedMode);
            }
            finally
            {
                if (screen != null)
                {
                    Object.DestroyImmediate(screen.gameObject);
                }
            }
        }

        [Test]
        public void OperatorViewLoader_SpawnsPlaceholderWithTrimAndNameplateWhenPrefabMissing_AndSwitchesTeams()
        {
            FPS.Core.Catalog.OperatorRegistry registry = OperatorCatalogLoader.LoadOrDefault(out bool loadedFromDisk);
            Assert.IsTrue(loadedFromDisk, "Expected operators.json to load from StreamingAssets.");
            Assert.AreEqual(10, registry.Count);

            OperatorCharacterInstance instance = OperatorViewLoader.SpawnOperator(
                registry,
                "op_commander",
                TeamAffiliation.Alpha,
                customPrefabResolver: _ => null);

            try
            {
                Assert.IsNotNull(instance);
                Assert.IsTrue(instance.IsPlaceholderRig);
                Assert.AreEqual("op_commander", instance.Definition.Id);
                Assert.AreEqual(TeamAffiliation.Alpha, instance.Team);
                Assert.IsNotNull(instance.BodyRenderer);
                Assert.IsNotNull(instance.TrimBandRenderer);
                Assert.IsNotNull(instance.NameplateText);
                Assert.IsTrue(instance.NameplateText.text.Contains("Spec-Ops Commander"));
                Assert.IsTrue(instance.NameplateText.text.Contains("ALPHA"));
                Assert.AreEqual(TeamColorTrimApplier.AlphaCobaltBlue, instance.TrimController.ActiveTrimColor);

                // Verify single spawned model switches cleanly to Bravo Crimson Amber
                instance.SetTeam(TeamAffiliation.Bravo);
                Assert.AreEqual(TeamAffiliation.Bravo, instance.Team);
                Assert.IsTrue(instance.NameplateText.text.Contains("BRAVO"));
                Assert.AreEqual(TeamColorTrimApplier.BravoCrimsonAmber, instance.TrimController.ActiveTrimColor);

                var trimBlock = new MaterialPropertyBlock();
                instance.TrimBandRenderer.GetPropertyBlock(trimBlock, 0);
                AssertColorApproximately(TeamColorTrimApplier.BravoCrimsonAmber, trimBlock.GetColor(TacticalShaderIds.TeamAccent));
            }
            finally
            {
                if (instance != null)
                {
                    Object.DestroyImmediate(instance.gameObject);
                }
            }
        }

        [Test]
        public void OperatorViewLoader_UsesCustomPrefabWhenPresentAndAppliesTeamTrimSlot()
        {
            FPS.Core.Catalog.OperatorRegistry registry = OperatorCatalogLoader.LoadOrDefault();
            var fakePrefab = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Shader litShader = TacticalShaderIds.FindUrpShaderOrFallback(TacticalShaderIds.UrpLitFallbackShaderName);
            Material bodyMat = new Material(litShader) { name = "BodyMat" };
            Material trimMat = new Material(litShader) { name = "TrimMat" };
            fakePrefab.GetComponent<Renderer>().sharedMaterials = new[] { bodyMat, trimMat };

            OperatorCharacterInstance instance = null;
            try
            {
                instance = OperatorViewLoader.SpawnOperator(
                    registry,
                    "op_mercenary",
                    TeamAffiliation.Bravo,
                    customPrefabResolver: path => path == "Operators/op_mercenary" ? fakePrefab : null);

                Assert.IsNotNull(instance);
                Assert.IsFalse(instance.IsPlaceholderRig);
                Assert.AreEqual(TeamAffiliation.Bravo, instance.Team);
                Assert.AreEqual(1, instance.TrimController.TrimMaterialSlot);

                var bravoBlock = new MaterialPropertyBlock();
                instance.BodyRenderer.GetPropertyBlock(bravoBlock, 1);
                AssertColorApproximately(TeamColorTrimApplier.BravoCrimsonAmber, bravoBlock.GetColor(TacticalShaderIds.TeamAccent));
            }
            finally
            {
                if (instance != null)
                {
                    Object.DestroyImmediate(instance.gameObject);
                }

                Object.DestroyImmediate(fakePrefab);
                Object.DestroyImmediate(bodyMat);
                Object.DestroyImmediate(trimMat);
            }
        }

        [Test]
        public void EquipmentPrefabs_AllFourteenLoadFromResources_AndFallbackOperatorUsesVanguardPrefab()
        {
            var catalog = new FPS.Core.Catalog.DefaultCatalogRegistry();
            foreach (EquipmentDefinition item in catalog.GetAllEquipment())
            {
                GameObject prefab = Resources.Load<GameObject>(item.PrefabPath);
                Assert.IsNotNull(prefab, $"Missing equipment prefab at Resources/{item.PrefabPath}");
            }

            OperatorCharacterInstance enemyInstance = null;
            try
            {
                enemyInstance = OperatorViewLoader.SpawnOperator(
                    catalog.Operators,
                    "op_mercenary",
                    TeamAffiliation.Bravo);

                Assert.IsNotNull(enemyInstance);
                Assert.IsFalse(enemyInstance.IsPlaceholderRig, "Enemy bots should resolve to op_vanguard prefab, not placeholder rig.");
                Assert.Less(enemyInstance.TrimBandRenderer.transform.lossyScale.x, 1.0f,
                    "VanguardTeamTrim must compensate for Vanguard_Humanoid 100x FBX armature bone scale.");
            }
            finally
            {
                if (enemyInstance != null)
                {
                    Object.DestroyImmediate(enemyInstance.gameObject);
                }
            }
        }
    }
}
