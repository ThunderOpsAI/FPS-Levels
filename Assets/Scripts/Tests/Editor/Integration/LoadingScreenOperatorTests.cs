using FPS.Core.Match;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VanguardBreach.View.Integration;
using VanguardBreach.View.UI;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class LoadingScreenOperatorTests
    {
        private string _savedOperator;
        private string _savedPrimary;

        [SetUp]
        public void SetUp()
        {
            _savedOperator = PlayerPrefs.GetString(StudioBootstrap.SelectedOperatorPrefKey, string.Empty);
            _savedPrimary = PlayerPrefs.GetString(StudioBootstrap.SelectedPrimaryWeaponPrefKey, string.Empty);
            OperatorShowcasePreview.RegisterLoadingScreenBinder();
        }

        [TearDown]
        public void TearDown()
        {
            MatchmakingQueueOverlay.ClearPendingCoordinator();

            if (string.IsNullOrEmpty(_savedOperator)) PlayerPrefs.DeleteKey(StudioBootstrap.SelectedOperatorPrefKey);
            else PlayerPrefs.SetString(StudioBootstrap.SelectedOperatorPrefKey, _savedOperator);

            if (string.IsNullOrEmpty(_savedPrimary)) PlayerPrefs.DeleteKey(StudioBootstrap.SelectedPrimaryWeaponPrefKey);
            else PlayerPrefs.SetString(StudioBootstrap.SelectedPrimaryWeaponPrefKey, _savedPrimary);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void LoadingScreenOverlay_IsOpaque_DisplaysOperatorAndCleansUpPreviewOnHideAndDestroy()
        {
            var canvasGo = new GameObject("TestLoadingCanvas", typeof(Canvas), typeof(LoadingScreenOverlay));
            LoadingScreenOverlay overlay = canvasGo.GetComponent<LoadingScreenOverlay>();

            overlay.Show("MISSION 01: BREACH DRILL", 0.5f, 0, "op_pulse", "wpn_vectork_smg");

            Assert.IsTrue(overlay.IsVisible);
            Assert.GreaterOrEqual(overlay.BackdropColor.a, 0.99f, "LoadingScreenOverlay backdrop must be fully opaque.");
            Assert.That(overlay.DisplayedOperatorName, Does.Contain("PULSE"));
            Assert.That(overlay.DisplayedWeaponName, Does.Contain("VECTOR-K SMG"));
            Assert.AreEqual(LoadingReconMapMode.StorySixSector, overlay.DisplayedMapMode);
            Assert.AreEqual("50%", overlay.DisplayedProgressPercent);
            Assert.IsNotNull(overlay.ReconMapRoot);
            Assert.IsInstanceOf<OperatorShowcasePreview>(overlay.AttachedPreviewComponent);
            Assert.IsNotNull(GameObject.Find("OperatorShowcaseStage"), "3D OperatorShowcaseStage should exist while visible.");

            var preview = (OperatorShowcasePreview)overlay.AttachedPreviewComponent;
            Assert.IsTrue(preview.HasAttachedWeapon, "Loading screen preview should attach the active 3D firearm.");
            Assert.AreEqual("op_vanguard", preview.ResolvedOperatorPrefabName, "op_pulse should cleanly fall back to op_vanguard.");

            overlay.SetProgress(1f);
            Assert.AreEqual("100%", overlay.DisplayedProgressPercent);
            Assert.AreEqual("DEPLOYMENT READY", overlay.DisplayedStatusText);

            overlay.Hide();
            Assert.IsFalse(overlay.IsVisible);
            Assert.IsNull(overlay.AttachedPreviewComponent);
            Assert.IsNull(GameObject.Find("OperatorShowcaseStage"), "Hide() must clean up OperatorShowcaseStage.");

            overlay.Show("4V4 TEAM DEATHMATCH", 0.8f, 1, "op_phantom", "wpn_ar9_pulse");
            Assert.AreEqual(LoadingReconMapMode.MultiplayerThreeLane, overlay.DisplayedMapMode);
            Assert.IsNotNull(GameObject.Find("OperatorShowcaseStage"));

            Object.DestroyImmediate(canvasGo);
            Assert.IsNull(GameObject.Find("OperatorShowcaseStage"), "OnDestroy() must clean up OperatorShowcaseStage.");
        }

        [Test]
        public void LoadingScreenOverlay_RequireConfirmOnReady_InvokesCallback()
        {
            var canvasGo = new GameObject("TestLoadingConfirmCanvas", typeof(Canvas), typeof(LoadingScreenOverlay));
            LoadingScreenOverlay overlay = canvasGo.GetComponent<LoadingScreenOverlay>();
            bool confirmed = false;

            overlay.Show(
                "OPERATION // FOUNDRY BREACH",
                0.2f,
                0,
                "op_vanguard",
                "wpn_ar9_pulse",
                "SECTOR 01 -> 06",
                requireConfirmOnReady: true,
                onConfirmDeploy: () => confirmed = true);

            Assert.IsFalse(overlay.IsWaitingForConfirm);
            overlay.SetProgress(1f);
            Assert.IsTrue(overlay.IsWaitingForConfirm);
            Assert.IsFalse(confirmed);

            overlay.ConfirmDeploy();
            Assert.IsTrue(confirmed);
            Assert.IsFalse(overlay.IsWaitingForConfirm);

            Object.DestroyImmediate(canvasGo);
        }

        [Test]
        public void OperatorShowcasePreview_SwapsOperators_AttachesWeapons_AndSwitchesFocusModeWithoutLeaks()
        {
            var rawGo = new GameObject("PreviewRawImage", typeof(RectTransform), typeof(RawImage));
            OperatorShowcasePreview preview = OperatorShowcasePreview.Attach(rawGo.GetComponent<RawImage>());

            string[] expectedPrefabs = { "op_vanguard", "op_phantom", "op_aegis", "op_marksman" };
            foreach (string opId in expectedPrefabs)
            {
                preview.SetOperatorAndWeapon(opId, "wpn_longbow_rail");
                Assert.AreEqual(opId, preview.ResolvedOperatorPrefabName, $"Expected prefab '{opId}' to load directly from Resources/Operators/.");
                Assert.IsTrue(preview.HasOperatorInstance);
                Assert.IsTrue(preview.HasAttachedWeapon);
            }

            preview.SetFocusMode(ShowcaseFocusMode.WeaponInspect);
            Assert.AreEqual(ShowcaseFocusMode.WeaponInspect, preview.FocusMode);
            Assert.IsTrue(preview.HasAttachedWeapon);

            preview.SetFocusMode(ShowcaseFocusMode.OperatorFullBody);
            Assert.AreEqual(ShowcaseFocusMode.OperatorFullBody, preview.FocusMode);

            Assert.IsNotNull(preview.PreviewRenderTexture);
            Object.DestroyImmediate(rawGo);
            Assert.IsNull(GameObject.Find("OperatorShowcaseStage"), "Destroying OperatorShowcasePreview must clean up OperatorShowcaseStage.");
        }

        [Test]
        public void LoadingScreenOverlay_HangarHubTitle_DoesNotShowStoryBreachObjective()
        {
            var canvasGo = new GameObject("TestHangarLoadingCanvas", typeof(Canvas), typeof(LoadingScreenOverlay));
            LoadingScreenOverlay overlay = canvasGo.GetComponent<LoadingScreenOverlay>();

            overlay.Show("RETURNING TO HANGAR HUB", 0.5f, 0, "op_vanguard", "wpn_ar9_pulse", "VANGUARD COMMAND  //  2046", false, null);

            Assert.AreEqual(LoadingReconMapMode.HangarHub, overlay.DisplayedMapMode);
            var brief = GameObject.Find("ObjectiveBrief")?.GetComponent<TMPro.TMP_Text>();
            Assert.IsNotNull(brief);
            Assert.That(brief.text, Does.Not.Contain("Breach Entry Trench"));
            Assert.That(brief.text, Does.Contain("Hangar Lobby"));

            Object.DestroyImmediate(canvasGo);
        }

        [Test]
        public void MatchmakingQueueOverlay_IsOpaque_TintsOperatorAccentAndCleansUpOnDestroy()
        {
            MatchmakingQueueOverlay overlay = MatchmakingQueueOverlay.StartSearch(
                GameMode.TeamDeathmatch,
                "MainScene",
                "op_aegis",
                "wpn_breacher12_shotgun",
                null);

            Assert.IsNotNull(overlay);
            Assert.GreaterOrEqual(overlay.BackdropColor.a, 0.99f, "MatchmakingQueueOverlay backdrop must be fully opaque.");
            Assert.IsNotNull(overlay.ShowcasePreview);
            Assert.IsTrue(overlay.ShowcasePreview.HasAttachedWeapon);
            Assert.AreEqual("op_aegis", overlay.ShowcasePreview.ResolvedOperatorPrefabName);
            Assert.That(overlay.DisplayedOperatorLabel, Does.Contain("AEGIS"));
            Assert.That(overlay.DisplayedOperatorLabel, Does.Contain("BREACHER-12"));

            ColorUtility.TryParseHtmlString("#F59E0B", out Color aegisAccent);
            Assert.AreEqual(aegisAccent, overlay.ShowcasePreview.CurrentAccentColor);
            Assert.IsNotNull(GameObject.Find("OperatorShowcaseStage"));

            Object.DestroyImmediate(overlay.gameObject);
            Assert.IsNull(GameObject.Find("OperatorShowcaseStage"), "MatchmakingQueueOverlay destroy must clean up OperatorShowcaseStage.");
        }
    }
}
