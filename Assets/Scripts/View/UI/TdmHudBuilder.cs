using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VanguardBreach.View.Feel;

namespace VanguardBreach.View.UI
{
    public sealed class TdmHudRefs
    {
        public Canvas Canvas;
        public CanvasScaler CanvasScaler;
        public RectTransform SafeAreaRoot;
        public TouchInputBridge TouchInputBridge;
        public AutoFireCoordinator AutoFireCoordinator;
        public CombatJuiceFeedback CombatJuiceFeedback;
        public TraversalJuiceFeedback TraversalJuiceFeedback;
        public HudLayoutEditorController EditorController;
        public Level1SectorHudController SectorHudController;
        public OperatorAbilityHudController AbilityHudController;
        public ScrollRect SettingsScrollRect;
        public GameObject SettingsDrawerRoot;
        public GameObject InspectorBarRoot;
        public GameObject TraversalPromptRoot;
        public GameObject SectorProgressRoot;
        public TMP_Text ScoreBarText;
        public TMP_Text KillFeedText;
        public TMP_Text FireModeButtonLabel;
        public TMP_Text TraversalPromptText;
        public TMP_Text SectorProgressText;
        public TMP_Text SectorHintText;
        public TMP_Text ObjectiveBeatText;
        public Dictionary<HudControlId, DraggableHudWidget> Widgets = new Dictionary<HudControlId, DraggableHudWidget>();
    }

    /// <summary>
    /// Programmatic uGUI builder for the Vanguard Breach transparent-center Android Landscape TDM HUD.
    /// Constructs CanvasScaler (1920x1080 ScaleWithScreenSize), top score/timer bar, corner kill-feed,
    /// all 9 customizable DraggableHudWidgets, compact Hold-and-Drag inspector bar, and scrollable Settings/Loadout ScrollRect.
    /// </summary>
    public sealed class TdmHudBuilder : MonoBehaviour
    {
        [SerializeField] private bool buildOnAwake = true;

        public TdmHudRefs BuiltRefs { get; private set; }

        private void Awake()
        {
            if (buildOnAwake && BuiltRefs == null)
            {
                BuiltRefs = BuildIntoTransform(transform);
            }
        }

        public static TdmHudRefs BuildHud(Transform parent = null)
        {
            var hostGo = new GameObject("VanguardBreach_TdmHud");
            if (parent != null)
            {
                hostGo.transform.SetParent(parent, false);
            }

            TdmHudBuilder builder = hostGo.AddComponent<TdmHudBuilder>();
            builder.buildOnAwake = false;
            builder.BuiltRefs = BuildIntoTransform(hostGo.transform);
            return builder.BuiltRefs;
        }

        private static TdmHudRefs BuildIntoTransform(Transform rootTransform)
        {
            GameObject rootGo = rootTransform.gameObject;

            Canvas canvas = EnsureComponent<Canvas>(rootGo);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = EnsureComponent<CanvasScaler>(rootGo);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(
                HudLayoutValidator.ReferenceWidthPx,
                HudLayoutValidator.ReferenceHeightPx);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            EnsureComponent<GraphicRaycaster>(rootGo);

            TouchInputBridge touchBridge = EnsureComponent<TouchInputBridge>(rootGo);
            AutoFireCoordinator autoFire = EnsureComponent<AutoFireCoordinator>(rootGo);
            CombatJuiceFeedback combatJuice = EnsureComponent<CombatJuiceFeedback>(rootGo);
            TraversalJuiceFeedback traversalJuice = EnsureComponent<TraversalJuiceFeedback>(rootGo);
            HudLayoutEditorController editorController = EnsureComponent<HudLayoutEditorController>(rootGo);
            Level1SectorHudController sectorHudController = EnsureComponent<Level1SectorHudController>(rootGo);

            // Safe area container leaving center combat viewport completely transparent.
            RectTransform safeAreaRoot = CreateFullStretchPanel("SafeAreaRoot", rootTransform);

            // Center Crosshair & Hitmarker Feedback (non-raycast, transparent center)
            BuildCenterReticle(safeAreaRoot);

            // Context-Sensitive Traversal Prompt Banner (non-raycast, below center reticle)
            GameObject traversalPromptRoot = BuildTraversalPromptBanner(
                safeAreaRoot,
                out Image traversalPromptBg,
                out TMP_Text traversalPromptText);

            // Top Score / Match Timer Bar
            TMP_Text scoreBarText = BuildTopScoreBar(safeAreaRoot);

            // Level 1 6-Sector Progress & Route Hint Readout (below TopScoreBar)
            GameObject sectorProgressRoot = BuildSectorProgressPanel(
                safeAreaRoot,
                out TMP_Text sectorProgressText,
                out TMP_Text sectorHintText,
                out TMP_Text objectiveBeatText);

            sectorHudController.Bind(
                traversalPromptRoot,
                traversalPromptBg,
                traversalPromptText,
                sectorProgressRoot,
                sectorProgressText,
                sectorHintText,
                objectiveBeatText);

            // Top-Right Corner Kill-Feed
            TMP_Text killFeedText = BuildKillFeedPanel(safeAreaRoot);

            // 9 Customizable HUD Controls Layer
            RectTransform controlsLayer = CreateFullStretchPanel("HudControlsLayer", safeAreaRoot);
            var widgets = BuildAllNineWidgets(controlsLayer, touchBridge, out OperatorAbilityHudController abilityHudController);

            // Compact Top Inspector Bar for Hold-and-Drag HUD Editing
            GameObject inspectorRoot = BuildInspectorBar(
                safeAreaRoot,
                editorController,
                out TMP_Text selectedLabel,
                out Slider scaleSlider,
                out Slider opacitySlider,
                out Toggle snapToggle);

            // Scrollable Settings / Loadout Drawer (ScrollRect)
            GameObject settingsRoot = BuildScrollableSettingsDrawer(
                safeAreaRoot,
                autoFire,
                touchBridge,
                editorController,
                out ScrollRect settingsScrollRect,
                out TMP_Text fireModeLabel);

            // Top-left utility buttons (Customize HUD + Settings Drawer Toggle)
            BuildUtilityButtons(safeAreaRoot, editorController, settingsRoot);

            editorController.BindWidgets(widgets.Values);
            editorController.BindInspectorControls(
                inspectorRoot,
                selectedLabel,
                scaleSlider,
                opacitySlider,
                snapToggle);

            return new TdmHudRefs
            {
                Canvas = canvas,
                CanvasScaler = scaler,
                SafeAreaRoot = safeAreaRoot,
                TouchInputBridge = touchBridge,
                AutoFireCoordinator = autoFire,
                CombatJuiceFeedback = combatJuice,
                TraversalJuiceFeedback = traversalJuice,
                EditorController = editorController,
                SectorHudController = sectorHudController,
                AbilityHudController = abilityHudController,
                SettingsScrollRect = settingsScrollRect,
                SettingsDrawerRoot = settingsRoot,
                InspectorBarRoot = inspectorRoot,
                TraversalPromptRoot = traversalPromptRoot,
                SectorProgressRoot = sectorProgressRoot,
                ScoreBarText = scoreBarText,
                KillFeedText = killFeedText,
                FireModeButtonLabel = fireModeLabel,
                TraversalPromptText = traversalPromptText,
                SectorProgressText = sectorProgressText,
                SectorHintText = sectorHintText,
                ObjectiveBeatText = objectiveBeatText,
                Widgets = widgets
            };
        }

        private static Dictionary<HudControlId, DraggableHudWidget> BuildAllNineWidgets(
            RectTransform controlsLayer,
            TouchInputBridge touchBridge,
            out OperatorAbilityHudController abilityHudController)
        {
            var result = new Dictionary<HudControlId, DraggableHudWidget>(9);

            result[HudControlId.MoveStick] = CreateWidget(
                controlsLayer, HudControlId.MoveStick, "MOVE", new Vector2(180f, 180f),
                new Color(0.14f, 0.18f, 0.24f, 0.72f), isAimPad: false);

            result[HudControlId.AimPad] = CreateWidget(
                controlsLayer, HudControlId.AimPad, "AIM ZONE", new Vector2(420f, 280f),
                new Color(0.10f, 0.14f, 0.20f, 0.18f), isAimPad: true);

            DraggableHudWidget fireWidget = CreateWidget(
                controlsLayer, HudControlId.FireButton, "FIRE", new Vector2(130f, 130f),
                new Color(0.88f, 0.28f, 0.22f, 0.85f), isAimPad: false);
            WireButtonAction(fireWidget.gameObject, () => touchBridge.SetVirtualFireHeld(true));
            result[HudControlId.FireButton] = fireWidget;

            DraggableHudWidget adsWidget = CreateWidget(
                controlsLayer, HudControlId.AdsButton, "ADS", new Vector2(96f, 96f),
                new Color(0.18f, 0.45f, 0.75f, 0.85f), isAimPad: false);
            WireButtonAction(adsWidget.gameObject, () => touchBridge.SetVirtualAdsHeld(!touchBridge.VirtualAdsHeld));
            result[HudControlId.AdsButton] = adsWidget;

            DraggableHudWidget reloadWidget = CreateWidget(
                controlsLayer, HudControlId.ReloadButton, "RELOAD", new Vector2(88f, 88f),
                new Color(0.22f, 0.26f, 0.34f, 0.85f), isAimPad: false);
            WireButtonAction(reloadWidget.gameObject, touchBridge.TriggerVirtualReload);
            result[HudControlId.ReloadButton] = reloadWidget;

            // Dual-slot Ability + Ultimate panel inside HudControlId.AbilityButton
            // so total customizable HUD controls stays 9 (Edit HUD + Validator compatible).
            DraggableHudWidget abilityWidget = CreateWidget(
                controlsLayer, HudControlId.AbilityButton, string.Empty, new Vector2(224f, 108f),
                new Color(0.08f, 0.11f, 0.16f, 0.72f), isAimPad: false);
            WireButtonAction(abilityWidget.gameObject, touchBridge.TriggerVirtualAbility);
            abilityHudController = BuildAbilityAndUltimateSlots(abilityWidget.transform);
            result[HudControlId.AbilityButton] = abilityWidget;

            DraggableHudWidget jumpWidget = CreateWidget(
                controlsLayer, HudControlId.JumpButton, "JUMP", new Vector2(92f, 92f),
                new Color(0.22f, 0.28f, 0.36f, 0.80f), isAimPad: false);
            WireButtonAction(jumpWidget.gameObject, touchBridge.TriggerVirtualJump);
            result[HudControlId.JumpButton] = jumpWidget;

            DraggableHudWidget crouchWidget = CreateWidget(
                controlsLayer, HudControlId.CrouchButton, "CROUCH", new Vector2(88f, 88f),
                new Color(0.22f, 0.28f, 0.36f, 0.80f), isAimPad: false);
            WireButtonAction(crouchWidget.gameObject, () => touchBridge.SetVirtualCrouchHeld(!touchBridge.VirtualCrouchHeld));
            result[HudControlId.CrouchButton] = crouchWidget;

            DraggableHudWidget swapWidget = CreateWidget(
                controlsLayer, HudControlId.WeaponSwapButton, "SWAP | 30/120", new Vector2(180f, 64f),
                new Color(0.14f, 0.18f, 0.24f, 0.85f), isAimPad: false);
            WireButtonAction(swapWidget.gameObject, touchBridge.TriggerVirtualWeaponSwap);
            result[HudControlId.WeaponSwapButton] = swapWidget;

            return result;
        }

        private static OperatorAbilityHudController BuildAbilityAndUltimateSlots(Transform parent)
        {
            Sprite ringSprite = OperatorAbilityHudController.GetOrCreateRadialRingSprite();

            BuildSingleAbilitySlot(
                parent,
                "TacticalAbilitySlot",
                new Vector2(-54f, 0f),
                "\u25C6", // Tactical diamond glyph
                "Q",
                ringSprite,
                out Image tacticalRing,
                out Image tacticalIcon,
                out TMP_Text tacticalValue);

            BuildSingleAbilitySlot(
                parent,
                "UltimateAbilitySlot",
                new Vector2(54f, 0f),
                "\u2605", // Ultimate star glyph
                "E",
                ringSprite,
                out Image ultimateRing,
                out Image ultimateIcon,
                out TMP_Text ultimateValue);

            var controller = parent.gameObject.AddComponent<OperatorAbilityHudController>();
            controller.ConfigureWidgets(
                tacticalRing,
                tacticalIcon,
                tacticalValue,
                ultimateRing,
                ultimateIcon,
                ultimateValue);
            return controller;
        }

        private static void BuildSingleAbilitySlot(
            Transform parent,
            string slotName,
            Vector2 anchoredPos,
            string glyph,
            string keyLabel,
            Sprite ringSprite,
            out Image ringImage,
            out Image iconImage,
            out TMP_Text valueText)
        {
            var slotGo = new GameObject(slotName, typeof(RectTransform));
            slotGo.transform.SetParent(parent, false);
            RectTransform slotRt = slotGo.GetComponent<RectTransform>();
            slotRt.anchorMin = new Vector2(0.5f, 0.5f);
            slotRt.anchorMax = new Vector2(0.5f, 0.5f);
            slotRt.anchoredPosition = anchoredPos;
            slotRt.sizeDelta = new Vector2(92f, 92f);

            // Background disc
            var bgGo = new GameObject("SlotBg", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(slotGo.transform, false);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgGo.GetComponent<Image>();
            bgImg.color = new Color(0.05f, 0.08f, 0.12f, 0.85f);
            bgImg.raycastTarget = false;

            // Track ring behind radial fill
            var trackGo = new GameObject("RingTrack", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(slotGo.transform, false);
            RectTransform trackRt = trackGo.GetComponent<RectTransform>();
            trackRt.anchorMin = Vector2.zero;
            trackRt.anchorMax = Vector2.one;
            trackRt.offsetMin = new Vector2(2f, 2f);
            trackRt.offsetMax = new Vector2(-2f, -2f);
            Image trackImg = trackGo.GetComponent<Image>();
            trackImg.sprite = ringSprite;
            trackImg.color = new Color(0.22f, 0.28f, 0.36f, 0.45f);
            trackImg.raycastTarget = false;

            // Active radial fill ring
            var ringGo = new GameObject("RingFill", typeof(RectTransform), typeof(Image));
            ringGo.transform.SetParent(slotGo.transform, false);
            RectTransform ringRt = ringGo.GetComponent<RectTransform>();
            ringRt.anchorMin = Vector2.zero;
            ringRt.anchorMax = Vector2.one;
            ringRt.offsetMin = new Vector2(2f, 2f);
            ringRt.offsetMax = new Vector2(-2f, -2f);
            ringImage = ringGo.GetComponent<Image>();
            ringImage.sprite = ringSprite;
            ringImage.type = Image.Type.Filled;
            ringImage.fillMethod = Image.FillMethod.Radial360;
            ringImage.fillOrigin = (int)Image.Origin360.Top;
            ringImage.fillClockwise = true;
            ringImage.fillAmount = 1f;
            ringImage.raycastTarget = false;

            // Distinct icon backdrop image (tinted by state)
            var iconGo = new GameObject("GlyphBg", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(slotGo.transform, false);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(0f, 4f);
            iconRt.sizeDelta = new Vector2(44f, 44f);
            iconImage = iconGo.GetComponent<Image>();
            iconImage.color = new Color(0.18f, 0.24f, 0.32f, 0.0f);
            iconImage.raycastTarget = false;

            var glyphGo = new GameObject("Glyph", typeof(RectTransform), typeof(TextMeshProUGUI));
            glyphGo.transform.SetParent(iconGo.transform, false);
            RectTransform glyphRt = glyphGo.GetComponent<RectTransform>();
            glyphRt.anchorMin = Vector2.zero;
            glyphRt.anchorMax = Vector2.one;
            glyphRt.offsetMin = Vector2.zero;
            glyphRt.offsetMax = Vector2.zero;
            var glyphTmp = glyphGo.GetComponent<TextMeshProUGUI>();
            glyphTmp.text = glyph;
            glyphTmp.fontSize = 30f;
            glyphTmp.alignment = TextAlignmentOptions.Center;
            glyphTmp.color = Color.white;
            glyphTmp.raycastTarget = false;

            // Cooldown seconds / charge percentage text (hidden when Ready/Active)
            var valGo = new GameObject("StateValue", typeof(RectTransform), typeof(TextMeshProUGUI));
            valGo.transform.SetParent(slotGo.transform, false);
            RectTransform valRt = valGo.GetComponent<RectTransform>();
            valRt.anchorMin = new Vector2(0.5f, 0.5f);
            valRt.anchorMax = new Vector2(0.5f, 0.5f);
            valRt.anchoredPosition = new Vector2(0f, -18f);
            valRt.sizeDelta = new Vector2(76f, 22f);
            valueText = valGo.GetComponent<TextMeshProUGUI>();
            valueText.text = string.Empty;
            valueText.fontSize = 16f;
            valueText.fontStyle = FontStyles.Bold;
            valueText.alignment = TextAlignmentOptions.Center;
            valueText.color = Color.white;
            valueText.raycastTarget = false;
            valueText.enabled = false;

            // Key/button label chip (no instructional tip text)
            var keyGo = new GameObject("KeyBadge", typeof(RectTransform), typeof(Image));
            keyGo.transform.SetParent(slotGo.transform, false);
            RectTransform keyRt = keyGo.GetComponent<RectTransform>();
            keyRt.anchorMin = new Vector2(0.5f, 0f);
            keyRt.anchorMax = new Vector2(0.5f, 0f);
            keyRt.anchoredPosition = new Vector2(0f, -2f);
            keyRt.sizeDelta = new Vector2(28f, 18f);
            Image keyBg = keyGo.GetComponent<Image>();
            keyBg.color = new Color(0.12f, 0.16f, 0.22f, 0.95f);
            keyBg.raycastTarget = false;

            var keyTextGo = new GameObject("KeyLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            keyTextGo.transform.SetParent(keyGo.transform, false);
            RectTransform keyTextRt = keyTextGo.GetComponent<RectTransform>();
            keyTextRt.anchorMin = Vector2.zero;
            keyTextRt.anchorMax = Vector2.one;
            keyTextRt.offsetMin = Vector2.zero;
            keyTextRt.offsetMax = Vector2.zero;
            var keyTmp = keyTextGo.GetComponent<TextMeshProUGUI>();
            keyTmp.text = keyLabel;
            keyTmp.fontSize = 12f;
            keyTmp.fontStyle = FontStyles.Bold;
            keyTmp.alignment = TextAlignmentOptions.Center;
            keyTmp.color = new Color(0.88f, 0.94f, 1f, 1f);
            keyTmp.raycastTarget = false;
        }

        private static DraggableHudWidget CreateWidget(
            RectTransform parent,
            HudControlId controlId,
            string label,
            Vector2 size,
            Color backgroundColor,
            bool isAimPad)
        {
            var widgetGo = new GameObject($"Widget_{controlId}", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            widgetGo.transform.SetParent(parent, false);

            RectTransform rt = widgetGo.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            Image bg = widgetGo.GetComponent<Image>();
            bg.color = backgroundColor;
            bg.raycastTarget = !isAimPad;

            if (!isAimPad)
            {
                widgetGo.AddComponent<Button>();
            }

            // Cyan selection ring shown during Hold-and-Drag edit mode
            var ringGo = new GameObject("SelectionRing", typeof(RectTransform), typeof(Image));
            ringGo.transform.SetParent(widgetGo.transform, false);
            RectTransform ringRt = ringGo.GetComponent<RectTransform>();
            ringRt.anchorMin = Vector2.zero;
            ringRt.anchorMax = Vector2.one;
            ringRt.offsetMin = new Vector2(-4f, -4f);
            ringRt.offsetMax = new Vector2(4f, 4f);
            Image ringImg = ringGo.GetComponent<Image>();
            ringImg.color = DraggableHudWidget.SelectionCyanColor;
            ringImg.raycastTarget = false;
            ringImg.enabled = false;

            // Label
            TMP_Text labelText = CreateTmpText("Label", widgetGo.transform, label, 18f, TextAlignmentOptions.Center);
            RectTransform labelRt = labelText.rectTransform;
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;
            labelText.raycastTarget = false;

            DraggableHudWidget widget = widgetGo.AddComponent<DraggableHudWidget>();
            widget.Configure(controlId, ringImg, DraggableHudWidget.DefaultLongPressThresholdSec);
            return widget;
        }

        private static void BuildCenterReticle(RectTransform safeAreaRoot)
        {
            var reticleGo = new GameObject("CenterReticle", typeof(RectTransform));
            reticleGo.transform.SetParent(safeAreaRoot, false);
            RectTransform rt = reticleGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(24f, 24f);

            var dotGo = new GameObject("CrosshairDot", typeof(RectTransform), typeof(Image));
            dotGo.transform.SetParent(reticleGo.transform, false);
            RectTransform dotRt = dotGo.GetComponent<RectTransform>();
            dotRt.anchorMin = new Vector2(0.5f, 0.5f);
            dotRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotRt.sizeDelta = new Vector2(4f, 4f);
            Image dotImg = dotGo.GetComponent<Image>();
            dotImg.color = new Color(1f, 1f, 1f, 0.85f);
            dotImg.raycastTarget = false;
        }

        private static GameObject BuildTraversalPromptBanner(
            RectTransform safeAreaRoot,
            out Image backgroundImage,
            out TMP_Text promptText)
        {
            var bannerGo = new GameObject("TraversalPromptBanner", typeof(RectTransform), typeof(Image));
            bannerGo.transform.SetParent(safeAreaRoot, false);
            RectTransform rt = bannerGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.32f, 0.34f);
            rt.anchorMax = new Vector2(0.68f, 0.41f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            backgroundImage = bannerGo.GetComponent<Image>();
            backgroundImage.color = new Color(0.06f, 0.11f, 0.17f, 0.82f);
            backgroundImage.raycastTarget = false;

            promptText = CreateTmpText("PromptText", bannerGo.transform, string.Empty, 18f, TextAlignmentOptions.Center);
            promptText.enableAutoSizing = true;
            promptText.fontSizeMin = 12f;
            promptText.fontSizeMax = 20f;
            RectTransform trt = promptText.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10f, 4f);
            trt.offsetMax = new Vector2(-10f, -4f);
            promptText.raycastTarget = false;

            bannerGo.SetActive(false);
            return bannerGo;
        }

        private static GameObject BuildSectorProgressPanel(
            RectTransform safeAreaRoot,
            out TMP_Text sectorProgressText,
            out TMP_Text sectorHintText,
            out TMP_Text objectiveBeatText)
        {
            var panelGo = new GameObject("Level1SectorProgressPanel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(safeAreaRoot, false);
            RectTransform rt = panelGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.24f, 0.76f);
            rt.anchorMax = new Vector2(0.76f, 0.88f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image bg = panelGo.GetComponent<Image>();
            bg.color = new Color(0.05f, 0.08f, 0.13f, 0.78f);
            bg.raycastTarget = false;

            sectorProgressText = CreateTmpText("SectorProgressText", panelGo.transform, "SECTOR 1/6", 16f, TextAlignmentOptions.Left);
            sectorProgressText.enableAutoSizing = true;
            sectorProgressText.fontSizeMin = 12f;
            sectorProgressText.fontSizeMax = 17f;
            sectorProgressText.color = DraggableHudWidget.SelectionCyanColor;
            RectTransform prt = sectorProgressText.rectTransform;
            prt.anchorMin = new Vector2(0.03f, 0.56f);
            prt.anchorMax = new Vector2(0.32f, 0.96f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;
            sectorProgressText.raycastTarget = false;

            sectorHintText = CreateTmpText("SectorHintText", panelGo.transform, "CLEAR BREACH ENTRY", 14f, TextAlignmentOptions.Right);
            sectorHintText.enableAutoSizing = true;
            sectorHintText.fontSizeMin = 10f;
            sectorHintText.fontSizeMax = 15f;
            RectTransform hrt = sectorHintText.rectTransform;
            hrt.anchorMin = new Vector2(0.33f, 0.56f);
            hrt.anchorMax = new Vector2(0.97f, 0.96f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;
            sectorHintText.raycastTarget = false;

            objectiveBeatText = CreateTmpText("ObjectiveBeatText", panelGo.transform, string.Empty, 13f, TextAlignmentOptions.Left);
            objectiveBeatText.enableAutoSizing = true;
            objectiveBeatText.fontSizeMin = 10f;
            objectiveBeatText.fontSizeMax = 14f;
            objectiveBeatText.color = new Color(0.88f, 0.94f, 1.0f, 0.95f);
            objectiveBeatText.textWrappingMode = TextWrappingModes.Normal;
            RectTransform ort = objectiveBeatText.rectTransform;
            ort.anchorMin = new Vector2(0.03f, 0.06f);
            ort.anchorMax = new Vector2(0.97f, 0.54f);
            ort.offsetMin = Vector2.zero;
            ort.offsetMax = Vector2.zero;
            objectiveBeatText.raycastTarget = false;

            return panelGo;
        }

        private static TMP_Text BuildTopScoreBar(RectTransform safeAreaRoot)
        {
            var barGo = new GameObject("TopScoreBar", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(safeAreaRoot, false);
            RectTransform rt = barGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.35f, 0.90f);
            rt.anchorMax = new Vector2(0.65f, 0.98f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image bg = barGo.GetComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.12f, 0.72f);
            bg.raycastTarget = false;

            TMP_Text text = CreateTmpText("ScoreText", barGo.transform, "ALPHA 00  |  05:00  |  00 BRAVO", 22f, TextAlignmentOptions.Center);
            RectTransform trt = text.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            text.raycastTarget = false;
            return text;
        }

        private static TMP_Text BuildKillFeedPanel(RectTransform safeAreaRoot)
        {
            var feedGo = new GameObject("KillFeedPanel", typeof(RectTransform), typeof(Image));
            feedGo.transform.SetParent(safeAreaRoot, false);
            RectTransform rt = feedGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.74f, 0.80f);
            rt.anchorMax = new Vector2(0.98f, 0.97f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image bg = feedGo.GetComponent<Image>();
            bg.color = new Color(0.05f, 0.07f, 0.10f, 0.45f);
            bg.raycastTarget = false;

            TMP_Text feedText = CreateTmpText("KillFeedText", feedGo.transform, "TDM READY — 4v4", 16f, TextAlignmentOptions.TopRight);
            RectTransform trt = feedText.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 8f);
            trt.offsetMax = new Vector2(-8f, -8f);
            feedText.raycastTarget = false;
            return feedText;
        }

        private static GameObject BuildInspectorBar(
            RectTransform safeAreaRoot,
            HudLayoutEditorController editorController,
            out TMP_Text selectedLabel,
            out Slider scaleSlider,
            out Slider opacitySlider,
            out Toggle snapToggle)
        {
            var barGo = new GameObject("HudInspectorBar", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(safeAreaRoot, false);
            RectTransform rt = barGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.10f, 0.82f);
            rt.anchorMax = new Vector2(0.90f, 0.91f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            barGo.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.13f, 0.92f);

            HorizontalLayoutGroup hlg = barGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.padding = new RectOffset(12, 12, 6, 6);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            selectedLabel = CreateTmpText("SelectedLabel", barGo.transform, "FireButton (1.00x)", 16f, TextAlignmentOptions.Left);
            scaleSlider = CreateSlider("ScaleSlider", barGo.transform, HudLayoutValidator.MinScale, HudLayoutValidator.MaxScale, 1.0f);
            opacitySlider = CreateSlider("OpacitySlider", barGo.transform, HudLayoutValidator.MinOpacity, HudLayoutValidator.MaxOpacity, 0.85f);
            snapToggle = CreateToggle("SnapGridToggle", barGo.transform, "Grid", true);

            CreateButton("Preset1Btn", barGo.transform, "Preset 1", () => editorController.LoadPreset(1));
            CreateButton("Preset2Btn", barGo.transform, "Preset 2", () => editorController.LoadPreset(2));
            CreateButton("ResetBtn", barGo.transform, "Reset", () => editorController.ResetToDefault(1));
            CreateButton("DoneBtn", barGo.transform, "Save & Done", () => editorController.ExitEditMode(true));

            barGo.SetActive(false);
            return barGo;
        }

        private static GameObject BuildScrollableSettingsDrawer(
            RectTransform safeAreaRoot,
            AutoFireCoordinator autoFire,
            TouchInputBridge touchBridge,
            HudLayoutEditorController editorController,
            out ScrollRect scrollRect,
            out TMP_Text fireModeLabel)
        {
            var drawerGo = new GameObject("SettingsDrawer", typeof(RectTransform), typeof(Image));
            drawerGo.transform.SetParent(safeAreaRoot, false);
            RectTransform drawerRt = drawerGo.GetComponent<RectTransform>();
            drawerRt.anchorMin = new Vector2(0.04f, 0.12f);
            drawerRt.anchorMax = new Vector2(0.42f, 0.86f);
            drawerRt.offsetMin = Vector2.zero;
            drawerRt.offsetMax = Vector2.zero;
            drawerGo.GetComponent<Image>().color = new Color(0.06f, 0.08f, 0.12f, 0.94f);

            var scrollGo = new GameObject("SettingsScrollView", typeof(RectTransform), typeof(ScrollRect));
            scrollGo.transform.SetParent(drawerGo.transform, false);
            RectTransform scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(12f, 12f);
            scrollRt.offsetMax = new Vector2(-12f, -12f);

            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            RectTransform viewportRt = viewportGo.GetComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.offsetMin = Vector2.zero;
            viewportRt.offsetMax = Vector2.zero;
            viewportGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);
            RectTransform contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect = scrollGo.GetComponent<ScrollRect>();
            scrollRect.viewport = viewportRt;
            scrollRect.content = contentRt;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            CreateDrawerHeader(contentRt, "COMBAT & CONTROLS");

            Button fireModeBtn = CreateButton("FireModeToggleBtn", contentRt, "Fire Mode: Auto-Fire", null);
            fireModeLabel = fireModeBtn.GetComponentInChildren<TMP_Text>();
            TMP_Text capturedFireLabel = fireModeLabel;
            fireModeBtn.onClick.AddListener(() =>
            {
                FireMode next = autoFire.ToggleFireMode();
                if (capturedFireLabel != null)
                {
                    capturedFireLabel.text = next == FireMode.AutoFire ? "Fire Mode: Auto-Fire" : "Fire Mode: Manual-Fire";
                }
            });

            Slider sensSlider = CreateSlider("LookSensitivitySlider", contentRt, 0.3f, 3.0f, touchBridge.HorizontalSensitivity);
            sensSlider.onValueChanged.AddListener(v =>
            {
                touchBridge.HorizontalSensitivity = v;
                touchBridge.VerticalSensitivity = v * 0.88f;
            });

            Slider assistSlider = CreateSlider("AimAssistSlider", contentRt, 0.0f, 1.0f, touchBridge.AimAssistStrength);
            assistSlider.onValueChanged.AddListener(v => touchBridge.AimAssistStrength = v);

            CreateButton("CustomizeHudBtn", contentRt, "Customize HUD (Hold & Drag)", () =>
            {
                drawerGo.SetActive(false);
                editorController.EnterEditMode();
            });

            CreateDrawerHeader(contentRt, "OPERATOR LOADOUT QUICK VIEW");
            CreateDrawerRow(contentRt, "Vanguard | AR-9 Pulse Rifle | Kestrel .44");
            CreateDrawerRow(contentRt, "Phantom | Vector-K SMG | Sonar Pulse Dart");
            CreateDrawerRow(contentRt, "Aegis | Breacher-12 | Aegis Barricade");
            CreateDrawerRow(contentRt, "Pulse | Longbow Railgun | Nano-Mend Field");

            CreateButton("CloseSettingsBtn", contentRt, "Close Settings", () => drawerGo.SetActive(false));

            drawerGo.SetActive(false);
            return drawerGo;
        }

        private static void BuildUtilityButtons(
            RectTransform safeAreaRoot,
            HudLayoutEditorController editorController,
            GameObject settingsDrawerRoot)
        {
            var container = new GameObject("UtilityButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            container.transform.SetParent(safeAreaRoot, false);
            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.02f, 0.89f);
            rt.anchorMax = new Vector2(0.24f, 0.97f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            HorizontalLayoutGroup hlg = container.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            CreateButton("SettingsBtn", container.transform, "SETTINGS", () =>
            {
                settingsDrawerRoot.SetActive(!settingsDrawerRoot.activeSelf);
            });

            CreateButton("EditHudBtn", container.transform, "EDIT HUD", () =>
            {
                if (editorController.IsEditMode)
                {
                    editorController.ExitEditMode(true);
                }
                else
                {
                    Transform touchLayer = safeAreaRoot.Find("HudControlsLayer");
                    if (touchLayer != null)
                    {
                        touchLayer.gameObject.SetActive(true);
                    }
                    settingsDrawerRoot.SetActive(false);
                    editorController.EnterEditMode();
                }
            });
        }

        private static RectTransform CreateFullStretchPanel(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static TMP_Text CreateTmpText(
            string name,
            Transform parent,
            string content,
            float fontSize,
            TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = Color.white;
            return tmp;
        }

        private static Button CreateButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.16f, 0.22f, 0.31f, 0.92f);

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = 48f;

            Button btn = go.GetComponent<Button>();
            if (onClick != null)
            {
                btn.onClick.AddListener(onClick);
            }

            TMP_Text txt = CreateTmpText("Text", go.transform, label, 16f, TextAlignmentOptions.Center);
            RectTransform trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            txt.raycastTarget = false;

            return btn;
        }

        private static Slider CreateSlider(string name, Transform parent, float min, float max, float initial)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = 36f;

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(go.transform, false);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.35f);
            bgRt.anchorMax = new Vector2(1f, 0.65f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            bgGo.GetComponent<Image>().color = new Color(0.2f, 0.24f, 0.3f, 1f);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(go.transform, false);
            RectTransform handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(20f, 28f);
            handleGo.GetComponent<Image>().color = DraggableHudWidget.SelectionCyanColor;

            Slider slider = go.GetComponent<Slider>();
            slider.targetGraphic = handleGo.GetComponent<Image>();
            slider.handleRect = handleRt;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = Mathf.Clamp(initial, min, max);
            return slider;
        }

        private static Toggle CreateToggle(string name, Transform parent, string label, bool initial)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Toggle), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.14f, 0.20f, 0.28f, 0.90f);
            go.GetComponent<LayoutElement>().preferredHeight = 40f;

            var checkGo = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            checkGo.transform.SetParent(go.transform, false);
            RectTransform checkRt = checkGo.GetComponent<RectTransform>();
            checkRt.anchorMin = new Vector2(0.05f, 0.2f);
            checkRt.anchorMax = new Vector2(0.25f, 0.8f);
            checkRt.offsetMin = Vector2.zero;
            checkRt.offsetMax = Vector2.zero;
            Image checkImg = checkGo.GetComponent<Image>();
            checkImg.color = DraggableHudWidget.SelectionCyanColor;

            Toggle toggle = go.GetComponent<Toggle>();
            toggle.graphic = checkImg;
            toggle.isOn = initial;

            TMP_Text txt = CreateTmpText("Label", go.transform, label, 15f, TextAlignmentOptions.Center);
            RectTransform trt = txt.rectTransform;
            trt.anchorMin = new Vector2(0.28f, 0f);
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            txt.raycastTarget = false;

            return toggle;
        }

        private static void CreateDrawerHeader(Transform parent, string title)
        {
            TMP_Text txt = CreateTmpText($"Header_{title}", parent, title, 18f, TextAlignmentOptions.Left);
            LayoutElement le = txt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 34f;
        }

        private static void CreateDrawerRow(Transform parent, string text)
        {
            var rowGo = new GameObject("Row", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            rowGo.transform.SetParent(parent, false);
            rowGo.GetComponent<Image>().color = new Color(0.11f, 0.14f, 0.20f, 0.85f);
            rowGo.GetComponent<LayoutElement>().preferredHeight = 44f;

            TMP_Text txt = CreateTmpText("Label", rowGo.transform, text, 15f, TextAlignmentOptions.Left);
            RectTransform trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10f, 0f);
            trt.offsetMax = new Vector2(-10f, 0f);
        }

        private static void WireButtonAction(GameObject go, UnityEngine.Events.UnityAction action)
        {
            Button btn = go.GetComponent<Button>();
            if (btn != null && action != null)
            {
                btn.onClick.AddListener(action);
            }
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }
    }
}
