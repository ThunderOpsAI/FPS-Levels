using System;
using FPS.Core.Catalog;
using FPS.Core.Models;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace VanguardBreach.View.UI
{
    public enum LoadingReconMapMode
    {
        StorySixSector = 0,
        MultiplayerThreeLane = 1,
        HangarHub = 2
    }

    /// <summary>
    /// Reusable opaque uGUI AAA tactical loading screen overlay featuring:
    /// - Top operation bar
    /// - Left Operator Dossier Card with live 3D armed operator preview (via binder hooks)
    /// - Right procedural Tactical Recon Map (6-sector Story or 3-lane Arena) + intel/tips
    /// - Bottom segmented telemetry progress bar with optional confirm-to-deploy (3.5s auto fallback)
    /// </summary>
    public sealed class LoadingScreenOverlay : MonoBehaviour
    {
        private const string SelectedOperatorPrefKey = "vanguard_selected_operator";
        private const string SelectedPrimaryWeaponPrefKey = "vanguard_selected_primary_weapon";
        private const string SelectedSidearmPrefKey = "vanguard_selected_sidearm";
        private const float AutoDeployFallbackSeconds = 3.5f;
        private const int ProgressSegmentCount = 20;

        private static readonly string[] TacticalTips =
        {
            "TIP: Use cover and flank routes in Sector 02 Cargo Yard to bypass sentry fire.",
            "TIP: Headshots deal bonus damage. Tap-fire the AR-9 or Longbow at long range.",
            "TIP: Tether anchors, ziplines, and jump pads let you claim elevated sightlines fast.",
            "TIP: Watch for plasma vents and coolant hazards in Sectors 04–05 — hold the catwalks.",
            "TIP: Ablative plates restore shield integrity before pushing the Extraction Dock."
        };

        private static readonly string[] StorySectorLabels =
        {
            "01\nENTRY",
            "02\nCARGO",
            "03\nTOWER",
            "04\nCONDUIT",
            "05\nREACTOR",
            "06\nEXTRACT"
        };

        /// <summary>
        /// Cycle-free binder hook registered by FPS.View.Integration to attach
        /// <c>OperatorShowcasePreview</c> onto the loading screen RawImage.
        /// </summary>
        public static Func<RawImage, Color, Component> OperatorPreviewBinder { get; set; }

        /// <summary>
        /// Extended cycle-free binder hook that passes operatorId, weaponId, and accentColor
        /// so the loading screen renders the exact armed operator loadout in 3D.
        /// </summary>
        public static Func<RawImage, string, string, Color, Component> OperatorWeaponPreviewBinder { get; set; }

        private readonly DefaultCatalogRegistry _catalog = new DefaultCatalogRegistry();

        private GameObject _root;
        private Image _backdropImage;
        private Image _topAccentRule;
        private Image _dossierAccentBar;
        private Image _dossierFrameBorder;
        private RawImage _operatorPreviewImage;
        private Component _attachedPreviewComponent;
        private TMP_Text _operationEyebrowText;
        private TMP_Text _titleText;
        private TMP_Text _subheaderText;
        private TMP_Text _operatorNameText;
        private TMP_Text _operatorRoleText;
        private TMP_Text _weaponText;
        private TMP_Text _sidearmText;
        private GameObject _reconMapRoot;
        private GameObject _storyMapGroup;
        private GameObject _arenaMapGroup;
        private TMP_Text _mapHeaderText;
        private TMP_Text _objectiveBriefText;
        private TMP_Text _tipText;
        private TMP_Text _statusTickerText;
        private TMP_Text _progressPercentText;
        private TMP_Text _deployPromptText;
        private Image _progressFill;
        private Image[] _progressSegments;
        private Button _confirmDeployButton;

        private float _currentProgress;
        private float _readyWaitElapsed;
        private bool _requireConfirmOnReady;
        private bool _waitingForConfirm;
        private Action _onConfirmDeploy;
        private LoadingReconMapMode _mapMode = LoadingReconMapMode.StorySixSector;

        public bool IsVisible => _root != null && _root.activeSelf;
        public Color BackdropColor => _backdropImage != null ? _backdropImage.color : Color.clear;
        public string DisplayedOperatorName => _operatorNameText != null ? _operatorNameText.text : string.Empty;
        public string DisplayedOperatorRole => _operatorRoleText != null ? _operatorRoleText.text : string.Empty;
        public string DisplayedWeaponName => _weaponText != null ? _weaponText.text : string.Empty;
        public string DisplayedSidearmName => _sidearmText != null ? _sidearmText.text : string.Empty;
        public string DisplayedProgressPercent => _progressPercentText != null ? _progressPercentText.text : string.Empty;
        public string DisplayedStatusText => _statusTickerText != null ? _statusTickerText.text : string.Empty;
        public LoadingReconMapMode DisplayedMapMode => _mapMode;
        public GameObject ReconMapRoot => _reconMapRoot;
        public bool IsWaitingForConfirm => _waitingForConfirm;
        public bool RequireConfirmOnReady => _requireConfirmOnReady;
        public Component AttachedPreviewComponent => _attachedPreviewComponent;

        public void Show(
            string title,
            float progress = 0f,
            int tipIndex = -1,
            string operatorId = null,
            string weaponId = null)
        {
            Show(
                title,
                progress,
                tipIndex,
                operatorId,
                weaponId,
                subtitle: null,
                requireConfirmOnReady: false,
                onConfirmDeploy: null);
        }

        public void Show(
            string title,
            float progress,
            int tipIndex,
            string operatorId,
            string weaponId,
            string subtitle,
            bool requireConfirmOnReady,
            Action onConfirmDeploy)
        {
            EnsureBuilt();
            _root.SetActive(true);
            _requireConfirmOnReady = requireConfirmOnReady;
            _waitingForConfirm = false;
            _readyWaitElapsed = 0f;
            _onConfirmDeploy = onConfirmDeploy;

            string resolvedTitle = string.IsNullOrEmpty(title) ? "OPERATION // FOUNDRY BREACH" : title.ToUpperInvariant();
            _titleText.text = resolvedTitle;

            bool isHub = IsHangarHubTitle(resolvedTitle, subtitle);
            bool isStory = !isHub && IsStoryTitle(resolvedTitle, subtitle);
            _mapMode = isHub
                ? LoadingReconMapMode.HangarHub
                : (isStory ? LoadingReconMapMode.StorySixSector : LoadingReconMapMode.MultiplayerThreeLane);
            if (_storyMapGroup != null) _storyMapGroup.SetActive(isStory);
            if (_arenaMapGroup != null) _arenaMapGroup.SetActive(!isStory);

            if (_operationEyebrowText != null)
            {
                _operationEyebrowText.text = isHub
                    ? "VANGUARD COMMAND  •  2046 SECURE HUB LINK"
                    : (isStory
                        ? "OPERATION // SOLO CAMPAIGN  •  2046 SECURE UPLINK"
                        : "OPERATION // COMBAT SIMULATION  •  2046 ARENA LINK");
            }

            if (_subheaderText != null)
            {
                _subheaderText.text = !string.IsNullOrEmpty(subtitle)
                    ? subtitle.ToUpperInvariant()
                    : (isHub
                        ? "HANGAR BAY 01  //  LOADOUT & PLAYLISTS"
                        : (isStory
                            ? "FOUNDRY COMPLEX  //  6 SECTORS  •  144M × 144M"
                            : "FOUNDRY ARENA  //  3-LANE TACTICAL GRID"));
            }

            if (_mapHeaderText != null)
            {
                _mapHeaderText.text = isHub
                    ? "COMMAND HUB  //  ACTIVE DEPLOYMENT SECTOR"
                    : (isStory
                        ? "TACTICAL RECON  //  6-SECTOR INSERTION ROUTE"
                        : "TACTICAL RECON  //  3-LANE ARENA SCHEMATIC");
            }

            if (_objectiveBriefText != null)
            {
                _objectiveBriefText.text = isHub
                    ? "STATUS: Returning to Hangar Lobby. Review active operator loadout, inspect Gunsmith attachments, or queue for next operation."
                    : (isStory
                        ? "OBJECTIVE: Breach Entry Trench (S-01), fight through Cargo, Tower, Conduit & Reactor, and secure the Valkyrie-4 Extraction Dock (S-06)."
                        : "OBJECTIVE: Control center sightlines, rotate across flank lanes, and coordinate tactical abilities with your squad to hit score limit.");
            }

            int idx = tipIndex >= 0
                ? tipIndex % TacticalTips.Length
                : UnityEngine.Random.Range(0, TacticalTips.Length);
            _tipText.text = TacticalTips[idx];

            string resolvedOpId = !string.IsNullOrEmpty(operatorId)
                ? operatorId
                : PlayerPrefs.GetString(SelectedOperatorPrefKey, "op_vanguard");
            string resolvedWeaponId = !string.IsNullOrEmpty(weaponId)
                ? weaponId
                : PlayerPrefs.GetString(SelectedPrimaryWeaponPrefKey, "wpn_ar9_pulse");
            string resolvedSidearmId = PlayerPrefs.GetString(SelectedSidearmPrefKey, "wpn_magnum_sidearm");

            Color accentColor = new Color(0.18f, 0.76f, 1f, 1f);
            if (_catalog.TryGetOperator(resolvedOpId, out OperatorDefinition opDef))
            {
                _operatorNameText.text = opDef.DisplayName.ToUpperInvariant();
                _operatorRoleText.text = $"{opDef.Role.ToString().ToUpperInvariant()}  //  {opDef.TacticalAbility.DisplayName.ToUpperInvariant()}";
                if (ColorUtility.TryParseHtmlString(opDef.AccentColorHex, out Color parsed))
                {
                    accentColor = parsed;
                }
            }
            else
            {
                _operatorNameText.text = resolvedOpId.ToUpperInvariant();
                _operatorRoleText.text = "OPERATOR";
            }

            _operatorNameText.color = accentColor;
            if (_dossierAccentBar != null) _dossierAccentBar.color = accentColor;
            if (_dossierFrameBorder != null) _dossierFrameBorder.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.45f);
            if (_topAccentRule != null) _topAccentRule.color = accentColor;

            if (_catalog.TryGetWeapon(resolvedWeaponId, out WeaponDefinition weaponDef))
            {
                _weaponText.text = $"PRIMARY:  {weaponDef.DisplayName.ToUpperInvariant()}";
            }
            else
            {
                _weaponText.text = $"PRIMARY:  {resolvedWeaponId.ToUpperInvariant()}";
            }

            if (_sidearmText != null)
            {
                if (_catalog.TryGetWeapon(resolvedSidearmId, out WeaponDefinition sidearmDef))
                {
                    _sidearmText.text = $"SIDEARM:  {sidearmDef.DisplayName.ToUpperInvariant()}";
                }
                else
                {
                    _sidearmText.text = $"SIDEARM:  {resolvedSidearmId.ToUpperInvariant()}";
                }
            }

            if (_confirmDeployButton != null) _confirmDeployButton.gameObject.SetActive(false);
            if (_deployPromptText != null) _deployPromptText.text = string.Empty;

            SetProgress(progress);

            CleanupPreview();
            if (_operatorPreviewImage != null)
            {
                if (OperatorWeaponPreviewBinder != null)
                {
                    _attachedPreviewComponent = OperatorWeaponPreviewBinder.Invoke(
                        _operatorPreviewImage,
                        resolvedOpId,
                        resolvedWeaponId,
                        accentColor);
                }
                else if (OperatorPreviewBinder != null)
                {
                    _attachedPreviewComponent = OperatorPreviewBinder.Invoke(_operatorPreviewImage, accentColor);
                }
            }
        }

        public void SetProgress(float progress)
        {
            _currentProgress = Mathf.Clamp01(progress);

            if (_progressFill != null)
            {
                _progressFill.fillAmount = _currentProgress;
            }

            if (_progressSegments != null)
            {
                int lit = Mathf.RoundToInt(_currentProgress * _progressSegments.Length);
                for (int i = 0; i < _progressSegments.Length; i++)
                {
                    if (_progressSegments[i] == null) continue;
                    _progressSegments[i].color = i < lit
                        ? new Color(0.20f, 0.86f, 1f, 0.96f)
                        : new Color(0.11f, 0.16f, 0.22f, 0.90f);
                }
            }

            if (_progressPercentText != null)
            {
                _progressPercentText.text = $"{Mathf.RoundToInt(_currentProgress * 100f)}%";
            }

            if (_statusTickerText != null)
            {
                if (_currentProgress >= 0.99f)
                {
                    _statusTickerText.text = "DEPLOYMENT READY";
                }
                else if (_currentProgress >= 0.65f)
                {
                    _statusTickerText.text = "CALIBRATING URP SHADERS...";
                }
                else if (_currentProgress >= 0.30f)
                {
                    _statusTickerText.text = "STREAMING SECTOR GEOMETRY...";
                }
                else
                {
                    _statusTickerText.text = "INITIALIZING TACTICAL UPLINK...";
                }
            }

            if (_currentProgress >= 0.99f && _requireConfirmOnReady && !_waitingForConfirm)
            {
                _waitingForConfirm = true;
                _readyWaitElapsed = 0f;
                if (_confirmDeployButton != null)
                {
                    _confirmDeployButton.gameObject.SetActive(true);
                }
                UpdateConfirmPromptText();
            }
        }

        public void ConfirmDeploy()
        {
            if (!_waitingForConfirm && _onConfirmDeploy == null)
            {
                return;
            }

            _waitingForConfirm = false;
            Action callback = _onConfirmDeploy;
            _onConfirmDeploy = null;
            if (_confirmDeployButton != null) _confirmDeployButton.gameObject.SetActive(false);
            if (_deployPromptText != null) _deployPromptText.text = string.Empty;
            callback?.Invoke();
        }

        private void Update()
        {
            if (!Application.isPlaying || !_waitingForConfirm)
            {
                return;
            }

            _readyWaitElapsed += Time.unscaledDeltaTime;
            UpdateConfirmPromptText();

            Keyboard kb = Keyboard.current;
            if ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                || _readyWaitElapsed >= AutoDeployFallbackSeconds)
            {
                ConfirmDeploy();
            }
        }

        private void UpdateConfirmPromptText()
        {
            if (_deployPromptText == null)
            {
                return;
            }

            float remaining = Mathf.Max(0f, AutoDeployFallbackSeconds - _readyWaitElapsed);
            _deployPromptText.text = $"TAP / [SPACE] TO DEPLOY  (AUTO {remaining:F1}s)";
        }

        public void Hide()
        {
            _waitingForConfirm = false;
            _onConfirmDeploy = null;
            CleanupPreview();
            if (_root != null)
            {
                _root.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            CleanupPreview();
        }

        private void CleanupPreview()
        {
            if (_attachedPreviewComponent != null)
            {
                if (_attachedPreviewComponent is IDisposable disposable)
                {
                    disposable.Dispose();
                }

                if (Application.isPlaying)
                {
                    Destroy(_attachedPreviewComponent);
                }
                else
                {
                    DestroyImmediate(_attachedPreviewComponent);
                }

                _attachedPreviewComponent = null;
            }

            if (_operatorPreviewImage != null)
            {
                _operatorPreviewImage.texture = null;
            }
        }

        private static bool IsHangarHubTitle(string titleUpper, string subtitle)
        {
            string combined = (titleUpper ?? string.Empty) + " " + (subtitle ?? string.Empty).ToUpperInvariant();
            return combined.Contains("HANGAR") || combined.Contains("HUB") || combined.Contains("BOOT");
        }

        private static bool IsStoryTitle(string titleUpper, string subtitle)
        {
            string combined = (titleUpper ?? string.Empty) + " " + (subtitle ?? string.Empty).ToUpperInvariant();
            if (combined.Contains("TDM") || combined.Contains("DEATHMATCH") || combined.Contains("DOMINATION")
                || combined.Contains("FREE-FOR-ALL") || combined.Contains("FFA") || combined.Contains("MULTIPLAYER")
                || combined.Contains("MAINSCENE") || combined.Contains("BOOT")
                || combined.Contains("HANGAR") || combined.Contains("HUB"))
            {
                return false;
            }

            return true;
        }

        private void EnsureBuilt()
        {
            if (_root != null)
            {
                return;
            }

            _root = new GameObject("LoadingScreenOverlay", typeof(RectTransform), typeof(Image));
            _root.transform.SetParent(transform, false);
            Stretch(_root.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

            _backdropImage = _root.GetComponent<Image>();
            _backdropImage.color = new Color(0.018f, 0.030f, 0.052f, 1f);
            _backdropImage.raycastTarget = true;

            // Subtle tactical grid framing lines (low overdraw, crisp 2046 look)
            CreateImage("GridLineTop", _root.transform, new Color(0.16f, 0.30f, 0.44f, 0.28f),
                new Vector2(0.04f, 0.86f), new Vector2(0.96f, 0.862f));
            CreateImage("GridLineBottom", _root.transform, new Color(0.16f, 0.30f, 0.44f, 0.28f),
                new Vector2(0.04f, 0.165f), new Vector2(0.96f, 0.167f));
            CreateImage("GridVLeft", _root.transform, new Color(0.16f, 0.30f, 0.44f, 0.14f),
                new Vector2(0.37f, 0.18f), new Vector2(0.3715f, 0.845f));

            // Top Operation Bar
            _topAccentRule = CreateImage("TopAccentRule", _root.transform, new Color(0.18f, 0.76f, 1f, 0.95f),
                new Vector2(0.04f, 0.955f), new Vector2(0.28f, 0.963f));
            _operationEyebrowText = CreateText("OperationEyebrow", _root.transform,
                "OPERATION // SOLO CAMPAIGN  •  2046 SECURE UPLINK", 15,
                new Vector2(0.04f, 0.922f), new Vector2(0.96f, 0.952f),
                new Color(0.32f, 0.82f, 1f), TextAlignmentOptions.Left);
            _titleText = CreateText("LoadingTitle", _root.transform, "OPERATION // FOUNDRY BREACH", 38,
                new Vector2(0.04f, 0.870f), new Vector2(0.66f, 0.925f),
                Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
            _subheaderText = CreateText("LoadingSubheader", _root.transform,
                "FOUNDRY COMPLEX  //  6 SECTORS  •  144M × 144M", 16,
                new Vector2(0.66f, 0.874f), new Vector2(0.96f, 0.920f),
                new Color(0.62f, 0.78f, 0.90f), TextAlignmentOptions.Right);

            // Left Operator Dossier Card
            _dossierFrameBorder = CreateImage("OperatorDossierBorder", _root.transform,
                new Color(0.18f, 0.76f, 1f, 0.45f), new Vector2(0.04f, 0.185f), new Vector2(0.355f, 0.840f));
            CreateImage("OperatorShowcaseBg", _root.transform,
                new Color(0.028f, 0.048f, 0.082f, 1f), new Vector2(0.0425f, 0.189f), new Vector2(0.3525f, 0.836f));
            _dossierAccentBar = CreateImage("DossierAccentBar", _root.transform,
                new Color(0.18f, 0.76f, 1f, 1f), new Vector2(0.0425f, 0.828f), new Vector2(0.3525f, 0.836f));

            CreateText("DossierTag", _root.transform, "OPERATOR DOSSIER", 13,
                new Vector2(0.055f, 0.795f), new Vector2(0.34f, 0.824f),
                new Color(0.56f, 0.74f, 0.86f), TextAlignmentOptions.Left);

            var previewGo = new GameObject("OperatorPreviewImage", typeof(RectTransform), typeof(RawImage));
            previewGo.transform.SetParent(_root.transform, false);
            Stretch(previewGo.GetComponent<RectTransform>(), new Vector2(0.052f, 0.34f), new Vector2(0.343f, 0.79f));
            _operatorPreviewImage = previewGo.GetComponent<RawImage>();
            _operatorPreviewImage.raycastTarget = false;

            CreateImage("DossierInfoPlate", _root.transform, new Color(0.018f, 0.032f, 0.056f, 0.96f),
                new Vector2(0.048f, 0.195f), new Vector2(0.347f, 0.335f));

            _operatorNameText = CreateText("OperatorName", _root.transform, "VANGUARD", 28,
                new Vector2(0.058f, 0.285f), new Vector2(0.337f, 0.332f),
                new Color(0.18f, 0.76f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);

            _operatorRoleText = CreateText("OperatorRole", _root.transform, "ASSAULT", 14,
                new Vector2(0.058f, 0.254f), new Vector2(0.337f, 0.285f),
                new Color(0.75f, 0.86f, 0.94f), TextAlignmentOptions.Left);

            _weaponText = CreateText("EquippedPrimary", _root.transform, "PRIMARY:  AR-9 PULSE RIFLE", 14,
                new Vector2(0.058f, 0.226f), new Vector2(0.337f, 0.253f),
                Color.white, TextAlignmentOptions.Left, FontStyles.Bold);

            _sidearmText = CreateText("EquippedSidearm", _root.transform, "SIDEARM:  KESTREL .44", 13,
                new Vector2(0.058f, 0.200f), new Vector2(0.337f, 0.225f),
                new Color(0.62f, 0.74f, 0.84f), TextAlignmentOptions.Left);

            // Right Tactical Recon Map & Intel Panel
            CreateImage("ReconPanelBg", _root.transform, new Color(0.025f, 0.045f, 0.076f, 0.96f),
                new Vector2(0.385f, 0.185f), new Vector2(0.96f, 0.840f));
            CreateImage("ReconTopAccent", _root.transform, new Color(0.24f, 0.70f, 0.96f, 0.75f),
                new Vector2(0.385f, 0.833f), new Vector2(0.96f, 0.840f));

            _mapHeaderText = CreateText("MapHeader", _root.transform,
                "TACTICAL RECON  //  6-SECTOR INSERTION ROUTE", 15,
                new Vector2(0.405f, 0.785f), new Vector2(0.94f, 0.822f),
                new Color(0.42f, 0.84f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);

            BuildReconMap(new Vector2(0.405f, 0.415f), new Vector2(0.94f, 0.775f));

            CreateImage("IntelDivider", _root.transform, new Color(0.18f, 0.34f, 0.48f, 0.55f),
                new Vector2(0.405f, 0.390f), new Vector2(0.94f, 0.394f));

            _objectiveBriefText = CreateText("ObjectiveBrief", _root.transform, string.Empty, 17,
                new Vector2(0.405f, 0.295f), new Vector2(0.94f, 0.380f),
                new Color(0.86f, 0.92f, 0.98f), TextAlignmentOptions.TopLeft);

            CreateImage("TipCardBg", _root.transform, new Color(0.04f, 0.078f, 0.125f, 0.92f),
                new Vector2(0.405f, 0.205f), new Vector2(0.94f, 0.280f));
            CreateImage("TipAccentBar", _root.transform, new Color(0.98f, 0.72f, 0.22f, 0.95f),
                new Vector2(0.405f, 0.205f), new Vector2(0.410f, 0.280f));
            _tipText = CreateText("LoadingTip", _root.transform, string.Empty, 16,
                new Vector2(0.422f, 0.209f), new Vector2(0.93f, 0.276f),
                new Color(0.82f, 0.89f, 0.95f), TextAlignmentOptions.Left);

            // Bottom Segmented Telemetry Progress Bar
            _statusTickerText = CreateText("StatusTicker", _root.transform,
                "INITIALIZING TACTICAL UPLINK...", 16,
                new Vector2(0.04f, 0.112f), new Vector2(0.55f, 0.148f),
                new Color(0.66f, 0.88f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);

            _deployPromptText = CreateText("DeployPrompt", _root.transform, string.Empty, 15,
                new Vector2(0.42f, 0.112f), new Vector2(0.83f, 0.148f),
                new Color(0.32f, 0.98f, 0.62f), TextAlignmentOptions.Center, FontStyles.Bold);

            _progressPercentText = CreateText("ProgressPercent", _root.transform, "0%", 26,
                new Vector2(0.84f, 0.105f), new Vector2(0.96f, 0.152f),
                Color.white, TextAlignmentOptions.Right, FontStyles.Bold);

            // Underlying continuous fill bar for exact fractional progress checks
            var barBg = CreateImage("ProgressBg", _root.transform, new Color(0.08f, 0.12f, 0.17f, 1f),
                new Vector2(0.04f, 0.072f), new Vector2(0.96f, 0.098f));
            var barFill = CreateImage("ProgressFill", barBg.transform, new Color(0.18f, 0.82f, 0.95f, 0.35f),
                Vector2.zero, Vector2.one);
            _progressFill = barFill;
            _progressFill.type = Image.Type.Filled;
            _progressFill.fillMethod = Image.FillMethod.Horizontal;
            _progressFill.fillAmount = 0f;

            // Segmented blocks layered over the bar
            _progressSegments = new Image[ProgressSegmentCount];
            float totalW = 0.92f;
            float segGap = 0.004f;
            float segW = (totalW - segGap * (ProgressSegmentCount - 1)) / ProgressSegmentCount;
            for (int i = 0; i < ProgressSegmentCount; i++)
            {
                float xMin = 0.04f + i * (segW + segGap);
                _progressSegments[i] = CreateImage($"ProgressSeg_{i}", _root.transform,
                    new Color(0.11f, 0.16f, 0.22f, 0.90f),
                    new Vector2(xMin, 0.074f), new Vector2(xMin + segW, 0.096f));
            }

            // Optional confirm-to-deploy button
            var confirmBg = CreateImage("Btn_ConfirmDeploy", _root.transform,
                new Color(0.10f, 0.56f, 0.38f, 0.96f),
                new Vector2(0.76f, 0.015f), new Vector2(0.96f, 0.060f));
            _confirmDeployButton = confirmBg.gameObject.AddComponent<Button>();
            _confirmDeployButton.targetGraphic = confirmBg;
            _confirmDeployButton.onClick.AddListener(ConfirmDeploy);
            CreateText("Label", confirmBg.transform, "DEPLOY NOW >>", 16,
                Vector2.zero, Vector2.one, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            _confirmDeployButton.gameObject.SetActive(false);
        }

        private void BuildReconMap(Vector2 anchorMin, Vector2 anchorMax)
        {
            _reconMapRoot = new GameObject("ReconMapRoot", typeof(RectTransform), typeof(Image));
            _reconMapRoot.transform.SetParent(_root.transform, false);
            Stretch(_reconMapRoot.GetComponent<RectTransform>(), anchorMin, anchorMax);
            _reconMapRoot.GetComponent<Image>().color = new Color(0.014f, 0.028f, 0.048f, 1f);

            // Subtle blueprint grid lines inside map box
            for (int g = 1; g < 6; g++)
            {
                float vx = g / 6f;
                CreateImage($"MapGridV_{g}", _reconMapRoot.transform, new Color(0.12f, 0.26f, 0.38f, 0.22f),
                    new Vector2(vx, 0f), new Vector2(vx + 0.002f, 1f));
            }
            for (int g = 1; g < 4; g++)
            {
                float hy = g / 4f;
                CreateImage($"MapGridH_{g}", _reconMapRoot.transform, new Color(0.12f, 0.26f, 0.38f, 0.22f),
                    new Vector2(0f, hy), new Vector2(1f, hy + 0.004f));
            }

            BuildStorySixSectorMap(_reconMapRoot.transform);
            BuildMultiplayerThreeLaneMap(_reconMapRoot.transform);
        }

        private void BuildStorySixSectorMap(Transform mapParent)
        {
            _storyMapGroup = new GameObject("StorySixSectorSchematic", typeof(RectTransform));
            _storyMapGroup.transform.SetParent(mapParent, false);
            Stretch(_storyMapGroup.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

            Vector2[] nodeCenters =
            {
                new Vector2(0.11f, 0.30f),
                new Vector2(0.27f, 0.62f),
                new Vector2(0.43f, 0.34f),
                new Vector2(0.59f, 0.66f),
                new Vector2(0.75f, 0.36f),
                new Vector2(0.89f, 0.64f)
            };

            // Route connector bars
            for (int i = 0; i < nodeCenters.Length - 1; i++)
            {
                CreateRouteSegment(_storyMapGroup.transform, $"SectorLink_{i}", nodeCenters[i], nodeCenters[i + 1],
                    new Color(0.20f, 0.72f, 0.96f, 0.65f));
            }

            for (int i = 0; i < nodeCenters.Length; i++)
            {
                bool isInsert = i == 0;
                bool isExtract = i == nodeCenters.Length - 1;
                Color nodeColor = isExtract
                    ? new Color(0.20f, 0.92f, 0.52f, 1f)
                    : (isInsert ? new Color(0.20f, 0.84f, 1f, 1f) : new Color(0.14f, 0.36f, 0.52f, 0.95f));

                Vector2 c = nodeCenters[i];
                float halfW = 0.064f;
                float halfH = 0.14f;
                CreateImage($"SectorGlow_{i}", _storyMapGroup.transform,
                    new Color(nodeColor.r, nodeColor.g, nodeColor.b, 0.25f),
                    new Vector2(c.x - halfW - 0.008f, c.y - halfH - 0.02f),
                    new Vector2(c.x + halfW + 0.008f, c.y + halfH + 0.02f));

                CreateImage($"SectorNode_{i}", _storyMapGroup.transform,
                    new Color(0.03f, 0.06f, 0.10f, 1f),
                    new Vector2(c.x - halfW, c.y - halfH),
                    new Vector2(c.x + halfW, c.y + halfH));

                CreateImage($"SectorNodeTop_{i}", _storyMapGroup.transform, nodeColor,
                    new Vector2(c.x - halfW, c.y + halfH - 0.028f),
                    new Vector2(c.x + halfW, c.y + halfH));

                CreateText($"SectorLabel_{i}", _storyMapGroup.transform, StorySectorLabels[i], 13,
                    new Vector2(c.x - halfW, c.y - halfH),
                    new Vector2(c.x + halfW, c.y + halfH - 0.025f),
                    Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            }

            CreateText("InsertionMarker", _storyMapGroup.transform, "INSERTION", 11,
                new Vector2(0.04f, 0.06f), new Vector2(0.20f, 0.14f),
                new Color(0.22f, 0.86f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);
            CreateText("ExtractionMarker", _storyMapGroup.transform, "VALKYRIE-4 EXTRACT", 11,
                new Vector2(0.72f, 0.84f), new Vector2(0.96f, 0.94f),
                new Color(0.24f, 0.96f, 0.56f), TextAlignmentOptions.Right, FontStyles.Bold);
        }

        private void BuildMultiplayerThreeLaneMap(Transform mapParent)
        {
            _arenaMapGroup = new GameObject("ArenaThreeLaneSchematic", typeof(RectTransform));
            _arenaMapGroup.transform.SetParent(mapParent, false);
            Stretch(_arenaMapGroup.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

            // 3 horizontal lanes
            CreateImage("LaneTop", _arenaMapGroup.transform, new Color(0.14f, 0.30f, 0.44f, 0.55f),
                new Vector2(0.14f, 0.72f), new Vector2(0.86f, 0.84f));
            CreateImage("LaneMid", _arenaMapGroup.transform, new Color(0.16f, 0.34f, 0.48f, 0.65f),
                new Vector2(0.14f, 0.44f), new Vector2(0.86f, 0.56f));
            CreateImage("LaneBot", _arenaMapGroup.transform, new Color(0.14f, 0.30f, 0.44f, 0.55f),
                new Vector2(0.14f, 0.16f), new Vector2(0.86f, 0.28f));

            // Alpha & Bravo Spawns
            CreateImage("AlphaSpawnZone", _arenaMapGroup.transform, new Color(0.16f, 0.68f, 1f, 0.92f),
                new Vector2(0.05f, 0.34f), new Vector2(0.16f, 0.66f));
            CreateText("AlphaSpawnText", _arenaMapGroup.transform, "ALPHA\nSPAWN", 12,
                new Vector2(0.05f, 0.34f), new Vector2(0.16f, 0.66f),
                Color.white, TextAlignmentOptions.Center, FontStyles.Bold);

            CreateImage("BravoSpawnZone", _arenaMapGroup.transform, new Color(0.95f, 0.28f, 0.32f, 0.92f),
                new Vector2(0.84f, 0.34f), new Vector2(0.95f, 0.66f));
            CreateText("BravoSpawnText", _arenaMapGroup.transform, "BRAVO\nSPAWN", 12,
                new Vector2(0.84f, 0.34f), new Vector2(0.95f, 0.66f),
                Color.white, TextAlignmentOptions.Center, FontStyles.Bold);

            // Central contested point
            CreateImage("MidObjective", _arenaMapGroup.transform, new Color(0.98f, 0.74f, 0.20f, 0.92f),
                new Vector2(0.45f, 0.40f), new Vector2(0.55f, 0.60f));
            CreateText("MidObjectiveText", _arenaMapGroup.transform, "OBJ B", 12,
                new Vector2(0.45f, 0.40f), new Vector2(0.55f, 0.60f),
                new Color(0.06f, 0.08f, 0.10f), TextAlignmentOptions.Center, FontStyles.Bold);

            CreateText("LaneTopLabel", _arenaMapGroup.transform, "LANE A  //  FLANK", 11,
                new Vector2(0.35f, 0.72f), new Vector2(0.65f, 0.84f),
                new Color(0.80f, 0.90f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            CreateText("LaneBotLabel", _arenaMapGroup.transform, "LANE C  //  CARGO", 11,
                new Vector2(0.35f, 0.16f), new Vector2(0.65f, 0.28f),
                new Color(0.80f, 0.90f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);

            _arenaMapGroup.SetActive(false);
        }

        private static void CreateRouteSegment(Transform parent, string name, Vector2 a, Vector2 b, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Vector2 mid = (a + b) * 0.5f;
            rt.anchorMin = mid;
            rt.anchorMax = mid;
            rt.pivot = new Vector2(0.5f, 0.5f);

            // Use a clean fixed-reference vector inside the recon map box (~980x360 px)
            Vector2 diffPx = new Vector2((b.x - a.x) * 980f, (b.y - a.y) * 360f);
            rt.sizeDelta = new Vector2(diffPx.magnitude, 4f);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diffPx.y, diffPx.x) * Mathf.Rad2Deg);

            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private static Image CreateImage(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>(), anchorMin, anchorMax);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static TMP_Text CreateText(
            string name,
            Transform parent,
            string text,
            float size,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center,
            FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>(), anchorMin, anchorMax);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
