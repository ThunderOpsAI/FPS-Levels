using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Lightweight mobile-safe procedural top-down minimap + timed-event countdown pill
    /// reading live bounds, objectives, and entity positions from MapDefinition.
    /// </summary>
    public sealed class MapMinimapOverlay : MonoBehaviour
    {
        private MapDefinition _mapDef;
        private MapAtmosphereAndEventController _eventController;
        private Transform _playerTransform;
        private RectTransform _mapPanel;
        private RectTransform _playerDot;
        private TextMeshProUGUI _eventLabel;
        private readonly List<RectTransform> _objectiveDots = new List<RectTransform>();
        private readonly List<Vector3> _objectivePositions = new List<Vector3>();

        private const float PanelSize = 152f;

        /// <summary>
        /// Projects a world position onto normalized [0..1] XZ minimap coordinates.
        /// Public for deterministic EditMode unit testing.
        /// </summary>
        public static Vector2 WorldToNormalized(Vector3 worldPos, Bounds worldBounds)
        {
            float nx = Mathf.InverseLerp(worldBounds.min.x, worldBounds.max.x, worldPos.x);
            float nz = Mathf.InverseLerp(worldBounds.min.z, worldBounds.max.z, worldPos.z);
            return new Vector2(Mathf.Clamp01(nx), Mathf.Clamp01(nz));
        }

        public void SetPlayerTransform(Transform playerTransform)
        {
            _playerTransform = playerTransform;
        }

        public void Initialize(MapDefinition mapDef, MapAtmosphereAndEventController eventController, Transform playerTransform = null)
        {
            _mapDef = mapDef;
            _eventController = eventController;
            _playerTransform = playerTransform;
            BuildUi();
        }

        private void BuildUi()
        {
            if (_mapPanel != null) return;

            var canvasGo = new GameObject("MapMinimapCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);

            var panelGo = new GameObject("MinimapPanel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(canvasGo.transform, false);
            _mapPanel = panelGo.GetComponent<RectTransform>();
            _mapPanel.anchorMin = new Vector2(0f, 1f);
            _mapPanel.anchorMax = new Vector2(0f, 1f);
            _mapPanel.pivot = new Vector2(0f, 1f);
            _mapPanel.anchoredPosition = new Vector2(16f, -16f);
            _mapPanel.sizeDelta = new Vector2(PanelSize, PanelSize);
            panelGo.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.12f, 0.72f);

            // Objective markers (A/B/C)
            if (_mapDef != null)
            {
                _objectivePositions.Clear();
                _mapDef.CopyCapturePoints(_mapDef.ActiveLayout, _objectivePositions);
                for (int i = 0; i < _objectivePositions.Count; i++)
                {
                    RectTransform dot = CreateDot($"Obj_{i}", _mapPanel, 10f, new Color(0.98f, 0.74f, 0.18f, 1f));
                    Vector2 norm = WorldToNormalized(_objectivePositions[i], _mapDef.WorldBounds);
                    dot.anchoredPosition = new Vector2(norm.x * PanelSize, norm.y * PanelSize);
                    _objectiveDots.Add(dot);
                }
            }

            // Player dot
            _playerDot = CreateDot("PlayerDot", _mapPanel, 9f, new Color(0.14f, 0.88f, 0.98f, 1f));

            // Timed event countdown bar underneath minimap
            var labelGo = new GameObject("EventCountdown", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(canvasGo.transform, false);
            var lr = labelGo.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0f, 1f);
            lr.anchorMax = new Vector2(0f, 1f);
            lr.pivot = new Vector2(0f, 1f);
            lr.anchoredPosition = new Vector2(16f, -16f - PanelSize - 6f);
            lr.sizeDelta = new Vector2(PanelSize + 40f, 24f);
            _eventLabel = labelGo.GetComponent<TextMeshProUGUI>();
            _eventLabel.fontSize = 14f;
            _eventLabel.alignment = TextAlignmentOptions.MidlineLeft;
            _eventLabel.color = new Color(0.90f, 0.95f, 1.0f, 0.92f);
        }

        private void Update()
        {
            if (_mapDef == null || _mapPanel == null) return;

            if (_playerTransform != null && _playerDot != null)
            {
                Vector2 norm = WorldToNormalized(_playerTransform.position, _mapDef.WorldBounds);
                _playerDot.anchoredPosition = new Vector2(norm.x * PanelSize, norm.y * PanelSize);
            }

            if (_eventController != null && _eventLabel != null)
            {
                _eventLabel.text = _eventController.CurrentEventLabel;
                _eventLabel.color = _eventController.State == MapTimedEventState.Warning
                    ? new Color(1f, 0.62f, 0.16f, 1f)
                    : _eventController.State == MapTimedEventState.Active
                        ? new Color(0.20f, 0.95f, 1f, 1f)
                        : new Color(0.88f, 0.93f, 0.98f, 0.88f);
            }
        }

        private static RectTransform CreateDot(string name, Transform parent, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            go.GetComponent<Image>().color = color;
            return rt;
        }
    }
}
