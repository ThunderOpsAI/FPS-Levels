using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// Individual HUD control supporting 0.50s hold-and-drag repositioning,
    /// cyan selection ring highlight, scale/opacity styling, and safe-area clamping.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class DraggableHudWidget : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public const float DefaultLongPressThresholdSec = 0.50f;
        public static readonly Color SelectionCyanColor = new Color(0.0f, 0.898f, 1.0f, 0.95f);

        [SerializeField] private HudControlId controlId;
        [SerializeField] private float longPressThresholdSec = DefaultLongPressThresholdSec;
        [SerializeField] private Image selectionRingImage;

        private RectTransform _rectTransform;
        private CanvasGroup _canvasGroup;
        private HudLayoutProfile _boundProfile;
        private HudControlLayout _boundLayout;

        private bool _isPointerDown;
        private float _holdElapsedSec;
        private bool _isDragging;

        public HudControlId ControlId => controlId;
        public float LongPressThresholdSec => longPressThresholdSec;
        public bool IsEditModeEnabled { get; private set; }
        public bool IsSelected { get; private set; }
        public bool IsDragging => _isDragging;
        public bool SnapToGrid { get; set; } = true;
        public float HoldElapsedSec => _holdElapsedSec;

        public RectTransform RectTransform => _rectTransform != null ? _rectTransform : (_rectTransform = GetComponent<RectTransform>());
        public CanvasGroup CanvasGroup => _canvasGroup != null ? _canvasGroup : (_canvasGroup = GetComponent<CanvasGroup>());
        public Image SelectionRingImage => selectionRingImage;
        public HudControlLayout CurrentLayout => _boundLayout;

        public event Action<DraggableHudWidget> OnWidgetSelected;
        public event Action<DraggableHudWidget, HudControlLayout> OnWidgetLayoutChanged;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _canvasGroup = GetComponent<CanvasGroup>();
            UpdateSelectionVisual();
        }

        private void Update()
        {
            if (!_isPointerDown || _isDragging || !IsEditModeEnabled)
            {
                return;
            }

            AdvanceHoldTimer(Time.unscaledDeltaTime);
        }

        public void Configure(HudControlId id, Image ringImage = null, float holdThresholdSec = DefaultLongPressThresholdSec)
        {
            controlId = id;
            if (ringImage != null)
            {
                selectionRingImage = ringImage;
            }

            longPressThresholdSec = Mathf.Max(0.05f, holdThresholdSec);
            UpdateSelectionVisual();
        }

        public void SetEditModeEnabled(bool enabled)
        {
            IsEditModeEnabled = enabled;
            if (!enabled)
            {
                _isPointerDown = false;
                _isDragging = false;
                _holdElapsedSec = 0f;
                SetSelected(false);
            }
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            UpdateSelectionVisual();
        }

        public void BindLayout(HudLayoutProfile profile, HudControlLayout layout)
        {
            _boundProfile = profile;
            _boundLayout = layout ?? new HudControlLayout(controlId, 0.5f, 0.5f);
            SnapToGrid = profile != null ? profile.snapToGrid : SnapToGrid;
            ApplyCurrentLayoutToRect();
        }

        public void SetScale(float scale)
        {
            EnsureLayout();
            _boundLayout.scale = HudLayoutValidator.ClampScale(scale);
            ApplyCurrentLayoutToRect();
            OnWidgetLayoutChanged?.Invoke(this, _boundLayout);
        }

        public void SetOpacity(float opacity)
        {
            EnsureLayout();
            _boundLayout.opacity = HudLayoutValidator.ClampOpacity(opacity);
            ApplyCurrentLayoutToRect();
            OnWidgetLayoutChanged?.Invoke(this, _boundLayout);
        }

        public void SetNormalizedPosition(float normalizedX, float normalizedY, bool applySnap = true)
        {
            EnsureLayout();
            bool useSnap = applySnap && (_boundProfile != null ? _boundProfile.snapToGrid : SnapToGrid);

            Vector2 pos = useSnap
                ? HudLayoutValidator.SnapToGridNormalized(normalizedX, normalizedY)
                : HudLayoutValidator.ClampNormalizedPosition(normalizedX, normalizedY);

            _boundLayout.normalizedX = pos.x;
            _boundLayout.normalizedY = pos.y;
            ApplyCurrentLayoutToRect();
            OnWidgetLayoutChanged?.Invoke(this, _boundLayout);
        }

        public void AdvanceHoldTimer(float deltaTime)
        {
            if (!_isPointerDown || _isDragging || !IsEditModeEnabled)
            {
                return;
            }

            _holdElapsedSec += Mathf.Max(0f, deltaTime);
            if (_holdElapsedSec >= longPressThresholdSec)
            {
                ActivateLongPressDrag();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsEditModeEnabled)
            {
                return;
            }

            _isPointerDown = true;
            _isDragging = false;
            _holdElapsedSec = 0f;

            SetSelected(true);
            OnWidgetSelected?.Invoke(this);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!IsEditModeEnabled || !_isPointerDown || !_isDragging)
            {
                return;
            }

            RectTransform parentRect = RectTransform.parent as RectTransform;
            if (parentRect == null)
            {
                return;
            }

            Camera cam = eventData != null ? eventData.pressEventCamera : null;
            Vector2 screenPos = eventData != null ? eventData.position : Vector2.zero;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screenPos, cam, out Vector2 localPoint))
            {
                Rect rect = parentRect.rect;
                float width = Mathf.Max(1f, rect.width);
                float height = Mathf.Max(1f, rect.height);
                float normX = (localPoint.x - rect.xMin) / width;
                float normY = (localPoint.y - rect.yMin) / height;

                SetNormalizedPosition(normX, normY, applySnap: true);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPointerDown = false;
            _isDragging = false;
            _holdElapsedSec = 0f;
        }

        public void ApplyCurrentLayoutToRect()
        {
            if (_boundLayout == null)
            {
                return;
            }

            RectTransform rt = RectTransform;
            Vector2 anchor = new Vector2(_boundLayout.normalizedX, _boundLayout.normalizedY);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one * HudLayoutValidator.ClampScale(_boundLayout.scale);

            CanvasGroup cg = CanvasGroup;
            cg.alpha = HudLayoutValidator.ClampOpacity(_boundLayout.opacity);
            gameObject.SetActive(_boundLayout.visible);
        }

        private void ActivateLongPressDrag()
        {
            _isDragging = true;
            SetSelected(true);
            OnWidgetSelected?.Invoke(this);
        }

        private void EnsureLayout()
        {
            if (_boundLayout == null)
            {
                _boundLayout = new HudControlLayout(controlId, 0.5f, 0.5f);
            }
        }

        private void UpdateSelectionVisual()
        {
            if (selectionRingImage == null)
            {
                return;
            }

            selectionRingImage.color = SelectionCyanColor;
            selectionRingImage.enabled = IsEditModeEnabled && IsSelected;
        }
    }
}
