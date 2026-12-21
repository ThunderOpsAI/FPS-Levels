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
            Assert.IsInstanceOf<OperatorShowcasePreview>(overlay.AttachedPreviewComponent);
            Assert.IsNotNull(GameObject.Find("OperatorShowcaseStage"), "3D OperatorShowcaseStage should exist while visible.");

            overlay.Hide();
            Assert.IsFalse(overlay.IsVisible);
            Assert.IsNull(overlay.AttachedPreviewComponent);
            Assert.IsNull(GameObject.Find("OperatorShowcaseStage"), "Hide() must clean up OperatorShowcaseStage.");

            overlay.Show("RELOADING...", 0.8f, 1, "op_phantom", "wpn_ar9_pulse");
            Assert.IsNotNull(GameObject.Find("OperatorShowcaseStage"));

            Object.DestroyImmediate(canvasGo);
            Assert.IsNull(GameObject.Find("OperatorShowcaseStage"), "OnDestroy() must clean up OperatorShowcaseStage.");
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
