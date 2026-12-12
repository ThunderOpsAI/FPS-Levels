using FPS.Core.Match;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

        private GameMode _mode;
        private GameMode _lastMultiplayerMode = GameMode.TeamDeathmatch;
        private int _storyMissionIndex;
        private int _weaponIndex;
        private TMP_Text _modeText;
        private TMP_Text _weaponText;
        private TMP_Text _statusText;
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
                new Vector2(0.06f, 0.59f), new Vector2(0.94f, 0.64f), new Color(0.54f, 0.67f, 0.76f), TextAlignmentOptions.Left);

            Image vanguardCard = MakeCard("VanguardCard", transform, "VANGUARD\nASSAULT / ENTRY\nSELECTED - DEFAULT", new Vector2(0.06f, 0.35f), new Vector2(0.27f, 0.57f), true);
            AddVanguardPreview(vanguardCard.transform);
            MakeCard("PhantomCard", transform, "PHANTOM\nRECON / FLANKER\n\nLOCKED", new Vector2(0.29f, 0.35f), new Vector2(0.50f, 0.57f), false);
            MakeCard("AegisCard", transform, "AEGIS\nHEAVY / ANCHOR\n\nLOCKED", new Vector2(0.52f, 0.35f), new Vector2(0.73f, 0.57f), false);
            MakeCard("PulseCard", transform, "PULSE\nCOMBAT MEDIC\n\nLOCKED", new Vector2(0.75f, 0.35f), new Vector2(0.94f, 0.57f), false);

            MakeText("LoadoutHeader", transform, "PRIMARY WEAPON", 18,
                new Vector2(0.06f, 0.26f), new Vector2(0.30f, 0.32f), new Color(0.54f, 0.67f, 0.76f), TextAlignmentOptions.Left);
            MakeButton("PreviousWeapon", transform, "PREV", new Vector2(0.06f, 0.17f), new Vector2(0.11f, 0.25f), () => CycleWeapon(-1));
            _weaponText = MakeText("WeaponName", transform, "", 24,
                new Vector2(0.12f, 0.17f), new Vector2(0.38f, 0.25f), Color.white, TextAlignmentOptions.Center);
            MakeButton("NextWeapon", transform, "NEXT", new Vector2(0.39f, 0.17f), new Vector2(0.44f, 0.25f), () => CycleWeapon(1));
            MakeText("Sidearm", transform, "SIDEARM    KESTREL .44  /  DEFAULT", 18,
                new Vector2(0.50f, 0.17f), new Vector2(0.94f, 0.25f), new Color(0.72f, 0.78f, 0.82f), TextAlignmentOptions.Left);
            MakeText("ModelNote", transform, "VANGUARD IS PLAYABLE  /  IDLE + WALK ANIMATIONS", 16,
                new Vector2(0.06f, 0.10f), new Vector2(0.70f, 0.15f), new Color(1f, 0.72f, 0.3f), TextAlignmentOptions.Left);
            _statusText = MakeText("Status", transform, "", 18,
                new Vector2(0.06f, 0.04f), new Vector2(0.60f, 0.09f), new Color(1f, 0.52f, 0.4f), TextAlignmentOptions.Left);
            MakeButton("Back", transform, "BACK", new Vector2(0.72f, 0.04f), new Vector2(0.82f, 0.12f), () => Destroy(gameObject));
            MakeButton("Continue", transform, "CONTINUE", new Vector2(0.83f, 0.04f), new Vector2(0.94f, 0.12f), Continue);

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
