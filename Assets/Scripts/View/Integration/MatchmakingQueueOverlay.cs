using System;
using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Models;
using FPS.Online.Matchmaking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Multiplayer matchmaking queue overlay backed by BotBackfillCoordinator.
    /// Shows the armed local 3D operator, structured 4-slot Alpha/Bravo squad rows with
    /// [READY] / [SEARCHING...] / [BOT BACKFILL] status pills, and map intel card.
    /// </summary>
    public sealed class MatchmakingQueueOverlay : MonoBehaviour
    {
        private const float DefaultSearchTimeoutSec = 10f;
        private const int TeamSlots = 4;

        public static BotBackfillCoordinator PendingCoordinator { get; private set; }

        private static readonly MockMatchTransport SharedQueueTransport = new MockMatchTransport();

        private BotBackfillCoordinator _coordinator;
        private FPS.Core.Match.GameMode _mode;
        private string _targetScene;
        private string _localOperatorId;
        private string _localWeaponId;
        private Action<string> _onReadyToLoadScene;

        private readonly DefaultCatalogRegistry _catalog = new DefaultCatalogRegistry();
        private readonly TMP_Text[] _alphaSlotNames = new TMP_Text[TeamSlots];
        private readonly TMP_Text[] _alphaSlotPills = new TMP_Text[TeamSlots];
        private readonly Image[] _alphaSlotPillBgs = new Image[TeamSlots];
        private readonly TMP_Text[] _bravoSlotNames = new TMP_Text[TeamSlots];
        private readonly TMP_Text[] _bravoSlotPills = new TMP_Text[TeamSlots];
        private readonly Image[] _bravoSlotPillBgs = new Image[TeamSlots];

        private Image _backdropImage;
        private OperatorShowcasePreview _showcasePreview;
        private TMP_Text _operatorLabel;
        private TMP_Text _statusLabel;
        private TMP_Text _timerLabel;
        private float _remainingSec;
        private bool _launched;

        public Color BackdropColor => _backdropImage != null ? _backdropImage.color : Color.clear;
        public OperatorShowcasePreview ShowcasePreview => _showcasePreview;
        public string DisplayedOperatorLabel => _operatorLabel != null ? _operatorLabel.text : string.Empty;

        public static void ClearPendingCoordinator()
        {
            PendingCoordinator = null;
        }

        public static MatchmakingQueueOverlay StartSearch(
            FPS.Core.Match.GameMode mode,
            string targetScene,
            string localOperatorId,
            string localWeaponId,
            Action<string> onReadyToLoadScene)
        {
            MatchmakingQueueOverlay existing = FindFirstObjectByType<MatchmakingQueueOverlay>();
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }

            var go = new GameObject("MatchmakingQueueOverlay");
            var overlay = go.AddComponent<MatchmakingQueueOverlay>();
            overlay.Begin(mode, targetScene, localOperatorId, localWeaponId, onReadyToLoadScene);
            return overlay;
        }

        private void Begin(
            FPS.Core.Match.GameMode mode,
            string targetScene,
            string localOperatorId,
            string localWeaponId,
            Action<string> onReadyToLoadScene)
        {
            _mode = mode;
            _targetScene = targetScene;
            _localOperatorId = string.IsNullOrEmpty(localOperatorId) ? "op_vanguard" : localOperatorId;
            _localWeaponId = string.IsNullOrEmpty(localWeaponId) ? "wpn_ar9_pulse" : localWeaponId;
            _onReadyToLoadScene = onReadyToLoadScene;
            _remainingSec = DefaultSearchTimeoutSec;

            _coordinator = new BotBackfillCoordinator();
            _coordinator.StartQueue(DefaultSearchTimeoutSec);

            string localPlayerId = "local_" + SystemInfo.deviceUniqueIdentifier;
            if (localPlayerId.Length > 24)
            {
                localPlayerId = localPlayerId.Substring(0, 24);
            }

            IReadOnlyList<LobbyInfo> openLobbies = SharedQueueTransport.FindOpenLobbies();
            LobbyInfo lobby = openLobbies.Count > 0
                ? SharedQueueTransport.JoinLobby(openLobbies[0].LobbyId, localPlayerId, "PlayerOne")
                : SharedQueueTransport.CreateLobby(localPlayerId, "PlayerOne", BotBackfillCoordinator.TotalSlots);

            for (int i = 0; i < lobby.Members.Count; i++)
            {
                LobbyMember member = lobby.Members[i];
                if (!member.IsConnected)
                {
                    continue;
                }

                bool isLocal = string.Equals(member.PlayerId, localPlayerId, StringComparison.Ordinal);
                _coordinator.TryJoinHumanInQueue(
                    member.PlayerId,
                    member.DisplayName,
                    isLocal ? _localOperatorId : "op_vanguard",
                    isLocal ? _localWeaponId : "wpn_ar9_pulse");
            }

            BuildUi();
            RefreshRosterUi();
        }

        private void Update()
        {
            if (_launched || _coordinator == null)
            {
                return;
            }

            _remainingSec = Mathf.Max(0f, _remainingSec - Time.deltaTime);
            int added = _coordinator.TickQueue(Time.deltaTime);
            RefreshRosterUi();

            if (_coordinator.IsMatchStarted || added > 0 || _remainingSec <= 0f)
            {
                LaunchMatch();
            }
        }

        private void LaunchNow()
        {
            if (_launched || _coordinator == null)
            {
                return;
            }

            _coordinator.TickQueue(DefaultSearchTimeoutSec);
            LaunchMatch();
        }

        private void CancelSearch()
        {
            PendingCoordinator = null;
            Destroy(gameObject);
        }

        private void LaunchMatch()
        {
            _launched = true;
            PendingCoordinator = _coordinator;
            _onReadyToLoadScene?.Invoke(_targetScene);
        }

        private void BuildUi()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 200;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            _backdropImage = CreateImage("Backdrop", transform, new Color(0.016f, 0.026f, 0.044f, 1f), Vector2.zero, Vector2.one);
            _backdropImage.raycastTarget = true;

            CreateImage("TopAccent", transform, new Color(0.18f, 0.78f, 1f, 0.9f),
                new Vector2(0.05f, 0.935f), new Vector2(0.28f, 0.943f));
            CreateText("Eyebrow", transform, "VANGUARD BREACH  //  MATCHMAKING LOBBY", 18,
                new Vector2(0.05f, 0.89f), new Vector2(0.65f, 0.93f), new Color(0.28f, 0.82f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);
            _statusLabel = CreateText("Title", transform, $"SEARCHING FOR SQUADS ({_mode.ToString().ToUpperInvariant()})", 38,
                new Vector2(0.05f, 0.80f), new Vector2(0.70f, 0.89f), Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
            _timerLabel = CreateText("Timer", transform, "", 19,
                new Vector2(0.05f, 0.74f), new Vector2(0.65f, 0.79f), new Color(0.72f, 0.86f, 0.96f), TextAlignmentOptions.Left);

            // Top-right Map Intel Card
            CreateImage("MapIntelCard", transform, new Color(0.032f, 0.058f, 0.098f, 0.96f),
                new Vector2(0.69f, 0.74f), new Vector2(0.95f, 0.91f));
            CreateImage("MapIntelAccent", transform, new Color(0.22f, 0.84f, 1f, 0.95f),
                new Vector2(0.69f, 0.902f), new Vector2(0.95f, 0.91f));
            CreateText("MapIntelEyebrow", transform, "ASSIGNED MAP", 13,
                new Vector2(0.705f, 0.855f), new Vector2(0.935f, 0.892f), new Color(0.45f, 0.82f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);
            CreateText("MapIntelTitle", transform, "FOUNDRY ARENA // 4V4", 21,
                new Vector2(0.705f, 0.80f), new Vector2(0.935f, 0.852f), Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
            CreateText("MapIntelMeta", transform, $"{_mode.ToString().ToUpperInvariant()}  •  3-LANE GRID  •  8 SLOTS", 13,
                new Vector2(0.705f, 0.752f), new Vector2(0.935f, 0.792f), new Color(0.70f, 0.80f, 0.88f), TextAlignmentOptions.Left);

            // Left Operator 3D Showcase Panel
            CreateImage("OperatorPanel", transform, new Color(0.028f, 0.052f, 0.090f, 1f),
                new Vector2(0.05f, 0.21f), new Vector2(0.28f, 0.70f));
            var opTopBar = CreateImage("OperatorAccentTop", transform, new Color(0.18f, 0.76f, 1f, 1f),
                new Vector2(0.05f, 0.692f), new Vector2(0.28f, 0.70f));

            var previewGo = new GameObject("MatchmakingOperatorPreview", typeof(RectTransform), typeof(RawImage));
            previewGo.transform.SetParent(transform, false);
            RectTransform previewRt = previewGo.GetComponent<RectTransform>();
            previewRt.anchorMin = new Vector2(0.056f, 0.305f);
            previewRt.anchorMax = new Vector2(0.274f, 0.684f);
            previewRt.offsetMin = Vector2.zero;
            previewRt.offsetMax = Vector2.zero;
            _showcasePreview = OperatorShowcasePreview.Attach(previewGo.GetComponent<RawImage>());

            Color accentColor = new Color(0.18f, 0.76f, 1f, 1f);
            string opDisplay = _localOperatorId.ToUpperInvariant();
            string opRole = "OPERATOR";
            if (_catalog.TryGetOperator(_localOperatorId, out OperatorDefinition opDef))
            {
                opDisplay = opDef.DisplayName.ToUpperInvariant();
                opRole = opDef.Role.ToString().ToUpperInvariant();
                if (ColorUtility.TryParseHtmlString(opDef.AccentColorHex, out Color parsed))
                {
                    accentColor = parsed;
                }
            }
            opTopBar.color = accentColor;

            if (_showcasePreview != null)
            {
                _showcasePreview.SetOperatorAndWeapon(_localOperatorId, _localWeaponId);
                _showcasePreview.SetOperatorAccent(accentColor);
            }

            string weaponDisplay = _catalog.TryGetWeapon(_localWeaponId, out WeaponDefinition weaponDef)
                ? weaponDef.DisplayName.ToUpperInvariant()
                : _localWeaponId.ToUpperInvariant();
            _operatorLabel = CreateText("LocalOperatorSummary", transform, $"{opDisplay}  //  {opRole}\n{weaponDisplay}", 16,
                new Vector2(0.056f, 0.22f), new Vector2(0.274f, 0.295f), accentColor, TextAlignmentOptions.Center, FontStyles.Bold);

            // Alpha Squad Panel (4 structured rows)
            Color alphaTrim = new Color(0.24f, 0.76f, 1f, 1f);
            CreateImage("AlphaPanel", transform, new Color(0.036f, 0.072f, 0.125f, 0.96f),
                new Vector2(0.305f, 0.21f), new Vector2(0.615f, 0.70f));
            CreateImage("AlphaTopTrim", transform, alphaTrim,
                new Vector2(0.305f, 0.692f), new Vector2(0.615f, 0.70f));
            CreateText("AlphaHeader", transform, "ALPHA SQUAD  //  4 SLOTS", 21,
                new Vector2(0.325f, 0.615f), new Vector2(0.595f, 0.678f), alphaTrim, TextAlignmentOptions.Left, FontStyles.Bold);
            BuildTeamSlotRows(0.32f, 0.60f, 0.59f, alphaTrim, _alphaSlotNames, _alphaSlotPills, _alphaSlotPillBgs, "Alpha");

            // Bravo Squad Panel (4 structured rows)
            Color bravoTrim = new Color(1f, 0.36f, 0.38f, 1f);
            CreateImage("BravoPanel", transform, new Color(0.11f, 0.044f, 0.058f, 0.96f),
                new Vector2(0.64f, 0.21f), new Vector2(0.95f, 0.70f));
            CreateImage("BravoTopTrim", transform, bravoTrim,
                new Vector2(0.64f, 0.692f), new Vector2(0.95f, 0.70f));
            CreateText("BravoHeader", transform, "BRAVO SQUAD  //  4 SLOTS", 21,
                new Vector2(0.66f, 0.615f), new Vector2(0.93f, 0.678f), bravoTrim, TextAlignmentOptions.Left, FontStyles.Bold);
            BuildTeamSlotRows(0.655f, 0.935f, 0.59f, bravoTrim, _bravoSlotNames, _bravoSlotPills, _bravoSlotPillBgs, "Bravo");

            CreateButton("Btn_CancelMatchmaking", transform, "CANCEL",
                new Vector2(0.66f, 0.075f), new Vector2(0.79f, 0.155f),
                new Color(0.14f, 0.18f, 0.24f, 1f), CancelSearch);
            CreateButton("Btn_LaunchNow", transform, "DEPLOY NOW >>",
                new Vector2(0.81f, 0.075f), new Vector2(0.95f, 0.155f),
                new Color(0.08f, 0.48f, 0.68f, 1f), LaunchNow);
        }

        private void BuildTeamSlotRows(
            float xMin,
            float xMax,
            float topY,
            Color teamTrim,
            TMP_Text[] names,
            TMP_Text[] pills,
            Image[] pillBgs,
            string prefix)
        {
            float rowHeight = 0.076f;
            float rowGap = 0.016f;
            for (int i = 0; i < TeamSlots; i++)
            {
                float yMax = topY - i * (rowHeight + rowGap);
                float yMin = yMax - rowHeight;

                CreateImage($"{prefix}SlotBg_{i}", transform, new Color(0.02f, 0.032f, 0.052f, 0.85f),
                    new Vector2(xMin, yMin), new Vector2(xMax, yMax));
                CreateImage($"{prefix}SlotAccent_{i}", transform, new Color(teamTrim.r, teamTrim.g, teamTrim.b, 0.7f),
                    new Vector2(xMin, yMin), new Vector2(xMin + 0.005f, yMax));

                names[i] = CreateText($"{prefix}SlotName_{i}", transform, "SEARCHING...", 16,
                    new Vector2(xMin + 0.014f, yMin), new Vector2(xMax - 0.105f, yMax),
                    Color.white, TextAlignmentOptions.Left, FontStyles.Bold);

                pillBgs[i] = CreateImage($"{prefix}SlotPill_{i}", transform, new Color(0.14f, 0.20f, 0.28f, 0.95f),
                    new Vector2(xMax - 0.102f, yMin + 0.016f), new Vector2(xMax - 0.008f, yMax - 0.016f));
                pills[i] = CreateText($"{prefix}SlotPillTxt_{i}", pillBgs[i].transform, "[SEARCHING...]", 11,
                    Vector2.zero, Vector2.one, new Color(0.84f, 0.92f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            }
        }

        private void OnDestroy()
        {
            if (_showcasePreview != null)
            {
                _showcasePreview.Dispose();
                if (Application.isPlaying)
                {
                    Destroy(_showcasePreview);
                }
                else
                {
                    DestroyImmediate(_showcasePreview);
                }
                _showcasePreview = null;
            }
        }

        private void RefreshRosterUi()
        {
            if (_coordinator == null || _timerLabel == null)
            {
                return;
            }

            int seconds = Mathf.CeilToInt(_remainingSec);
            _timerLabel.text = _coordinator.IsMatchStarted
                ? "SQUADS BALANCED  —  DEPLOYING TO ARENA..."
                : $"BALANCING TEAMS...  BOT BACKFILL IN {seconds}s";

            int alphaIdx = 0;
            int bravoIdx = 0;
            for (int i = 0; i < BotBackfillCoordinator.TotalSlots; i++)
            {
                MatchSlotState slot = _coordinator.Slots[i];
                bool isAlpha = slot.Team == BotBackfillCoordinator.TeamAlpha;
                int row = isAlpha ? alphaIdx++ : bravoIdx++;
                if (row >= TeamSlots)
                {
                    continue;
                }

                TMP_Text nameLabel = isAlpha ? _alphaSlotNames[row] : _bravoSlotNames[row];
                TMP_Text pillLabel = isAlpha ? _alphaSlotPills[row] : _bravoSlotPills[row];
                Image pillBg = isAlpha ? _alphaSlotPillBgs[row] : _bravoSlotPillBgs[row];

                if (slot.OccupantType == SlotOccupantType.Empty)
                {
                    nameLabel.text = $"SLOT {row + 1}  //  OPEN";
                    nameLabel.color = new Color(0.54f, 0.64f, 0.74f);
                    pillLabel.text = "[SEARCHING...]";
                    pillBg.color = new Color(0.14f, 0.20f, 0.28f, 0.95f);
                }
                else if (slot.OccupantType == SlotOccupantType.Bot)
                {
                    nameLabel.text = slot.DisplayName.ToUpperInvariant();
                    nameLabel.color = new Color(0.95f, 0.84f, 0.56f);
                    pillLabel.text = "[BOT BACKFILL]";
                    pillBg.color = new Color(0.46f, 0.30f, 0.08f, 0.95f);
                }
                else
                {
                    nameLabel.text = slot.DisplayName.ToUpperInvariant();
                    nameLabel.color = Color.white;
                    pillLabel.text = "[READY]";
                    pillBg.color = new Color(0.08f, 0.44f, 0.28f, 0.95f);
                }
            }
        }

        private static Image CreateImage(string name, Transform parent, Color color, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text CreateText(
            string name,
            Transform parent,
            string value,
            float fontSize,
            Vector2 min,
            Vector2 max,
            Color color,
            TextAlignmentOptions alignment,
            FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            TMP_Text label = go.GetComponent<TextMeshProUGUI>();
            label.text = value;
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        private static Button CreateButton(string name, Transform parent, string text, Vector2 min, Vector2 max, Color bgColor, Action onClick)
        {
            Image bg = CreateImage(name, parent, bgColor, min, max);
            bg.raycastTarget = true;
            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => onClick?.Invoke());
            CreateText("Label", bg.transform, text, 19, Vector2.zero, Vector2.one, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            return btn;
        }
    }
}
