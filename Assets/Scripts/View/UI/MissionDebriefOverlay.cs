using System;
using FPS.Core.Story;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// Post-cutscene Mission Debrief overlay displaying real tracked run stats
    /// (Kills, Shots Fired, Shots Hit, Accuracy %, Headshots, Mission Time)
    /// and a Continue to Mission 02 CTA.
    /// </summary>
    public sealed class MissionDebriefOverlay : MonoBehaviour
    {
        private GameObject _canvasGo;
        private GameObject _panelRoot;
        private Text _killsValue;
        private Text _shotsFiredValue;
        private Text _shotsHitValue;
        private Text _accuracyValue;
        private Text _headshotsValue;
        private Text _timeValue;
        private Text _titleText;
        private Text _continueButtonLabel;
        private Action _onContinue;
        private bool _built;

        public bool IsVisible => _panelRoot != null && _panelRoot.activeSelf;
        public MissionDebriefStats LastDisplayedStats { get; private set; }

        public static string FormatAccuracySummary(in MissionDebriefStats stats)
        {
            return stats.FormatAccuracy();
        }

        public static string FormatHeadshotSummary(in MissionDebriefStats stats)
        {
            return $"{stats.Headshots} ({stats.FormatHeadshotRate()})";
        }

        public void Show(in MissionDebriefStats stats, Action onContinue)
        {
            Show(stats, "MISSION 01: DEBRIEF", "CONTINUE TO MISSION 02", onContinue);
        }

        public void Show(in MissionDebriefStats stats, string missionTitle, string continueButtonLabel, Action onContinue)
        {
            LastDisplayedStats = stats;
            _onContinue = onContinue;
            EnsureUiBuilt();
            ApplyStats(stats);

            if (_titleText != null && !string.IsNullOrWhiteSpace(missionTitle))
            {
                _titleText.text = missionTitle;
            }
            if (_continueButtonLabel != null && !string.IsNullOrWhiteSpace(continueButtonLabel))
            {
                _continueButtonLabel.text = continueButtonLabel;
            }

            _panelRoot.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Hide()
        {
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
            }
        }

        public void TriggerContinue()
        {
            Action callback = _onContinue;
            _onContinue = null;
            Hide();
            callback?.Invoke();
        }

        private void OnDestroy()
        {
            if (_canvasGo != null)
            {
                if (Application.isPlaying) Destroy(_canvasGo);
                else DestroyImmediate(_canvasGo);
                _canvasGo = null;
            }
        }

        private void ApplyStats(in MissionDebriefStats stats)
        {
            if (_killsValue != null) _killsValue.text = stats.Kills.ToString();
            if (_shotsFiredValue != null) _shotsFiredValue.text = stats.ShotsFired.ToString();
            if (_shotsHitValue != null) _shotsHitValue.text = stats.ShotsHit.ToString();
            if (_accuracyValue != null) _accuracyValue.text = FormatAccuracySummary(stats);
            if (_headshotsValue != null) _headshotsValue.text = FormatHeadshotSummary(stats);
            if (_timeValue != null) _timeValue.text = stats.FormatMissionTime();
        }

        private void EnsureUiBuilt()
        {
            if (_built) return;
            _built = true;

            _canvasGo = new GameObject("MissionDebriefCanvas");
            Canvas canvas = _canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 280;
            var scaler = _canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            _canvasGo.AddComponent<GraphicRaycaster>();

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("DebriefEventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
            }

            _panelRoot = new GameObject("MissionDebriefOverlay");
            _panelRoot.transform.SetParent(canvas.transform, false);
            var bg = _panelRoot.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.06f, 0.10f, 0.96f);
            var rt = bg.rectTransform;
            rt.anchorMin = new Vector2(0.18f, 0.12f);
            rt.anchorMax = new Vector2(0.82f, 0.88f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            CreateText(_panelRoot.transform, "Eyebrow", "VANGUARD BREACH  //  AFTER-ACTION REPORT",
                new Vector2(0.5f, 0.89f), new Vector2(640f, 26f), 14, new Color(0.24f, 0.86f, 1f), TextAnchor.MiddleCenter);
            _titleText = CreateText(_panelRoot.transform, "Title", "MISSION 01: DEBRIEF",
                new Vector2(0.5f, 0.81f), new Vector2(640f, 44f), 32, Color.white, TextAnchor.MiddleCenter);

            _killsValue = CreateStatRow(_panelRoot.transform, "Kills", "HOSTILES ELIMINATED", 0.67f);
            _shotsFiredValue = CreateStatRow(_panelRoot.transform, "ShotsFired", "SHOTS FIRED", 0.58f);
            _shotsHitValue = CreateStatRow(_panelRoot.transform, "ShotsHit", "SHOTS HIT", 0.49f);
            _accuracyValue = CreateStatRow(_panelRoot.transform, "Accuracy", "ACCURACY", 0.40f);
            _headshotsValue = CreateStatRow(_panelRoot.transform, "Headshots", "HEADSHOTS", 0.31f);
            _timeValue = CreateStatRow(_panelRoot.transform, "MissionTime", "TIME SURVIVED / MISSION TIME", 0.22f);

            GameObject continueBtn = CreateButton(_panelRoot.transform, "ContinueMission2Btn", "CONTINUE TO MISSION 02",
                new Vector2(0.5f, 0.10f), new Vector2(360f, 52f), new Color(0.16f, 0.78f, 0.48f), TriggerContinue);
            _continueButtonLabel = continueBtn.GetComponentInChildren<Text>();
        }

        private static Text CreateStatRow(Transform parent, string id, string label, float anchorY)
        {
            CreateText(parent, id + "_Label", label,
                new Vector2(0.35f, anchorY), new Vector2(320f, 34f), 16, new Color(0.76f, 0.85f, 0.94f), TextAnchor.MiddleLeft);
            return CreateText(parent, id + "_Value", "0",
                new Vector2(0.72f, anchorY), new Vector2(220f, 34f), 20, new Color(0.24f, 0.92f, 0.78f), TextAnchor.MiddleRight);
        }

        private static Text CreateText(Transform parent, string name, string content, Vector2 anchor, Vector2 size, int fontSize, Color color, TextAnchor alignment)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            var rt = text.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = size;
            return text;
        }

        private static GameObject CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            var rt = img.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = size;
            CreateText(go.transform, "Label", label, new Vector2(0.5f, 0.5f), size, 17, Color.white, TextAnchor.MiddleCenter);
            return go;
        }
    }
}
