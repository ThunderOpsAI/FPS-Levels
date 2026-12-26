using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// 3D-projected screen-space objective waypoint overlay.
    /// Shows label + live distance in meters (e.g. "RELAY JAMMER — 42m"),
    /// clamps smoothly to screen edges with directional chevrons when off-screen/behind,
    /// and hides markers automatically when an objective completes.
    /// </summary>
    public sealed class ObjectiveWaypointOverlay : MonoBehaviour
    {
        public sealed class WaypointEntry
        {
            public string Id;
            public string Label;
            public Transform Target;
            public Vector3 FallbackWorldPosition;
            public Color AccentColor;
            public Func<bool> IsActivePredicate;
            public RectTransform Root;
            public TMP_Text Text;
            public Image Dot;
        }

        private readonly List<WaypointEntry> _entries = new List<WaypointEntry>();
        private RectTransform _container;
        private Camera _camera;
        private Transform _playerTransform;
        private const float EdgePaddingPx = 56f;

        public int TrackedCount => _entries.Count;

        public int ActiveVisibleCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _entries.Count; i++)
                {
                    if (_entries[i].Root != null && _entries[i].Root.gameObject.activeSelf)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public void Initialize(Transform canvasTransform)
        {
            if (_container != null || canvasTransform == null)
            {
                return;
            }

            var go = new GameObject("ObjectiveWaypointLayer", typeof(RectTransform));
            go.transform.SetParent(canvasTransform, false);
            _container = go.GetComponent<RectTransform>();
            _container.anchorMin = Vector2.zero;
            _container.anchorMax = Vector2.one;
            _container.offsetMin = Vector2.zero;
            _container.offsetMax = Vector2.zero;
        }

        public void SetCameraAndPlayer(Camera cam, Transform playerTransform)
        {
            _camera = cam;
            _playerTransform = playerTransform;
        }

        public void Clear()
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Root != null)
                {
                    DestroySafe(_entries[i].Root.gameObject);
                }
            }
            _entries.Clear();
        }

        public void RegisterObjective(
            string id,
            string label,
            Transform target,
            Color accentColor,
            Func<bool> isActivePredicate = null,
            Vector3 fallbackWorldPosition = default)
        {
            if (string.IsNullOrEmpty(id))
            {
                return;
            }

            RemoveObjective(id);

            RectTransform root = null;
            TMP_Text txt = null;
            Image dot = null;

            if (_container != null)
            {
                var go = new GameObject("Waypoint_" + id, typeof(RectTransform));
                go.transform.SetParent(_container, false);
                root = go.GetComponent<RectTransform>();
                root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
                root.sizeDelta = new Vector2(220f, 36f);

                var dotGo = new GameObject("Dot", typeof(RectTransform), typeof(Image));
                dotGo.transform.SetParent(root, false);
                dot = dotGo.GetComponent<Image>();
                dot.color = accentColor;
                dot.raycastTarget = false;
                var dotRt = dot.rectTransform;
                dotRt.anchorMin = dotRt.anchorMax = new Vector2(0.5f, 0.5f);
                dotRt.anchoredPosition = new Vector2(0f, 12f);
                dotRt.sizeDelta = new Vector2(10f, 10f);

                var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.transform.SetParent(root, false);
                txt = txtGo.GetComponent<TextMeshProUGUI>();
                txt.fontSize = 13f;
                txt.alignment = TextAlignmentOptions.Center;
                txt.color = Color.white;
                txt.raycastTarget = false;
                var txtRt = txt.rectTransform;
                txtRt.anchorMin = txtRt.anchorMax = new Vector2(0.5f, 0.5f);
                txtRt.anchoredPosition = new Vector2(0f, -6f);
                txtRt.sizeDelta = new Vector2(240f, 22f);
            }

            _entries.Add(new WaypointEntry
            {
                Id = id,
                Label = string.IsNullOrWhiteSpace(label) ? id.ToUpperInvariant() : label.ToUpperInvariant(),
                Target = target,
                FallbackWorldPosition = fallbackWorldPosition,
                AccentColor = accentColor,
                IsActivePredicate = isActivePredicate,
                Root = root,
                Text = txt,
                Dot = dot
            });
        }

        public bool RemoveObjective(string id)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (string.Equals(_entries[i].Id, id, StringComparison.Ordinal))
                {
                    if (_entries[i].Root != null)
                    {
                        DestroySafe(_entries[i].Root.gameObject);
                    }
                    _entries.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        private void LateUpdate()
        {
            RefreshPositions();
        }

        public void RefreshPositions()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
            }

            Vector2 canvasSize = _container != null && _container.rect.width > 10f && _container.rect.height > 10f
                ? _container.rect.size
                : new Vector2(Screen.width > 0 ? Screen.width : 1920f, Screen.height > 0 ? Screen.height : 1080f);

            Vector3 distOrigin = _playerTransform != null
                ? _playerTransform.position
                : (_camera != null ? _camera.transform.position : Vector3.zero);

            for (int i = 0; i < _entries.Count; i++)
            {
                WaypointEntry e = _entries[i];
                bool active = e.IsActivePredicate == null || e.IsActivePredicate();
                if (!active || (e.Target == null && e.FallbackWorldPosition == Vector3.zero))
                {
                    if (e.Root != null) e.Root.gameObject.SetActive(false);
                    continue;
                }

                if (e.Root != null) e.Root.gameObject.SetActive(true);
                Vector3 worldPos = (e.Target != null ? e.Target.position : e.FallbackWorldPosition) + Vector3.up * 2.2f;

                if (_camera != null && e.Root != null)
                {
                    ComputeScreenMarker(
                        worldPos,
                        distOrigin,
                        _camera,
                        canvasSize,
                        EdgePaddingPx,
                        out Vector2 anchoredPos,
                        out bool isOffScreen,
                        out string chevron,
                        out float distanceMeters);

                    e.Root.anchoredPosition = anchoredPos;
                    if (e.Text != null)
                    {
                        string prefix = isOffScreen ? chevron + " " : string.Empty;
                        e.Text.text = $"{prefix}{e.Label} — {Mathf.RoundToInt(distanceMeters)}m";
                    }
                    if (e.Dot != null)
                    {
                        e.Dot.color = e.AccentColor;
                    }
                }
            }
        }

        public static void ComputeScreenMarker(
            Vector3 worldPos,
            Vector3 distanceOrigin,
            Camera cam,
            Vector2 canvasSize,
            float edgePadding,
            out Vector2 anchoredPos,
            out bool isOffScreen,
            out string chevron,
            out float distanceMeters)
        {
            distanceMeters = Vector3.Distance(distanceOrigin, worldPos);
            Vector3 vp = cam.WorldToViewportPoint(worldPos);
            bool behind = vp.z < 0f;

            Vector2 centered = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
            if (behind)
            {
                centered = -centered;
            }

            isOffScreen = behind || vp.x < 0.04f || vp.x > 0.96f || vp.y < 0.06f || vp.y > 0.94f;

            float halfW = Mathf.Max(60f, (canvasSize.x * 0.5f) - edgePadding);
            float halfH = Mathf.Max(40f, (canvasSize.y * 0.5f) - edgePadding);

            Vector2 rawPos = new Vector2(centered.x * canvasSize.x, centered.y * canvasSize.y);
            if (isOffScreen)
            {
                if (rawPos.sqrMagnitude < 0.001f)
                {
                    rawPos = new Vector2(0f, -halfH);
                }

                float scaleX = Mathf.Abs(rawPos.x) > 0.001f ? halfW / Mathf.Abs(rawPos.x) : float.MaxValue;
                float scaleY = Mathf.Abs(rawPos.y) > 0.001f ? halfH / Mathf.Abs(rawPos.y) : float.MaxValue;
                float scale = Mathf.Min(scaleX, scaleY);
                anchoredPos = rawPos * scale;

                if (Mathf.Abs(anchoredPos.x) >= Mathf.Abs(anchoredPos.y))
                {
                    chevron = anchoredPos.x >= 0f ? "▶" : "◀";
                }
                else
                {
                    chevron = anchoredPos.y >= 0f ? "▲" : "▼";
                }
            }
            else
            {
                anchoredPos = new Vector2(
                    Mathf.Clamp(rawPos.x, -halfW, halfW),
                    Mathf.Clamp(rawPos.y, -halfH, halfH));
                chevron = string.Empty;
            }
        }

        private static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
