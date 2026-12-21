using FPS.Core.Match;
using FPS.Core.Meta;
using FPS.Core.Models;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration
{
    [TestFixture]
    public sealed class CharacterLoadoutSelectionScreenTests
    {
        private string _savedProfileJson;
        private string _savedOperator;
        private string _savedPrimary;

        [SetUp]
        public void SetUp()
        {
            _savedProfileJson = PlayerPrefs.GetString(PlayerProfileStore.ProfileJsonPrefKey, string.Empty);
            _savedOperator = PlayerPrefs.GetString(StudioBootstrap.SelectedOperatorPrefKey, string.Empty);
            _savedPrimary = PlayerPrefs.GetString(StudioBootstrap.SelectedPrimaryWeaponPrefKey, string.Empty);

            PlayerPrefs.DeleteKey(PlayerProfileStore.ProfileJsonPrefKey);
            PlayerPrefs.DeleteKey(StudioBootstrap.SelectedOperatorPrefKey);
            PlayerPrefs.DeleteKey(StudioBootstrap.SelectedPrimaryWeaponPrefKey);
        }

        [TearDown]
        public void TearDown()
        {
            CharacterLoadoutSelectionScreen screen = Object.FindFirstObjectByType<CharacterLoadoutSelectionScreen>();
            if (screen != null)
            {
                Object.DestroyImmediate(screen.gameObject);
            }

            if (string.IsNullOrEmpty(_savedProfileJson)) PlayerPrefs.DeleteKey(PlayerProfileStore.ProfileJsonPrefKey);
            else PlayerPrefs.SetString(PlayerProfileStore.ProfileJsonPrefKey, _savedProfileJson);

            if (string.IsNullOrEmpty(_savedOperator)) PlayerPrefs.DeleteKey(StudioBootstrap.SelectedOperatorPrefKey);
            else PlayerPrefs.SetString(StudioBootstrap.SelectedOperatorPrefKey, _savedOperator);

            if (string.IsNullOrEmpty(_savedPrimary)) PlayerPrefs.DeleteKey(StudioBootstrap.SelectedPrimaryWeaponPrefKey);
            else PlayerPrefs.SetString(StudioBootstrap.SelectedPrimaryWeaponPrefKey, _savedPrimary);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void OperatorSelection_RequiredInSoloAndMultiplayer_UpdatesAccentAndPersists()
        {
            CharacterLoadoutSelectionScreen.Open(GameMode.Story);
            CharacterLoadoutSelectionScreen screen = Object.FindFirstObjectByType<CharacterLoadoutSelectionScreen>();
            Assert.IsNotNull(screen);

            Assert.IsFalse(screen.HasExplicitOperatorSelection);
            Assert.IsFalse(screen.IsDeployEnabled, "DEPLOY must be disabled until an operator is explicitly picked in Solo.");

            screen.SetMode(GameMode.TeamDeathmatch);
            Assert.IsFalse(screen.IsDeployEnabled, "DEPLOY must also be disabled until an operator is picked in Multiplayer.");

            screen.SelectOperator("op_phantom");
            Assert.IsTrue(screen.HasExplicitOperatorSelection);
            Assert.IsTrue(screen.IsDeployEnabled);
            Assert.AreEqual("op_phantom", screen.SelectedOperatorId);
            Assert.AreEqual("op_phantom", PlayerPrefs.GetString(StudioBootstrap.SelectedOperatorPrefKey));
            Assert.AreEqual("op_phantom", PlayerProfileStore.Load().EquippedOperatorId);

            ColorUtility.TryParseHtmlString("#8B5CF6", out Color phantomAccent);
            if (screen.ShowcasePreview != null)
            {
                Assert.AreEqual(phantomAccent, screen.ShowcasePreview.CurrentAccentColor);
            }
        }

        [Test]
        public void Gunsmith_RespectsWeaponLevelUnlockGating_AndPersistsLoadout()
        {
            var profile = new PlayerProfileRecord();
            profile.AddWeaponXp("wpn_ar9_pulse", 0); // Level 1
            PlayerProfileStore.Save(profile);

            CharacterLoadoutSelectionScreen.Open(GameMode.TeamDeathmatch);
            CharacterLoadoutSelectionScreen screen = Object.FindFirstObjectByType<CharacterLoadoutSelectionScreen>();
            screen.SetActiveTab(true);
            screen.SelectPrimaryWeapon("wpn_ar9_pulse");

            // Level 1: optic_holo_reflex (index 1) is unlocked and equips
            Assert.IsTrue(screen.TryCycleOrEquipAttachment(ModSlotType.Optic, 1));
            Assert.That(screen.GetAttachmentStatusText(ModSlotType.Optic), Does.Contain("EQUIPPED"));

            // Level 1: Signature mod (requires Level 10) is locked and must NOT equip
            Assert.IsFalse(screen.TryCycleOrEquipAttachment(ModSlotType.Signature, 1));
            Assert.That(screen.GetAttachmentStatusText(ModSlotType.Signature), Does.Contain("LOCKED (LVL 10)"));
            Assert.AreEqual(string.Empty, PlayerProfileStore.Load().GetEquippedMod("wpn_ar9_pulse", ModSlotType.Signature));

            // Cycle Melee, Grenade, Tactical and verify persistence
            screen.CycleMelee(1);
            screen.CycleGrenade(1);
            screen.CycleTactical(1);

            PlayerProfileRecord reloaded = PlayerProfileStore.Load();
            Assert.AreNotEqual("mel_arc_tomahawk", reloaded.EquippedMeleeId);
            Assert.AreNotEqual("gren_splitcore_bloom", reloaded.EquippedGrenadeId);
            Assert.AreNotEqual("tac_viper_lattice", reloaded.EquippedTacticalId);
        }
    }
}
