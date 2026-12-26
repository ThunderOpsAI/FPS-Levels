using System;
using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Combat;
using FPS.Core.Match;
using FPS.Core.Meta;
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
    /// Boot flow for required Operator Selection (4 unlocked core operators) and
    /// CoD-style Loadout & Gunsmith configuration (Primary, Sidearm, Melee, Grenade, Tactical,
    /// Weapon Level/XP, and 4 attachment slots with live stat bar resolution).
    /// </summary>
    public sealed class CharacterLoadoutSelectionScreen : MonoBehaviour
    {
        private const string StoryScene = "Story01_BreachDrill";
        private const string MultiplayerScene = "MainScene";

        private static readonly string[] CoreOperatorIds =
        {
            "op_vanguard", "op_phantom", "op_aegis", "op_pulse"
        };

        private static readonly string[] PrimaryWeaponIds =
        {
            "wpn_ar9_pulse", "wpn_vectork_smg", "wpn_breacher12_shotgun",
            "wpn_longbow_rail", "wpn_thumper_plasma"
        };

        private static readonly string[] SidearmWeaponIds =
        {
            "wpn_magnum_sidearm"
        };

        private static readonly ModSlotType[] AttachmentSlots =
        {
            ModSlotType.Optic,
            ModSlotType.Barrel,
            ModSlotType.Magazine,
            ModSlotType.Signature
        };

        private static readonly string[] SelectableMapIds =
        {
            "arena_foundry",
            "arena_city_centre",
            "arena_relay",
            "arena_substation",
            "arena_citadel"
        };

        private readonly DefaultCatalogRegistry _catalog = new DefaultCatalogRegistry();
        private readonly SharedArenaCatalog _arenaCatalog = new SharedArenaCatalog();
        private readonly IAdService _adService = new NoOpAdService();

        private PlayerProfileRecord _profile;
        private GameMode _mode;
        private GameMode _lastMultiplayerMode = GameMode.TeamDeathmatch;
        private string _selectedMapId = "arena_foundry";
        private MapLayout _selectedLayout = MapLayout.Core;
        private int _storyMissionIndex;

        private string _selectedOperatorId = string.Empty;
        private bool _hasExplicitOperatorSelection;
        private bool _isGunsmithTabActive;

        private int _weaponIndex;
        private int _sidearmIndex;
        private int _meleeIndex;
        private int _grenadeIndex;
        private int _tacticalIndex;

        private IReadOnlyList<EquipmentDefinition> _meleeCatalog;
        private IReadOnlyList<EquipmentDefinition> _grenadeCatalog;
        private IReadOnlyList<EquipmentDefinition> _tacticalCatalog;

        private readonly Dictionary<ModSlotType, int> _slotPreviewIndex = new Dictionary<ModSlotType, int>();
        private readonly Dictionary<ModSlotType, TMP_Text> _slotTexts = new Dictionary<ModSlotType, TMP_Text>();
        private readonly Dictionary<string, Button> _operatorButtons = new Dictionary<string, Button>(StringComparer.Ordinal);
        private readonly Dictionary<string, Image> _operatorCardTopBars = new Dictionary<string, Image>(StringComparer.Ordinal);
        private readonly Dictionary<string, Image> _operatorCardGlowFrames = new Dictionary<string, Image>(StringComparer.Ordinal);
        private readonly Dictionary<string, TMP_Text> _operatorCardTexts = new Dictionary<string, TMP_Text>(StringComparer.Ordinal);

        private GameObject _operatorsPanel;
        private GameObject _gunsmithPanel;
        private Button _operatorsTabButton;
        private Button _gunsmithTabButton;

        private OperatorShowcasePreview _showcasePreview;
        private TMP_Text _turntableHintText;
        private TMP_Text _abilitySummaryText;

        private TMP_Text _modeText;
        private TMP_Text _weaponText;
        private TMP_Text _sidearmText;
        private TMP_Text _meleeText;
        private TMP_Text _grenadeText;
        private TMP_Text _tacticalText;
        private TMP_Text _weaponLevelText;
        private Image _weaponXpBarFill;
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
        private GameObject _mapLayoutBar;
        private Button _mapFoundryButton;
        private Button _mapCityCentreButton;
        private Button _layoutCoreButton;
        private Button _layoutFullButton;
        private Button _layoutWarfrontButton;
        private Button _mpModeCycleButton;
        private TMP_Text _mpModeCycleLabel;
        private Button _deployButton;
        private TMP_Text _deployButtonLabel;

        public GameMode SelectedMode => _mode;
        public string SelectedMapId => _selectedMapId;
        public MapLayout SelectedLayout => _selectedLayout;
        public bool IsWarfrontEnabled => _layoutWarfrontButton != null && _layoutWarfrontButton.interactable;
        public string SelectedOperatorId => _selectedOperatorId;
        public bool HasExplicitOperatorSelection => _hasExplicitOperatorSelection;
        public bool IsDeployEnabled => _deployButton != null && _deployButton.interactable;
        public string ActivePrimaryWeaponId => PrimaryWeaponIds[_weaponIndex];
        public bool IsGunsmithTabActive => _isGunsmithTabActive;
        public OperatorShowcasePreview ShowcasePreview => _showcasePreview;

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
            _profile = PlayerProfileStore.Load();
            _mode = initialMode;
            if (initialMode != GameMode.Story)
            {
                _lastMultiplayerMode = initialMode;
            }

            _storyMissionIndex = Mathf.Clamp(PlayerPrefs.GetInt(StudioBootstrap.SelectedStoryMissionIndexPrefKey, 0), 0, 1);
            _selectedMapId = PlayerPrefs.GetString(StudioBootstrap.SelectedMapIdPrefKey, "arena_foundry");
            if (Array.IndexOf(SelectableMapIds, _selectedMapId) < 0)
            {
                _selectedMapId = "arena_foundry";
            }
            int savedLayout = PlayerPrefs.GetInt(StudioBootstrap.SelectedMapLayoutPrefKey, (int)MapLayout.Core);
            _selectedLayout = savedLayout == (int)MapLayout.Full ? MapLayout.Full : MapLayout.Core;

            _meleeCatalog = _catalog.GetEquipmentByCategory(EquipmentCategory.Melee);
            _grenadeCatalog = _catalog.GetEquipmentByCategory(EquipmentCategory.Grenade);
            _tacticalCatalog = _catalog.GetEquipmentByCategory(EquipmentCategory.Tactical);

            _weaponIndex = Mathf.Max(0, Array.IndexOf(PrimaryWeaponIds, _profile.EquippedPrimaryWeaponId));
            _sidearmIndex = Mathf.Max(0, Array.IndexOf(SidearmWeaponIds, _profile.EquippedSidearmWeaponId));
            _meleeIndex = FindEquipmentIndex(_meleeCatalog, _profile.EquippedMeleeId);
            _grenadeIndex = FindEquipmentIndex(_grenadeCatalog, _profile.EquippedGrenadeId);
            _tacticalIndex = FindEquipmentIndex(_tacticalCatalog, _profile.EquippedTacticalId);

            // Require explicit operator selection each time the screen opens.
            _selectedOperatorId = string.Empty;
            _hasExplicitOperatorSelection = false;

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            Image backdrop = MakeImage("Backdrop", transform, new Color(0.015f, 0.025f, 0.04f, 0.98f),
                Vector2.zero, Vector2.one);
            backdrop.raycastTarget = true;

            MakeText("Eyebrow", transform, "VANGUARD BREACH     /     OPERATOR & GUNSMITH", 20,
                new Vector2(0.06f, 0.92f), new Vector2(0.94f, 0.97f), new Color(0.25f, 0.78f, 1f), TextAlignmentOptions.Left);
            MakeText("Title", transform, "DEPLOYMENT CONFIGURATION", 42,
                new Vector2(0.06f, 0.85f), new Vector2(0.94f, 0.92f), Color.white, TextAlignmentOptions.Left);
            _modeText = MakeText("ModeLabel", transform, "", 19,
                new Vector2(0.06f, 0.79f), new Vector2(0.53f, 0.845f), Color.white, TextAlignmentOptions.Left);

            _missionButton = MakeButton("StoryMissionToggle", transform, "MISSION 01", new Vector2(0.54f, 0.79f), new Vector2(0.65f, 0.845f), ToggleStoryMission);
            _missionButtonLabel = _missionButton.GetComponentInChildren<TMP_Text>();
            _storyButton = MakeButton("StoryMode", transform, "SOLO / STORY", new Vector2(0.66f, 0.79f), new Vector2(0.79f, 0.845f), () => SetMode(GameMode.Story));
            _multiplayerButton = MakeButton("MultiplayerMode", transform, "MULTIPLAYER", new Vector2(0.80f, 0.79f), new Vector2(0.94f, 0.845f), () => SetMode(_lastMultiplayerMode));

            // B14: Map & Layout picker (visible in Multiplayer modes; Warfront disabled until Phase 6).
            _mapLayoutBar = new GameObject("MapLayoutBar", typeof(RectTransform));
            _mapLayoutBar.transform.SetParent(transform, false);
            RectTransform barRt = _mapLayoutBar.GetComponent<RectTransform>();
            barRt.anchorMin = Vector2.zero;
            barRt.anchorMax = Vector2.one;
            barRt.offsetMin = Vector2.zero;
            barRt.offsetMax = Vector2.zero;

            _mapFoundryButton = MakeButton("Map_Foundry", _mapLayoutBar.transform, "FOUNDRY (TRAINING)", new Vector2(0.06f, 0.732f), new Vector2(0.225f, 0.782f), () => SelectMap("arena_foundry"));
            _mapCityCentreButton = MakeButton("Map_CityCentre", _mapLayoutBar.transform, "CITY CENTRE", new Vector2(0.232f, 0.732f), new Vector2(0.375f, 0.782f), () => SelectMap("arena_city_centre"));
            _layoutCoreButton = MakeButton("Layout_Core", _mapLayoutBar.transform, "CORE (4v4)", new Vector2(0.395f, 0.732f), new Vector2(0.515f, 0.782f), () => SelectLayout(MapLayout.Core));
            _layoutFullButton = MakeButton("Layout_Full", _mapLayoutBar.transform, "FULL (6v6)", new Vector2(0.522f, 0.732f), new Vector2(0.642f, 0.782f), () => SelectLayout(MapLayout.Full));
            _layoutWarfrontButton = MakeButton("Layout_Warfront", _mapLayoutBar.transform, "WARFRONT 8v8 (LOCKED)", new Vector2(0.649f, 0.732f), new Vector2(0.792f, 0.782f), () => SelectLayout(MapLayout.Warfront));
            _layoutWarfrontButton.interactable = false;
            _mpModeCycleButton = MakeButton("MpModeCycle", _mapLayoutBar.transform, "MODE: TDM", new Vector2(0.802f, 0.732f), new Vector2(0.94f, 0.782f), CycleMultiplayerMode);
            _mpModeCycleLabel = _mpModeCycleButton.GetComponentInChildren<TMP_Text>();
            TMP_Text warfrontLbl = _layoutWarfrontButton.GetComponentInChildren<TMP_Text>();
            if (warfrontLbl != null) warfrontLbl.fontSize = 13;
            TMP_Text foundryLbl = _mapFoundryButton.GetComponentInChildren<TMP_Text>();
            if (foundryLbl != null) foundryLbl.fontSize = 13;

            // Tab Strip
            _operatorsTabButton = MakeButton("OperatorsTab", transform, "1. OPERATORS (REQUIRED)", new Vector2(0.06f, 0.67f), new Vector2(0.36f, 0.725f), () => SetActiveTab(false));
            _gunsmithTabButton = MakeButton("GunsmithTab", transform, "2. LOADOUT & GUNSMITH", new Vector2(0.37f, 0.67f), new Vector2(0.68f, 0.725f), () => SetActiveTab(true));

            // 3D Operator Turntable Showcase (Right Panel - persistent across tabs)
            MakeImage("ShowcasePanel", transform, new Color(0.02f, 0.04f, 0.07f, 0.92f),
                new Vector2(0.70f, 0.17f), new Vector2(0.94f, 0.725f));
            var showcaseGo = new GameObject("OperatorTurntableView", typeof(RectTransform), typeof(RawImage));
            showcaseGo.transform.SetParent(transform, false);
            RectTransform showcaseRt = showcaseGo.GetComponent<RectTransform>();
            showcaseRt.anchorMin = new Vector2(0.705f, 0.22f);
            showcaseRt.anchorMax = new Vector2(0.935f, 0.715f);
            showcaseRt.offsetMin = Vector2.zero;
            showcaseRt.offsetMax = Vector2.zero;
            _showcasePreview = OperatorShowcasePreview.Attach(showcaseGo.GetComponent<RawImage>());
            if (_showcasePreview != null)
            {
                string initialPreviewOp = !string.IsNullOrEmpty(_profile.EquippedOperatorId) ? _profile.EquippedOperatorId : "op_vanguard";
                _showcasePreview.SetOperatorAndWeapon(initialPreviewOp, ActivePrimaryWeaponId);
                _showcasePreview.SetFocusMode(ShowcaseFocusMode.OperatorFullBody);
            }
            _turntableHintText = MakeText("TurntableHint", transform, "DRAG TO ORBIT  //  SELECT OPERATOR", 14,
                new Vector2(0.70f, 0.175f), new Vector2(0.94f, 0.215f), new Color(0.45f, 0.72f, 0.88f), TextAlignmentOptions.Center);

            BuildOperatorsPanel();
            BuildGunsmithPanel();

            _statusText = MakeText("Status", transform, "SELECT AN OPERATOR TO ENABLE DEPLOY", 18,
                new Vector2(0.06f, 0.04f), new Vector2(0.58f, 0.10f), new Color(1f, 0.68f, 0.32f), TextAlignmentOptions.Left);
            MakeButton("RewardedAd", transform, "SUPPLY AD", new Vector2(0.60f, 0.04f), new Vector2(0.71f, 0.12f), RequestRewardedSupplyAd);
            MakeButton("Back", transform, "BACK", new Vector2(0.72f, 0.04f), new Vector2(0.82f, 0.12f), CloseAndRefreshHangar);
            _deployButton = MakeButton("Continue", transform, "PICK OPERATOR", new Vector2(0.83f, 0.04f), new Vector2(0.94f, 0.12f), Continue);
            _deployButtonLabel = _deployButton.GetComponentInChildren<TMP_Text>();

            SyncSlotPreviewIndicesFromProfile();
            SetActiveTab(false);
            UpdateLabels();
        }

        private void BuildOperatorsPanel()
        {
            _operatorsPanel = new GameObject("OperatorsPanel", typeof(RectTransform));
            _operatorsPanel.transform.SetParent(transform, false);
            RectTransform rt = _operatorsPanel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            MakeText("RosterHeader", _operatorsPanel.transform, "CORE ROSTER  —  ALL 4 OPERATORS UNLOCKED", 18,
                new Vector2(0.06f, 0.60f), new Vector2(0.68f, 0.65f), new Color(0.54f, 0.67f, 0.76f), TextAlignmentOptions.Left);

            float cardWidth = 0.145f;
            float gap = 0.015f;
            for (int i = 0; i < CoreOperatorIds.Length; i++)
            {
                string opId = CoreOperatorIds[i];
                float xMin = 0.06f + i * (cardWidth + gap);
                float xMax = xMin + cardWidth;

                Color opAccent = new Color(0.18f, 0.76f, 1f, 1f);
                if (_catalog.TryGetOperator(opId, out OperatorDefinition opDef)
                    && ColorUtility.TryParseHtmlString(opDef.AccentColorHex, out Color parsed))
                {
                    opAccent = parsed;
                }

                Image glowFrame = MakeImage($"OperatorGlow_{opId}", _operatorsPanel.transform,
                    new Color(opAccent.r, opAccent.g, opAccent.b, 0.18f),
                    new Vector2(xMin - 0.004f, 0.394f),
                    new Vector2(xMax + 0.004f, 0.596f));
                glowFrame.raycastTarget = false;
                _operatorCardGlowFrames[opId] = glowFrame;

                Button cardBtn = MakeButton(
                    $"OperatorCard_{opId}",
                    _operatorsPanel.transform,
                    FormatOperatorCardText(opId, selected: false),
                    new Vector2(xMin, 0.40f),
                    new Vector2(xMax, 0.59f),
                    () => SelectOperator(opId));

                Image topBar = MakeImage("AccentTopBar", cardBtn.transform, opAccent,
                    new Vector2(0f, 0.94f), Vector2.one);
                topBar.raycastTarget = false;
                _operatorCardTopBars[opId] = topBar;

                TMP_Text label = cardBtn.GetComponentInChildren<TMP_Text>();
                label.fontSize = 15;
                _operatorButtons[opId] = cardBtn;
                _operatorCardTexts[opId] = label;
            }

            _abilitySummaryText = MakeText("AbilitySummary", _operatorsPanel.transform,
                "TACTICAL ABILITY:  PICK AN OPERATOR ABOVE TO INSPECT KIT", 16,
                new Vector2(0.06f, 0.335f), new Vector2(0.68f, 0.385f), new Color(0.25f, 0.78f, 1f), TextAlignmentOptions.Left);

            // Quick Primary preview on Operators tab as well
            MakeText("QuickPrimaryHeader", _operatorsPanel.transform, "EQUIPPED PRIMARY WEAPON", 16,
                new Vector2(0.06f, 0.27f), new Vector2(0.45f, 0.315f), new Color(0.54f, 0.67f, 0.76f), TextAlignmentOptions.Left);
            MakeButton("QuickPrevWeapon", _operatorsPanel.transform, "PREV", new Vector2(0.06f, 0.18f), new Vector2(0.11f, 0.26f), () => CycleWeapon(-1));
            _weaponText = MakeText("WeaponName", _operatorsPanel.transform, "", 22,
                new Vector2(0.12f, 0.18f), new Vector2(0.38f, 0.26f), Color.white, TextAlignmentOptions.Center);
            MakeButton("QuickNextWeapon", _operatorsPanel.transform, "NEXT", new Vector2(0.39f, 0.18f), new Vector2(0.44f, 0.26f), () => CycleWeapon(1));
        }

        private void BuildGunsmithPanel()
        {
            _gunsmithPanel = new GameObject("GunsmithPanel", typeof(RectTransform));
            _gunsmithPanel.transform.SetParent(transform, false);
            RectTransform rt = _gunsmithPanel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Weapon Level & XP Bar
            _weaponLevelText = MakeText("WeaponLevelText", _gunsmithPanel.transform, "LVL 1  //  0 / 100 XP", 16,
                new Vector2(0.06f, 0.61f), new Vector2(0.36f, 0.655f), new Color(0.95f, 0.78f, 0.28f), TextAlignmentOptions.Left);
            MakeImage("WeaponXpTrack", _gunsmithPanel.transform, new Color(0.08f, 0.13f, 0.19f, 0.95f),
                new Vector2(0.37f, 0.625f), new Vector2(0.68f, 0.645f));
            _weaponXpBarFill = MakeImage("WeaponXpFill", _gunsmithPanel.transform, new Color(0.95f, 0.72f, 0.18f, 1f),
                new Vector2(0.37f, 0.625f), new Vector2(0.68f, 0.645f));
            _weaponXpBarFill.type = Image.Type.Filled;
            _weaponXpBarFill.fillMethod = Image.FillMethod.Horizontal;

            // Left column: 5 Loadout Slots (Primary, Sidearm, Melee, Grenade, Tactical)
            CreateSelectorRow("PrimaryRow", _gunsmithPanel.transform, 0.545f, "PRIMARY",
                () => CycleWeapon(-1), () => CycleWeapon(1), out TMP_Text primaryRowText);
            _gunsmithPrimaryText = primaryRowText;

            CreateSelectorRow("SidearmRow", _gunsmithPanel.transform, 0.485f, "SIDEARM",
                () => CycleSidearm(-1), () => CycleSidearm(1), out _sidearmText);

            CreateSelectorRow("MeleeRow", _gunsmithPanel.transform, 0.425f, "MELEE",
                () => CycleMelee(-1), () => CycleMelee(1), out _meleeText);

            CreateSelectorRow("GrenadeRow", _gunsmithPanel.transform, 0.365f, "GRENADE",
                () => CycleGrenade(-1), () => CycleGrenade(1), out _grenadeText);

            CreateSelectorRow("TacticalRow", _gunsmithPanel.transform, 0.305f, "TACTICAL",
                () => CycleTactical(-1), () => CycleTactical(1), out _tacticalText);

            // Right-of-loadout column: 4 Attachment Slots (Optic, Barrel, Magazine, Signature)
            MakeText("AttachmentsHeader", _gunsmithPanel.transform, "GUNSMITH ATTACHMENTS (4 SLOTS)", 15,
                new Vector2(0.38f, 0.565f), new Vector2(0.68f, 0.605f), new Color(0.54f, 0.67f, 0.76f), TextAlignmentOptions.Left);

            float[] slotYs = { 0.50f, 0.435f, 0.37f, 0.305f };
            for (int i = 0; i < AttachmentSlots.Length; i++)
            {
                ModSlotType slot = AttachmentSlots[i];
                CreateAttachmentRow(slot, slotYs[i]);
            }

            // Weapon Stat Bars (bottom half of left+center area, shared nicely)
            CreateStatBar("DmgStat", _gunsmithPanel.transform, "DMG", new Vector2(0.06f, 0.245f), new Vector2(0.35f, 0.275f), out _dmgBarFill, out _dmgValueText);
            CreateStatBar("RateStat", _gunsmithPanel.transform, "ROF", new Vector2(0.06f, 0.210f), new Vector2(0.35f, 0.240f), out _rateBarFill, out _rateValueText);
            CreateStatBar("RangeStat", _gunsmithPanel.transform, "RANGE", new Vector2(0.06f, 0.175f), new Vector2(0.35f, 0.205f), out _rangeBarFill, out _rangeValueText);
            CreateStatBar("AccuracyStat", _gunsmithPanel.transform, "ACCURACY", new Vector2(0.38f, 0.245f), new Vector2(0.68f, 0.275f), out _accuracyBarFill, out _accuracyValueText);
            CreateStatBar("RecoilStat", _gunsmithPanel.transform, "RECOIL", new Vector2(0.38f, 0.210f), new Vector2(0.68f, 0.240f), out _recoilBarFill, out _recoilValueText);
            CreateStatBar("MagStat", _gunsmithPanel.transform, "MAG SIZE", new Vector2(0.38f, 0.175f), new Vector2(0.68f, 0.205f), out _magBarFill, out _magValueText);
        }

        private TMP_Text _gunsmithPrimaryText;

        private void CreateSelectorRow(
            string name,
            Transform parent,
            float yMin,
            string label,
            UnityEngine.Events.UnityAction onPrev,
            UnityEngine.Events.UnityAction onNext,
            out TMP_Text valueText)
        {
            MakeText(name + "_Label", parent, label, 13, new Vector2(0.06f, yMin), new Vector2(0.13f, yMin + 0.05f),
                new Color(0.54f, 0.67f, 0.76f), TextAlignmentOptions.Left);
            MakeButton(name + "_Prev", parent, "<", new Vector2(0.135f, yMin), new Vector2(0.165f, yMin + 0.05f), onPrev);
            valueText = MakeText(name + "_Value", parent, "", 14, new Vector2(0.17f, yMin), new Vector2(0.325f, yMin + 0.05f),
                Color.white, TextAlignmentOptions.Center);
            MakeButton(name + "_Next", parent, ">", new Vector2(0.33f, yMin), new Vector2(0.36f, yMin + 0.05f), onNext);
        }

        private void CreateAttachmentRow(ModSlotType slot, float yMin)
        {
            string slotName = slot.ToString().ToUpperInvariant();
            MakeButton($"Slot_{slot}_Prev", _gunsmithPanel.transform, "<",
                new Vector2(0.38f, yMin), new Vector2(0.41f, yMin + 0.055f),
                () => TryCycleOrEquipAttachment(slot, -1));

            TMP_Text slotText = MakeText($"Slot_{slot}_Text", _gunsmithPanel.transform, slotName, 13,
                new Vector2(0.415f, yMin), new Vector2(0.645f, yMin + 0.055f), Color.white, TextAlignmentOptions.Center);
            _slotTexts[slot] = slotText;

            MakeButton($"Slot_{slot}_Next", _gunsmithPanel.transform, ">",
                new Vector2(0.65f, yMin), new Vector2(0.68f, yMin + 0.055f),
                () => TryCycleOrEquipAttachment(slot, 1));
        }

        public void SetActiveTab(bool gunsmithTab)
        {
            _isGunsmithTabActive = gunsmithTab;
            if (_operatorsPanel != null) _operatorsPanel.SetActive(!gunsmithTab);
            if (_gunsmithPanel != null) _gunsmithPanel.SetActive(gunsmithTab);
            SetButtonSelected(_operatorsTabButton, !gunsmithTab);
            SetButtonSelected(_gunsmithTabButton, gunsmithTab);

            if (_showcasePreview != null)
            {
                string previewOp = !string.IsNullOrEmpty(_selectedOperatorId)
                    ? _selectedOperatorId
                    : (!string.IsNullOrEmpty(_profile?.EquippedOperatorId) ? _profile.EquippedOperatorId : "op_vanguard");
                _showcasePreview.SetOperatorAndWeapon(previewOp, ActivePrimaryWeaponId);
                _showcasePreview.SetFocusMode(gunsmithTab ? ShowcaseFocusMode.WeaponInspect : ShowcaseFocusMode.OperatorFullBody);
            }

            if (_turntableHintText != null)
            {
                _turntableHintText.text = gunsmithTab
                    ? "DRAG TO ORBIT  //  GUNSMITH 3D INSPECT"
                    : "DRAG TO ORBIT  //  OPERATOR SHOWCASE";
            }

            UpdateLabels();
        }

        private void CloseAndRefreshHangar()
        {
            StudioBootstrap.RefreshHangarHeroIfPresent();
            Destroy(gameObject);
        }

        public void SetMode(GameMode mode)
        {
            _mode = mode;
            if (mode != GameMode.Story)
            {
                _lastMultiplayerMode = mode;
            }
            if (_statusText != null && _hasExplicitOperatorSelection)
            {
                _statusText.text = string.Empty;
            }
            UpdateLabels();
        }

        public void SelectMap(string mapId)
        {
            if (string.IsNullOrEmpty(mapId) || Array.IndexOf(SelectableMapIds, mapId) < 0)
            {
                return;
            }

            _selectedMapId = mapId;
            PlayerPrefs.SetString(StudioBootstrap.SelectedMapIdPrefKey, _selectedMapId);
            PlayerPrefs.Save();
            UpdateLabels();
        }

        public void SelectLayout(MapLayout layout)
        {
            // Warfront (8v8) data is supported in Core, but disabled in UI until Phase 6.
            if (layout == MapLayout.Warfront)
            {
                return;
            }

            _selectedLayout = layout;
            PlayerPrefs.SetInt(StudioBootstrap.SelectedMapLayoutPrefKey, (int)_selectedLayout);
            PlayerPrefs.Save();
            UpdateLabels();
        }

        public void CycleMultiplayerMode()
        {
            switch (_lastMultiplayerMode)
            {
                case GameMode.TeamDeathmatch:
                    _lastMultiplayerMode = GameMode.FreeForAll;
                    break;
                case GameMode.FreeForAll:
                    _lastMultiplayerMode = GameMode.Domination;
                    break;
                default:
                    _lastMultiplayerMode = GameMode.TeamDeathmatch;
                    break;
            }

            SetMode(_lastMultiplayerMode);
        }

        public void SelectOperator(string operatorId)
        {
            if (string.IsNullOrEmpty(operatorId) || Array.IndexOf(CoreOperatorIds, operatorId) < 0)
            {
                return;
            }

            _selectedOperatorId = operatorId;
            _hasExplicitOperatorSelection = true;

            if (_profile != null)
            {
                _profile.EquippedOperatorId = operatorId;
                PlayerProfileStore.Save(_profile);
            }

            if (_catalog.TryGetOperator(operatorId, out OperatorDefinition opDef))
            {
                if (_abilitySummaryText != null)
                {
                    _abilitySummaryText.text =
                        $"TACTICAL ABILITY:  {opDef.TacticalAbility.DisplayName.ToUpperInvariant()}  //  {opDef.TacticalAbility.Description.ToUpperInvariant()}";
                }

                if (_turntableHintText != null)
                {
                    _turntableHintText.text =
                        $"DRAG TO ORBIT  //  {opDef.DisplayName.ToUpperInvariant()} ({opDef.Role.ToString().ToUpperInvariant()})";
                }

                if (_showcasePreview != null)
                {
                    _showcasePreview.SetOperatorAndWeapon(operatorId, ActivePrimaryWeaponId);
                    if (ColorUtility.TryParseHtmlString(opDef.AccentColorHex, out Color accent))
                    {
                        _showcasePreview.SetOperatorAccent(accent);
                    }
                }
            }

            if (_statusText != null)
            {
                _statusText.text = string.Empty;
            }

            UpdateLabels();
        }

        public void SelectPrimaryWeapon(string weaponId)
        {
            int idx = Array.IndexOf(PrimaryWeaponIds, weaponId);
            if (idx < 0)
            {
                return;
            }

            _weaponIndex = idx;
            SaveLoadoutToProfile();
            SyncSlotPreviewIndicesFromProfile();
            SyncShowcaseWeapon();
            UpdateLabels();
        }

        public void CycleSidearm(int direction)
        {
            _sidearmIndex = (_sidearmIndex + direction + SidearmWeaponIds.Length) % SidearmWeaponIds.Length;
            SaveLoadoutToProfile();
            UpdateLabels();
        }

        public void CycleMelee(int direction)
        {
            if (_meleeCatalog.Count == 0) return;
            _meleeIndex = (_meleeIndex + direction + _meleeCatalog.Count) % _meleeCatalog.Count;
            SaveLoadoutToProfile();
            UpdateLabels();
        }

        public void CycleGrenade(int direction)
        {
            if (_grenadeCatalog.Count == 0) return;
            _grenadeIndex = (_grenadeIndex + direction + _grenadeCatalog.Count) % _grenadeCatalog.Count;
            SaveLoadoutToProfile();
            UpdateLabels();
        }

        public void CycleTactical(int direction)
        {
            if (_tacticalCatalog.Count == 0) return;
            _tacticalIndex = (_tacticalIndex + direction + _tacticalCatalog.Count) % _tacticalCatalog.Count;
            SaveLoadoutToProfile();
            UpdateLabels();
        }

        /// <summary>
        /// Cycles the previewed mod for <paramref name="slot"/> on the active primary weapon.
        /// Index 0 = NONE; Indices 1..N = available mods. Unlocked mods are immediately equipped &amp; saved.
        /// </summary>
        public bool TryCycleOrEquipAttachment(ModSlotType slot, int direction)
        {
            string weaponId = ActivePrimaryWeaponId;
            IReadOnlyList<WeaponAttachmentMod> mods = _catalog.GetModsForWeaponSlot(weaponId, slot);
            int totalOptions = mods.Count + 1; // 0 = NONE

            _slotPreviewIndex.TryGetValue(slot, out int current);
            int next = (current + direction + totalOptions) % totalOptions;
            _slotPreviewIndex[slot] = next;

            bool equipped = false;
            if (next == 0)
            {
                _profile.SetEquippedMod(weaponId, slot, string.Empty);
                PlayerProfileStore.Save(_profile);
                equipped = true;
            }
            else
            {
                WeaponAttachmentMod mod = mods[next - 1];
                int weaponXp = _profile.GetWeaponXp(weaponId);
                if (WeaponProgressionTrack.IsModUnlocked(mod.Id, weaponXp))
                {
                    _profile.SetEquippedMod(weaponId, slot, mod.Id);
                    PlayerProfileStore.Save(_profile);
                    equipped = true;
                }
            }

            UpdateLabels();
            return equipped;
        }

        public string GetAttachmentStatusText(ModSlotType slot)
        {
            string weaponId = ActivePrimaryWeaponId;
            IReadOnlyList<WeaponAttachmentMod> mods = _catalog.GetModsForWeaponSlot(weaponId, slot);
            _slotPreviewIndex.TryGetValue(slot, out int idx);

            string slotPrefix = slot.ToString().ToUpperInvariant();
            if (idx <= 0 || idx > mods.Count)
            {
                return $"{slotPrefix}: NONE";
            }

            WeaponAttachmentMod mod = mods[idx - 1];
            int weaponXp = _profile.GetWeaponXp(weaponId);
            int reqLevel = WeaponProgressionTrack.GetRequiredLevel(mod.Id);
            bool unlocked = WeaponProgressionTrack.IsModUnlocked(mod.Id, weaponXp);
            bool isEquipped = string.Equals(_profile.GetEquippedMod(weaponId, slot), mod.Id, StringComparison.Ordinal);

            string state = !unlocked
                ? $"LOCKED (LVL {reqLevel})"
                : (isEquipped ? "EQUIPPED" : "UNLOCKED");
            return $"{slotPrefix}: {mod.DisplayName} [{state}]";
        }

        private void SyncSlotPreviewIndicesFromProfile()
        {
            string weaponId = ActivePrimaryWeaponId;
            for (int i = 0; i < AttachmentSlots.Length; i++)
            {
                ModSlotType slot = AttachmentSlots[i];
                string equippedModId = _profile.GetEquippedMod(weaponId, slot);
                int idx = 0;
                if (!string.IsNullOrEmpty(equippedModId))
                {
                    IReadOnlyList<WeaponAttachmentMod> mods = _catalog.GetModsForWeaponSlot(weaponId, slot);
                    for (int m = 0; m < mods.Count; m++)
                    {
                        if (string.Equals(mods[m].Id, equippedModId, StringComparison.Ordinal))
                        {
                            idx = m + 1;
                            break;
                        }
                    }
                }
                _slotPreviewIndex[slot] = idx;
            }
        }

        private void SaveLoadoutToProfile()
        {
            if (_profile == null)
            {
                return;
            }

            _profile.EquippedPrimaryWeaponId = ActivePrimaryWeaponId;
            _profile.EquippedSidearmWeaponId = SidearmWeaponIds[_sidearmIndex];
            if (_meleeCatalog.Count > 0) _profile.EquippedMeleeId = _meleeCatalog[_meleeIndex].Id;
            if (_grenadeCatalog.Count > 0) _profile.EquippedGrenadeId = _grenadeCatalog[_grenadeIndex].Id;
            if (_tacticalCatalog.Count > 0) _profile.EquippedTacticalId = _tacticalCatalog[_tacticalIndex].Id;
            PlayerProfileStore.Save(_profile);
        }

        private void ToggleStoryMission()
        {
            _storyMissionIndex = _storyMissionIndex == 0 ? 1 : 0;
            UpdateLabels();
        }

        private void CycleWeapon(int direction)
        {
            _weaponIndex = (_weaponIndex + direction + PrimaryWeaponIds.Length) % PrimaryWeaponIds.Length;
            SaveLoadoutToProfile();
            SyncSlotPreviewIndicesFromProfile();
            SyncShowcaseWeapon();
            UpdateLabels();
        }

        private void SyncShowcaseWeapon()
        {
            if (_showcasePreview == null)
            {
                return;
            }

            string previewOp = !string.IsNullOrEmpty(_selectedOperatorId)
                ? _selectedOperatorId
                : (!string.IsNullOrEmpty(_profile?.EquippedOperatorId) ? _profile.EquippedOperatorId : "op_vanguard");
            _showcasePreview.SetOperatorAndWeapon(previewOp, ActivePrimaryWeaponId);
        }

        private void UpdateLabels()
        {
            bool story = _mode == GameMode.Story;
            if (_modeText != null) _modeText.text = FormatModeLabel(_mode, _storyMissionIndex, _selectedLayout);

            if (_mapLayoutBar != null) _mapLayoutBar.SetActive(!story);
            SetButtonSelected(_mapFoundryButton, string.Equals(_selectedMapId, "arena_foundry", StringComparison.Ordinal));
            SetButtonSelected(_mapCityCentreButton, string.Equals(_selectedMapId, "arena_city_centre", StringComparison.Ordinal));
            SetButtonSelected(_layoutCoreButton, _selectedLayout == MapLayout.Core);
            SetButtonSelected(_layoutFullButton, _selectedLayout == MapLayout.Full);
            if (_layoutWarfrontButton != null) _layoutWarfrontButton.interactable = false;
            if (_mpModeCycleLabel != null)
            {
                _mpModeCycleLabel.text = _lastMultiplayerMode == GameMode.FreeForAll
                    ? "MODE: FFA"
                    : (_lastMultiplayerMode == GameMode.Domination ? "MODE: DOM" : "MODE: TDM");
            }
            if (_layoutCoreButton != null)
            {
                TMP_Text coreLbl = _layoutCoreButton.GetComponentInChildren<TMP_Text>();
                if (coreLbl != null) coreLbl.text = _lastMultiplayerMode == GameMode.FreeForAll ? "CORE (FFA 8)" : "CORE (4v4)";
            }
            if (_layoutFullButton != null)
            {
                TMP_Text fullLbl = _layoutFullButton.GetComponentInChildren<TMP_Text>();
                if (fullLbl != null) fullLbl.text = _lastMultiplayerMode == GameMode.FreeForAll ? "FULL (FFA 12)" : "FULL (6v6)";
            }

            _catalog.TryGetWeapon(ActivePrimaryWeaponId, out WeaponDefinition primaryDef);
            string primaryName = primaryDef != null ? primaryDef.DisplayName.ToUpperInvariant() : ActivePrimaryWeaponId;
            if (_weaponText != null) _weaponText.text = primaryName;
            if (_gunsmithPrimaryText != null) _gunsmithPrimaryText.text = primaryName;

            if (_sidearmText != null)
            {
                _catalog.TryGetWeapon(SidearmWeaponIds[_sidearmIndex], out WeaponDefinition sidearmDef);
                _sidearmText.text = sidearmDef != null ? sidearmDef.DisplayName.ToUpperInvariant() : SidearmWeaponIds[_sidearmIndex];
            }
            if (_meleeText != null && _meleeCatalog.Count > 0) _meleeText.text = _meleeCatalog[_meleeIndex].DisplayName.ToUpperInvariant();
            if (_grenadeText != null && _grenadeCatalog.Count > 0) _grenadeText.text = _grenadeCatalog[_grenadeIndex].DisplayName.ToUpperInvariant();
            if (_tacticalText != null && _tacticalCatalog.Count > 0) _tacticalText.text = _tacticalCatalog[_tacticalIndex].DisplayName.ToUpperInvariant();

            if (_missionButton != null) _missionButton.gameObject.SetActive(story);
            if (_missionButtonLabel != null) _missionButtonLabel.text = _storyMissionIndex == 1 ? "MISSION 02" : "MISSION 01";

            SetButtonSelected(_storyButton, story);
            SetButtonSelected(_multiplayerButton, !story);

            // Operator cards
            for (int i = 0; i < CoreOperatorIds.Length; i++)
            {
                string opId = CoreOperatorIds[i];
                bool isSelected = _hasExplicitOperatorSelection && string.Equals(_selectedOperatorId, opId, StringComparison.Ordinal);
                if (_operatorButtons.TryGetValue(opId, out Button btn))
                {
                    SetButtonSelected(btn, isSelected);
                }
                if (_operatorCardTexts.TryGetValue(opId, out TMP_Text cardText))
                {
                    cardText.text = FormatOperatorCardText(opId, isSelected);
                }
                if (_operatorCardGlowFrames.TryGetValue(opId, out Image glowFrame) && glowFrame != null)
                {
                    Color c = glowFrame.color;
                    glowFrame.color = new Color(c.r, c.g, c.b, isSelected ? 0.92f : 0.14f);
                }
            }

            // Deploy gate
            if (_deployButton != null)
            {
                _deployButton.interactable = _hasExplicitOperatorSelection;
                SetButtonSelected(_deployButton, _hasExplicitOperatorSelection);
            }
            if (_deployButtonLabel != null)
            {
                _deployButtonLabel.text = _hasExplicitOperatorSelection ? "DEPLOY" : "PICK OPERATOR";
            }

            // Weapon XP & Level bar
            int weaponXp = _profile != null ? _profile.GetWeaponXp(ActivePrimaryWeaponId) : 0;
            WeaponProgressionTrack.GetLevelProgress(weaponXp, out int lvl, out int curLvlXp, out int nextLvlXp);
            if (_weaponLevelText != null)
            {
                _weaponLevelText.text = lvl >= WeaponProgressionTrack.MaxLevel
                    ? $"LVL {lvl}  //  MAX LEVEL ({weaponXp} XP)"
                    : $"LVL {lvl}  //  {weaponXp} / {nextLvlXp} XP";
            }
            if (_weaponXpBarFill != null)
            {
                float span = Mathf.Max(1, nextLvlXp - curLvlXp);
                _weaponXpBarFill.fillAmount = lvl >= WeaponProgressionTrack.MaxLevel
                    ? 1f
                    : Mathf.Clamp01((weaponXp - curLvlXp) / span);
            }

            // Attachment slot labels
            for (int i = 0; i < AttachmentSlots.Length; i++)
            {
                ModSlotType slot = AttachmentSlots[i];
                if (_slotTexts.TryGetValue(slot, out TMP_Text slotText) && slotText != null)
                {
                    slotText.text = GetAttachmentStatusText(slot);
                }
            }

            UpdateWeaponStatBars();
        }

        private string FormatOperatorCardText(string operatorId, bool selected)
        {
            if (_catalog.TryGetOperator(operatorId, out OperatorDefinition op))
            {
                string status = selected ? "SELECTED" : "UNLOCKED";
                return $"{op.DisplayName.ToUpperInvariant()}\n{op.Role.ToString().ToUpperInvariant()}\n[{status}]";
            }
            return operatorId.ToUpperInvariant();
        }

        private static int FindEquipmentIndex(IReadOnlyList<EquipmentDefinition> list, string id)
        {
            if (list == null || string.IsNullOrEmpty(id)) return 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Id, id, StringComparison.Ordinal)) return i;
            }
            return 0;
        }

        private void CreateStatBar(
            string name,
            Transform parent,
            string label,
            Vector2 min,
            Vector2 max,
            out Image fillImage,
            out TMP_Text valueText)
        {
            var row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(parent, false);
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

            string weaponId = ActivePrimaryWeaponId;
            _catalog.TryGetWeapon(weaponId, out WeaponDefinition def);

            WeaponStatReadout readout;
            if (def != null && _profile != null)
            {
                IReadOnlyList<WeaponAttachmentMod> equippedMods = _profile.ResolveEquippedMods(weaponId, _catalog, requireUnlocked: true);
                ResolvedWeaponStats resolved = WeaponStatResolver.Resolve(def, equippedMods);
                readout = WeaponStatPanelFormatter.Format(resolved);
            }
            else
            {
                readout = WeaponStatPanelFormatter.Format(def);
            }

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

        private static string FormatModeLabel(GameMode mode, int storyMissionIndex, MapLayout layout = MapLayout.Core)
        {
            string layoutTag = layout == MapLayout.Full ? "FULL" : (layout == MapLayout.Warfront ? "WARFRONT" : "CORE");
            GameModeConfig cfg = GameModeConfig.ForModeAndLayout(mode, layout);
            switch (mode)
            {
                case GameMode.Story:
                    return storyMissionIndex == 1
                        ? "MODE   /   SOLO STORY — MISSION 02: SIGNAL BLACKOUT"
                        : "MODE   /   SOLO STORY — MISSION 01: BREACH DRILL";
                case GameMode.FreeForAll:
                    return $"MODE   /   FFA ({cfg.PlayerCount})  //  {layoutTag}";
                case GameMode.Domination:
                    return $"MODE   /   {cfg.TeamSize}v{cfg.TeamSize} DOMINATION  //  {layoutTag}";
                default:
                    return $"MODE   /   {cfg.TeamSize}v{cfg.TeamSize} TEAM DEATHMATCH  //  {layoutTag}";
            }
        }

        private void Continue()
        {
            if (!_hasExplicitOperatorSelection || string.IsNullOrEmpty(_selectedOperatorId))
            {
                if (_statusText != null)
                {
                    _statusText.text = "SELECT AN OPERATOR BEFORE DEPLOYING.";
                }
                return;
            }

            string targetScene;
            if (_mode == GameMode.Story && Application.CanStreamedLevelBeLoaded(StoryScene))
            {
                targetScene = StoryScene;
            }
            else if (_arenaCatalog.TryGet(_selectedMapId, out ArenaCatalogEntry selectedEntry)
                && !string.IsNullOrEmpty(selectedEntry.MultiplayerSceneName))
            {
                targetScene = selectedEntry.MultiplayerSceneName;
            }
            else
            {
                targetScene = MultiplayerScene;
            }

            PlayerPrefs.SetInt(StudioBootstrap.SelectedGameModePrefKey, (int)_mode);
            PlayerPrefs.SetInt(StudioBootstrap.SelectedStoryMissionIndexPrefKey, _storyMissionIndex);
            PlayerPrefs.SetString(StudioBootstrap.SelectedMapIdPrefKey, _selectedMapId);
            PlayerPrefs.SetInt(StudioBootstrap.SelectedMapLayoutPrefKey, (int)_selectedLayout);
            _profile.EquippedOperatorId = _selectedOperatorId;
            SaveLoadoutToProfile();

            if (!Application.CanStreamedLevelBeLoaded(targetScene))
            {
                _statusText.text = $"Selection saved ({_selectedOperatorId}). {targetScene} is missing from Build Settings, so the game cannot continue yet.";
                return;
            }

            if (_mode == GameMode.Story)
            {
                bool isLevel2 = _storyMissionIndex == 1;
                string videoFile = isLevel2 ? "level_2.mp4" : "level_1.mp4";
                string title = isLevel2 ? "MISSION 02: SIGNAL BLACKOUT" : "MISSION 01: BREACH DRILL";
                string subtitle = isLevel2
                    ? "INFILTRATE RELAY ARRAY 09  //  SABOTAGE 3 UPLINK NODES"
                    : "FOUNDRY COMPLEX  //  BREACH & SECURE 6 SECTORS";

                CutsceneOverlayPlayer.Play(
                    videoFile,
                    title,
                    subtitle,
                    startMutedForAutoplay: Application.platform == RuntimePlatform.WebGLPlayer,
                    onComplete: () => SceneTransitionDirector.LoadScene(
                        targetScene,
                        title,
                        subtitle,
                        _selectedOperatorId,
                        ActivePrimaryWeaponId,
                        requireConfirmOnReady: true));
                return;
            }

            string mapDisplay = _arenaCatalog.TryGet(_selectedMapId, out ArenaCatalogEntry mapEntry)
                ? mapEntry.DisplayName.ToUpperInvariant()
                : _selectedMapId.ToUpperInvariant();
            string layoutLabel = _selectedLayout.ToString().ToUpperInvariant();

            MatchmakingQueueOverlay.StartSearch(
                _mode,
                targetScene,
                _selectedOperatorId,
                ActivePrimaryWeaponId,
                scene => SceneTransitionDirector.LoadScene(
                    scene,
                    FormatModeLabel(_mode, _storyMissionIndex, _selectedLayout),
                    $"{mapDisplay}  //  {layoutLabel} TACTICAL GRID",
                    _selectedOperatorId,
                    ActivePrimaryWeaponId,
                    requireConfirmOnReady: false));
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
            MakeText("Label", child.transform, label, 16, Vector2.zero, Vector2.one, Color.white, TextAlignmentOptions.Center);
            return button;
        }

        private static void SetButtonSelected(Button button, bool selected)
        {
            if (button != null && button.targetGraphic is Image img)
            {
                img.color = selected
                    ? new Color(0.05f, 0.48f, 0.66f, 1f)
                    : new Color(0.08f, 0.25f, 0.34f, 1f);
            }
        }
    }
}
