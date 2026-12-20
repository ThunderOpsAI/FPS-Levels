using FPS.Core.Catalog;
using FPS.Core.Match;
using FPS.Core.Models;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VanguardBreach.View.Integration.Ads;
using VanguardBreach.View.UI;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Boot flow for the available operator and weapon choices. Vanguard is the only
    /// selectable operator until the remaining operator models are ready.
    /// </summary>
    public sealed class CharacterLoadoutSelectionScreen : MonoBehaviour
    {
        private const string StoryScene = "Story01_BreachDrill";
        private const string MultiplayerScene = "MainScene";
        private static readonly string[] PrimaryWeaponIds =
        {
            "wpn_ar9_pulse", "wpn_vectork_smg", "wpn_breacher12_shotgun",
            "wpn_longbow_rail", "wpn_thumper_plasma"
        };
        private static readonly string[] PrimaryWeaponNames =
        {
            "AR-9 PULSE RIFLE", "VECTOR-K SMG", "BREACHER-12", "LONGBOW RAILGUN", "THUMPER GL"
        };

        private readonly DefaultCatalogRegistry _catalog = new DefaultCatalogRegistry();
        private readonly IAdService _adService = new NoOpAdService();
        private GameMode _mode;
        private GameMode _lastMultiplayerMode = GameMode.TeamDeathmatch;
        private int _storyMissionIndex;
        private int _weaponIndex;
        private TMP_Text _modeText;
        private TMP_Text _weaponText;
        private TMP_Text _statusText;
        private Image _dmgBarFill;
        private Image _rateBarFill;
        private Image _rangeBarFill;
        private Image _accuracyBarFill;
        private Image _recoilBarFill;
        private Image _magBarFill;
        private TMP_Text _dmgValueText;
        private TMP_Text _rateValueText;
        private TMP_Text _rangeValueText;
        private TMP_Text _accuracyValueText;
        private TMP_Text _recoilValueText;
        private TMP_Text _magValueText;
        private Button _missionButton;
        private TMP_Text _missionButtonLabel;
        private Button _storyButton;
        private Button _multiplayerButton;

        public GameMode SelectedMode => _mode;

        public static void Open(GameMode initialMode)
        {
            CharacterLoadoutSelectionScreen existing = FindFirstObjectByType<CharacterLoadoutSelectionScreen>();
            if (existing != null)
            {
                existing.SetMode(initialMode);
                return;
            }

            var screenObject = new GameObject("CharacterLoadoutSelection", typeof(CharacterLoadoutSelectionScreen));
            screenObject.GetComponent<CharacterLoadoutSelectionScreen>().Build(initialMode);
        }

        private void Build(GameMode initialMode)
        {
            _mode = initialMode;
            if (initialMode != GameMode.Story)
            {
                _lastMultiplayerMode = initialMode;
            }
            _storyMissionIndex = Mathf.Clamp(PlayerPrefs.GetInt(StudioBootstrap.SelectedStoryMissionIndexPrefKey, 0), 0, 1);
            _weaponIndex = Mathf.Max(0, System.Array.IndexOf(PrimaryWeaponIds,
                PlayerPrefs.GetString(StudioBootstrap.SelectedPrimaryWeaponPrefKey, PrimaryWeaponIds[0])));

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 100;
            gameObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920f, 1080f);
            GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            Image backdrop = MakeImage("Backdrop", transform, new Color(0.015f, 0.025f, 0.04f, 0.98f),
                Vector2.zero, Vector2.one);
            backdrop.raycastTarget = true;

            MakeText("Eyebrow", transform, "VANGUARD BREACH     /     OPERATOR CONFIGURATION", 22,
                new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.96f), new Color(0.25f, 0.78f, 1f), TextAlignmentOptions.Left);
            MakeText("Title", transform, "SELECT YOUR OPERATOR", 48,
                new Vector2(0.06f, 0.77f), new Vector2(0.94f, 0.88f), Color.white, TextAlignmentOptions.Left);
            _modeText = MakeText("ModeLabel", transform, "", 22,
                new Vector2(0.06f, 0.68f), new Vector2(0.53f, 0.75f), Color.white, TextAlignmentOptions.Left);

            _missionButton = MakeButton("StoryMissionToggle", transform, "MISSION 01", new Vector2(0.54f, 0.68f), new Vector2(0.65f, 0.75f), ToggleStoryMission);
            _missionButtonLabel = _missionButton.GetComponentInChildren<TMP_Text>();
            _storyButton = MakeButton("StoryMode", transform, "SOLO / STORY", new Vector2(0.66f, 0.68f), new Vector2(0.79f, 0.75f), () => SetMode(GameMode.Story));
            _multiplayerButton = MakeButton("MultiplayerMode", transform, "MULTIPLAYER", new Vector2(0.80f, 0.68f), new Vector2(0.94f, 0.75f), () => SetMode(_lastMultiplayerMode));

            MakeText("RosterHeader", transform, "AVAILABLE OPERATORS", 18,
                new Vector2(0.06f, 0.59f), new Vector2(0.68f, 0.64f), new Color(0.54f, 0.67f, 0.76f), TextAlignmentOptions.Left);

            // 3D Operator Turntable Showcase (Right Panel)
            MakeImage("ShowcasePanel", transform, new Color(0.02f, 0.04f, 0.07f, 0.92f),
                new Vector2(0.70f, 0.17f), new Vector2(0.94f, 0.64f));
            var showcaseGo = new GameObject("OperatorTurntableView", typeof(RectTransform), typeof(RawImage));
            showcaseGo.transform.SetParent(transform, false);
            RectTransform showcaseRt = showcaseGo.GetComponent<RectTransform>();
            showcaseRt.anchorMin = new Vector2(0.705f, 0.22f);
            showcaseRt.anchorMax = new Vector2(0.935f, 0.635f);
            showcaseRt.offsetMin = Vector2.zero;
            showcaseRt.offsetMax = Vector2.zero;
            OperatorShowcasePreview.Attach(showcaseGo.GetComponent<RawImage>());
            MakeText("TurntableHint", transform, "DRAG TO ORBIT  //  VANGUARD", 14,
                new Vector2(0.70f, 0.175f), new Vector2(0.94f, 0.215f), new Color(0.45f, 0.72f, 0.88f), TextAlignmentOptions.Center);

            // Operator Cards (Left 4-column grid)
            MakeCard("VanguardCard", transform, "VANGUARD\nASSAULT / ENTRY\nSELECTED", new Vector2(0.06f, 0.40f), new Vector2(0.205f, 0.57f), true);
            MakeCard("PhantomCard", transform, "PHANTOM\nRECON / FLANKER\nLOCKED", new Vector2(0.22f, 0.40f), new Vector2(0.365f, 0.57f), false);
            MakeCard("AegisCard", transform, "AEGIS\nHEAVY / ANCHOR\nLOCKED", new Vector2(0.38f, 0.40f), new Vector2(0.525f, 0.57f), false);
            MakeCard("PulseCard", transform, "PULSE\nCOMBAT MEDIC\nLOCKED", new Vector2(0.54f, 0.40f), new Vector2(0.68f, 0.57f), false);

            MakeText("AbilitySummary", transform, "TACTICAL ABILITY:  BREACH CHARGE  //  KINETIC ENTRY & STUN", 16,
                new Vector2(0.06f, 0.335f), new Vector2(0.68f, 0.385f), new Color(0.25f, 0.78f, 1f), TextAlignmentOptions.Left);

            MakeText("LoadoutHeader", transform, "PRIMARY WEAPON", 18,
                new Vector2(0.06f, 0.27f), new Vector2(0.30f, 0.32f), new Color(0.54f, 0.67f, 0.76f), TextAlignmentOptions.Left);
            MakeButton("PreviousWeapon", transform, "PREV", new Vector2(0.06f, 0.18f), new Vector2(0.11f, 0.26f), () => CycleWeapon(-1));
            _weaponText = MakeText("WeaponName", transform, "", 24,
                new Vector2(0.12f, 0.18f), new Vector2(0.38f, 0.26f), Color.white, TextAlignmentOptions.Center);
            MakeButton("NextWeapon", transform, "NEXT", new Vector2(0.39f, 0.18f), new Vector2(0.44f, 0.26f), () => CycleWeapon(1));

            // Weapon Stat Bars (ROF, DMG, RANGE, ACCURACY, RECOIL, MAG SIZE)
            CreateStatBar("DmgStat", "DMG", new Vector2(0.47f, 0.245f), new Vector2(0.68f, 0.275f), out _dmgBarFill, out _dmgValueText);
            CreateStatBar("RateStat", "ROF", new Vector2(0.47f, 0.210f), new Vector2(0.68f, 0.240f), out _rateBarFill, out _rateValueText);
            CreateStatBar("RangeStat", "RANGE", new Vector2(0.47f, 0.175f), new Vector2(0.68f, 0.205f), out _rangeBarFill, out _rangeValueText);
            CreateStatBar("AccuracyStat", "ACCURACY", new Vector2(0.71f, 0.245f), new Vector2(0.92f, 0.275f), out _accuracyBarFill, out _accuracyValueText);
            CreateStatBar("RecoilStat", "RECOIL", new Vector2(0.71f, 0.210f), new Vector2(0.92f, 0.240f), out _recoilBarFill, out _recoilValueText);
            CreateStatBar("MagStat", "MAG SIZE", new Vector2(0.71f, 0.175f), new Vector2(0.92f, 0.205f), out _magBarFill, out _magValueText);

            MakeText("Sidearm", transform, "SIDEARM:  KESTREL .44  //  DEFAULT", 18,
                new Vector2(0.06f, 0.105f), new Vector2(0.68f, 0.155f), new Color(0.72f, 0.78f, 0.82f), TextAlignmentOptions.Left);
            _statusText = MakeText("Status", transform, "", 18,
                new Vector2(0.06f, 0.04f), new Vector2(0.60f, 0.09f), new Color(1f, 0.52f, 0.4f), TextAlignmentOptions.Left);
            MakeButton("Back", transform, "BACK", new Vector2(0.72f, 0.04f), new Vector2(0.82f, 0.12f), () => Destroy(gameObject));
            MakeButton("RewardedAd", transform, "SUPPLY AD", new Vector2(0.60f, 0.04f), new Vector2(0.71f, 0.12f), RequestRewardedSupplyAd);
            MakeButton("Continue", transform, "DEPLOY", new Vector2(0.83f, 0.04f), new Vector2(0.94f, 0.12f), Continue);

            UpdateLabels();
        }

        public void SetMode(GameMode mode)
        {
            _mode = mode;
            if (mode != GameMode.Story)
            {
                _lastMultiplayerMode = mode;
            }
            if (_statusText != null)
            {
                _statusText.text = string.Empty;
            }
            UpdateLabels();
        }

        private void ToggleStoryMission()
        {
            _storyMissionIndex = _storyMissionIndex == 0 ? 1 : 0;
            UpdateLabels();
        }

        private void CycleWeapon(int direction)
        {
            _weaponIndex = (_weaponIndex + direction + PrimaryWeaponIds.Length) % PrimaryWeaponIds.Length;
            UpdateLabels();
        }

        private void UpdateLabels()
        {
            bool story = _mode == GameMode.Story;
            _modeText.text = FormatModeLabel(_mode, _storyMissionIndex);
            _weaponText.text = PrimaryWeaponNames[_weaponIndex];
            if (_missionButton != null)
            {
                _missionButton.gameObject.SetActive(story);
            }
            if (_missionButtonLabel != null)
            {
                _missionButtonLabel.text = _storyMissionIndex == 1 ? "MISSION 02" : "MISSION 01";
            }
            SetButtonSelected(_storyButton, story);
            SetButtonSelected(_multiplayerButton, !story);
            UpdateWeaponStatBars();
        }

        private void CreateStatBar(
            string name,
            string label,
            Vector2 min,
            Vector2 max,
            out Image fillImage,
            out TMP_Text valueText)
        {
            var row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(transform, false);
            RectTransform rt = row.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            MakeText("Label", row.transform, label, 13, new Vector2(0f, 0f), new Vector2(0.28f, 1f),
                new Color(0.62f, 0.75f, 0.85f), TextAlignmentOptions.Left);

            MakeImage("Track", row.transform, new Color(0.08f, 0.13f, 0.19f, 0.95f),
                new Vector2(0.30f, 0.22f), new Vector2(0.82f, 0.78f));

            fillImage = MakeImage("Fill", row.transform, new Color(0.22f, 0.76f, 1f, 1f),
                new Vector2(0.30f, 0.22f), new Vector2(0.82f, 0.78f));
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillAmount = 0.5f;

            valueText = MakeText("Value", row.transform, "0", 13, new Vector2(0.84f, 0f), new Vector2(1f, 1f),
                Color.white, TextAlignmentOptions.Right);
        }

        private void UpdateWeaponStatBars()
        {
            if (_dmgBarFill == null || _rateBarFill == null || _rangeBarFill == null ||
                _accuracyBarFill == null || _recoilBarFill == null || _magBarFill == null)
            {
                return;
            }

            string weaponId = PrimaryWeaponIds[_weaponIndex];
            _catalog.TryGetWeapon(weaponId, out WeaponDefinition def);
            WeaponStatReadout readout = WeaponStatPanelFormatter.Format(def);

            _dmgBarFill.fillAmount = readout.DamageNormalized;
            _rateBarFill.fillAmount = readout.RofNormalized;
            _rangeBarFill.fillAmount = readout.RangeNormalized;
            _accuracyBarFill.fillAmount = readout.AccuracyNormalized;
            _recoilBarFill.fillAmount = readout.RecoilNormalized;
            _magBarFill.fillAmount = readout.MagazineSizeNormalized;

            _dmgValueText.text = readout.DamageText;
            _rateValueText.text = readout.RofText;
            _rangeValueText.text = readout.RangeText;
            _accuracyValueText.text = readout.AccuracyText;
            _recoilValueText.text = readout.RecoilText;
            _magValueText.text = readout.MagazineSizeText;
        }

        private void RequestRewardedSupplyAd()
        {
            if (!_adService.IsInitialized)
            {
                _adService.Initialize(hasUserConsent: true);
            }

            _adService.ShowRewardedAd(NoOpAdService.TestRewardedPlacementId, rewarded =>
            {
                if (_statusText != null)
                {
                    _statusText.text = rewarded
                        ? "SUPPLY DROP REWARD GRANTED"
                        : "AD UNAVAILABLE (TEST/NO-OP)";
                }
            });
        }

        private static string FormatModeLabel(GameMode mode, int storyMissionIndex)
        {
            switch (mode)
            {
                case GameMode.Story:
                    return storyMissionIndex == 1
                        ? "MODE   /   SOLO STORY — MISSION 02: SIGNAL BLACKOUT"
                        : "MODE   /   SOLO STORY — MISSION 01: BREACH DRILL";
                case GameMode.FreeForAll:
                    return "MODE   /   FREE-FOR-ALL";
                case GameMode.Domination:
                    return "MODE   /   4v4 DOMINATION";
                default:
                    return "MODE   /   4v4 TEAM DEATHMATCH";
            }
        }

        private void Continue()
        {
            string targetScene = _mode == GameMode.Story && Application.CanStreamedLevelBeLoaded(StoryScene)
                ? StoryScene
                : MultiplayerScene;
            PlayerPrefs.SetInt(StudioBootstrap.SelectedGameModePrefKey, (int)_mode);
            PlayerPrefs.SetInt(StudioBootstrap.SelectedStoryMissionIndexPrefKey, _storyMissionIndex);
            PlayerPrefs.SetString(StudioBootstrap.SelectedOperatorPrefKey, "op_vanguard");
            PlayerPrefs.SetString(StudioBootstrap.SelectedPrimaryWeaponPrefKey, PrimaryWeaponIds[_weaponIndex]);
            PlayerPrefs.SetString(StudioBootstrap.SelectedSidearmPrefKey, "wpn_magnum_sidearm");
            PlayerPrefs.Save();

            if (!Application.CanStreamedLevelBeLoaded(targetScene))
            {
                _statusText.text = $"Selection saved. {targetScene} is missing from Build Settings, so the game cannot continue yet.";
                return;
            }

            if (_mode == GameMode.Story)
            {
                bool isLevel2 = _storyMissionIndex == 1;
                string videoFile = isLevel2 ? "level_2.mp4" : "level_1.mp4";
                string title = isLevel2 ? "MISSION 02: SIGNAL BLACKOUT" : "MISSION 01: BREACH DRILL";
                string subtitle = isLevel2
                    ? "INFILTRATE RELAY ARRAY 09  //  SABOTAGE 3 UPLINK NODES"
                    : "FOUNDRY SECTOR 04  //  BREACH & SECURE 3 CHECKPOINTS";

                CutsceneOverlayPlayer.Play(
                    videoFile,
                    title,
                    subtitle,
                    startMutedForAutoplay: Application.platform == RuntimePlatform.WebGLPlayer,
                    onComplete: () => SceneManager.LoadScene(targetScene));
                return;
            }

            MatchmakingQueueOverlay.StartSearch(
                _mode,
                targetScene,
                "op_vanguard",
                PrimaryWeaponIds[_weaponIndex],
                scene => SceneManager.LoadScene(scene));
        }

        private TMP_Text MakeText(string name, Transform parent, string value, float fontSize,
            Vector2 min, Vector2 max, Color color, TextAlignmentOptions alignment)
        {
            var child = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            child.transform.SetParent(parent, false);
            RectTransform rect = child.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            TMP_Text label = child.GetComponent<TMP_Text>();
            label.text = value;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        private Image MakeImage(string name, Transform parent, Color color, Vector2 min, Vector2 max)
        {
            var child = new GameObject(name, typeof(RectTransform), typeof(Image));
            child.transform.SetParent(parent, false);
            RectTransform rect = child.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = child.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private Button MakeButton(string name, Transform parent, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
        {
            var child = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            child.transform.SetParent(parent, false);
            RectTransform rect = child.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = child.GetComponent<Image>();
            image.color = new Color(0.08f, 0.25f, 0.34f, 1f);
            Button button = child.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            MakeText("Label", child.transform, label, 18, Vector2.zero, Vector2.one, Color.white, TextAlignmentOptions.Center);
            return button;
        }

        private Image MakeCard(string name, Transform parent, string text, Vector2 min, Vector2 max, bool selected)
        {
            var child = new GameObject(name, typeof(RectTransform), typeof(Image));
            child.transform.SetParent(parent, false);
            RectTransform rect = child.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = child.GetComponent<Image>();
            image.color = selected ? new Color(0.05f, 0.30f, 0.42f, 1f) : new Color(0.025f, 0.03f, 0.04f, 1f);
            MakeText("OperatorName", child.transform, text, selected ? 14 : 18,
                selected ? new Vector2(0.04f, 0.02f) : new Vector2(0.06f, 0.05f),
                selected ? new Vector2(0.96f, 0.34f) : new Vector2(0.94f, 0.95f),
                selected ? Color.white : new Color(0.36f, 0.39f, 0.42f), TextAlignmentOptions.Center);
            return image;
        }

        private void AddVanguardPreview(Transform parent)
        {
            Texture2D preview = Resources.Load<Texture2D>("Selection/Vanguard_preview_front");
            if (preview == null)
            {
                return;
            }

            var child = new GameObject("VanguardGeneratedModelPreview", typeof(RectTransform), typeof(RawImage));
            child.transform.SetParent(parent, false);
            RectTransform rect = child.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.12f, 0.38f);
            rect.anchorMax = new Vector2(0.88f, 0.94f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            RawImage image = child.GetComponent<RawImage>();
            image.texture = preview;
            image.color = Color.white;
            image.raycastTarget = false;
            image.uvRect = new Rect(0f, 0f, 1f, 1f);
        }

        private static void SetButtonSelected(Button button, bool selected)
        {
            if (button != null)
            {
                button.GetComponent<Image>().color = selected
                    ? new Color(0.05f, 0.48f, 0.66f, 1f)
                    : new Color(0.08f, 0.25f, 0.34f, 1f);
            }
        }
    }
}
