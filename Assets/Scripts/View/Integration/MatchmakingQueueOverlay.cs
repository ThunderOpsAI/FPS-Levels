using System;
using System.Collections.Generic;
using System.Text;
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
    /// Balances concurrent searching players evenly onto Alpha and Bravo teams,
    /// then backfills remaining open slots when the queue timer completes.
    /// </summary>
    public sealed class MatchmakingQueueOverlay : MonoBehaviour
    {
        private const float DefaultSearchTimeoutSec = 10f;

        public static BotBackfillCoordinator PendingCoordinator { get; private set; }

        private static readonly MockMatchTransport SharedQueueTransport = new MockMatchTransport();

        private BotBackfillCoordinator _coordinator;
        private FPS.Core.Match.GameMode _mode;
        private string _targetScene;
        private string _localOperatorId;
        private string _localWeaponId;
        private Action<string> _onReadyToLoadScene;

        private readonly DefaultCatalogRegistry _catalog = new DefaultCatalogRegistry();
        private Image _backdropImage;
        private OperatorShowcasePreview _showcasePreview;
        private TMP_Text _operatorLabel;
        private TMP_Text _statusLabel;
        private TMP_Text _alphaRosterLabel;
        private TMP_Text _bravoRosterLabel;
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

            // Register local player in shared transport lobby if any open lobby exists, otherwise host one.
            IReadOnlyList<LobbyInfo> openLobbies = SharedQueueTransport.FindOpenLobbies();
            LobbyInfo lobby = openLobbies.Count > 0
                ? SharedQueueTransport.JoinLobby(openLobbies[0].LobbyId, localPlayerId, "PlayerOne")
                : SharedQueueTransport.CreateLobby(localPlayerId, "PlayerOne", BotBackfillCoordinator.TotalSlots);

            // Add all connected lobby searchers so they split evenly across Alpha and Bravo.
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

            _backdropImage = CreateImage("Backdrop", transform, new Color(0.02f, 0.03f, 0.05f, 1f), Vector2.zero, Vector2.one);
            _backdropImage.raycastTarget = true;

            CreateText("Eyebrow", transform, "VANGUARD BREACH     /     MATCHMAKING", 22,
                new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.90f), new Color(0.25f, 0.78f, 1f), TextAlignmentOptions.Left);
            _statusLabel = CreateText("Title", transform, $"SEARCHING FOR PLAYERS ({_mode.ToString().ToUpperInvariant()})", 42,
                new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.83f), Color.white, TextAlignmentOptions.Left);
            _timerLabel = CreateText("Timer", transform, "", 22,
                new Vector2(0.06f, 0.67f), new Vector2(0.94f, 0.73f), new Color(0.75f, 0.85f, 0.95f), TextAlignmentOptions.Left);

            // Left Operator 3D Showcase Panel
            CreateImage("OperatorPanel", transform, new Color(0.03f, 0.055f, 0.095f, 1f), new Vector2(0.06f, 0.24f), new Vector2(0.28f, 0.63f));
            var previewGo = new GameObject("MatchmakingOperatorPreview", typeof(RectTransform), typeof(RawImage));
            previewGo.transform.SetParent(transform, false);
            RectTransform previewRt = previewGo.GetComponent<RectTransform>();
            previewRt.anchorMin = new Vector2(0.065f, 0.31f);
            previewRt.anchorMax = new Vector2(0.275f, 0.62f);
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
            if (_showcasePreview != null)
            {
                _showcasePreview.SetOperatorAccent(accentColor);
            }

            string weaponDisplay = _catalog.TryGetWeapon(_localWeaponId, out WeaponDefinition weaponDef)
                ? weaponDef.DisplayName.ToUpperInvariant()
                : _localWeaponId.ToUpperInvariant();
            _operatorLabel = CreateText("LocalOperatorSummary", transform, $"{opDisplay}  //  {opRole}\n{weaponDisplay}", 16,
                new Vector2(0.065f, 0.245f), new Vector2(0.275f, 0.305f), accentColor, TextAlignmentOptions.Center);

            // Alpha & Bravo Squad Panels
            CreateImage("AlphaPanel", transform, new Color(0.06f, 0.11f, 0.18f, 0.96f), new Vector2(0.30f, 0.24f), new Vector2(0.59f, 0.63f));
            CreateText("AlphaHeader", transform, "ALPHA SQUAD", 24,
                new Vector2(0.32f, 0.55f), new Vector2(0.57f, 0.61f), new Color(0.32f, 0.76f, 1f), TextAlignmentOptions.Left);
            _alphaRosterLabel = CreateText("AlphaRoster", transform, "", 20,
                new Vector2(0.32f, 0.26f), new Vector2(0.57f, 0.53f), Color.white, TextAlignmentOptions.TopLeft);

            CreateImage("BravoPanel", transform, new Color(0.16f, 0.07f, 0.09f, 0.96f), new Vector2(0.61f, 0.24f), new Vector2(0.94f, 0.63f));
            CreateText("BravoHeader", transform, "BRAVO SQUAD", 24,
                new Vector2(0.63f, 0.55f), new Vector2(0.92f, 0.61f), new Color(1f, 0.42f, 0.42f), TextAlignmentOptions.Left);
            _bravoRosterLabel = CreateText("BravoRoster", transform, "", 20,
                new Vector2(0.63f, 0.26f), new Vector2(0.92f, 0.53f), Color.white, TextAlignmentOptions.TopLeft);

            CreateButton("Btn_CancelMatchmaking", transform, "CANCEL", new Vector2(0.66f, 0.08f), new Vector2(0.79f, 0.16f), CancelSearch);
            CreateButton("Btn_LaunchNow", transform, "DEPLOY NOW", new Vector2(0.81f, 0.08f), new Vector2(0.94f, 0.16f), LaunchNow);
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
                : $"BALANCING TEAMS...  AUTO-FILL IN {seconds}s";

            var alphaSb = new StringBuilder();
            var bravoSb = new StringBuilder();
            for (int i = 0; i < BotBackfillCoordinator.TotalSlots; i++)
            {
                MatchSlotState slot = _coordinator.Slots[i];
                string line = slot.OccupantType == SlotOccupantType.Empty
                    ? "[ SEARCHING... ]"
                    : slot.DisplayName;
                if (slot.Team == BotBackfillCoordinator.TeamAlpha)
                {
                    alphaSb.AppendLine(line);
                }
                else
                {
                    bravoSb.AppendLine(line);
                }
            }

            _alphaRosterLabel.text = alphaSb.ToString();
            _bravoRosterLabel.text = bravoSb.ToString();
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
            return img;
        }

        private static TMP_Text CreateText(string name, Transform parent, string value, float fontSize,
            Vector2 min, Vector2 max, Color color, TextAlignmentOptions alignment)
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
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        private static Button CreateButton(string name, Transform parent, string text, Vector2 min, Vector2 max, Action onClick)
        {
            Image bg = CreateImage(name, parent, new Color(0.12f, 0.22f, 0.34f, 1f), min, max);
            Button btn = bg.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            CreateText("Label", bg.transform, text, 20, Vector2.zero, Vector2.one, Color.white, TextAlignmentOptions.Center);
            return btn;
        }
    }
}
