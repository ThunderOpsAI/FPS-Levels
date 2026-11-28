using System;
using System.Collections.Generic;
using Studio.Core.Foundation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// Coordinates the 9 customizable <see cref="DraggableHudWidget"/> instances,
    /// per-element Scale/Opacity/Snap-to-Grid inspector bar, presets, and ISaveService persistence.
    /// </summary>
    public sealed class HudLayoutEditorController : MonoBehaviour
    {
        private readonly Dictionary<HudControlId, DraggableHudWidget> _widgets =
            new Dictionary<HudControlId, DraggableHudWidget>();

        private HudLayoutProfile _activeProfile;
        private HudControlId? _selectedControlId;
        private ISaveService _injectedSaveService;

        private GameObject _inspectorRoot;
        private TMP_Text _selectedLabelText;
        private Slider _scaleSlider;
        private Slider _opacitySlider;
        private Toggle _snapToGridToggle;
        private bool _suppressInspectorCallbacks;

        public bool IsEditMode { get; private set; }
        public HudLayoutProfile ActiveProfile => _activeProfile;
        public HudControlId? SelectedControlId => _selectedControlId;
        public IReadOnlyDictionary<HudControlId, DraggableHudWidget> Widgets => _widgets;

        public event Action<bool> OnEditModeChanged;
        public event Action<HudLayoutProfile> OnLayoutSaved;
        public event Action<HudLayoutProfile> OnLayoutApplied;

        public void SetSaveService(ISaveService saveService)
        {
            _injectedSaveService = saveService;
        }

        public void BindWidgets(IEnumerable<DraggableHudWidget> widgets)
        {
            foreach (var kvp in _widgets)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.OnWidgetSelected -= HandleWidgetSelected;
                    kvp.Value.OnWidgetLayoutChanged -= HandleWidgetLayoutChanged;
                }
            }

            _widgets.Clear();

            if (widgets != null)
            {
                foreach (DraggableHudWidget widget in widgets)
                {
                    if (widget == null)
                    {
                        continue;
                    }

                    _widgets[widget.ControlId] = widget;
                    widget.OnWidgetSelected += HandleWidgetSelected;
                    widget.OnWidgetLayoutChanged += HandleWidgetLayoutChanged;
                }
            }

            if (_activeProfile == null)
            {
                LoadActiveLayout();
            }
            else
            {
                ApplyProfile(_activeProfile);
            }
        }

        public void BindInspectorControls(
            GameObject inspectorRoot,
            TMP_Text selectedLabelText,
            Slider scaleSlider,
            Slider opacitySlider,
            Toggle snapToGridToggle)
        {
            _inspectorRoot = inspectorRoot;
            _selectedLabelText = selectedLabelText;
            _scaleSlider = scaleSlider;
            _opacitySlider = opacitySlider;
            _snapToGridToggle = snapToGridToggle;

            if (_scaleSlider != null)
            {
                _scaleSlider.minValue = HudLayoutValidator.MinScale;
                _scaleSlider.maxValue = HudLayoutValidator.MaxScale;
                _scaleSlider.onValueChanged.RemoveListener(HandleScaleSliderChanged);
                _scaleSlider.onValueChanged.AddListener(HandleScaleSliderChanged);
            }

            if (_opacitySlider != null)
            {
                _opacitySlider.minValue = HudLayoutValidator.MinOpacity;
                _opacitySlider.maxValue = HudLayoutValidator.MaxOpacity;
                _opacitySlider.onValueChanged.RemoveListener(HandleOpacitySliderChanged);
                _opacitySlider.onValueChanged.AddListener(HandleOpacitySliderChanged);
            }

            if (_snapToGridToggle != null)
            {
                _snapToGridToggle.onValueChanged.RemoveListener(HandleSnapToggleChanged);
                _snapToGridToggle.onValueChanged.AddListener(HandleSnapToggleChanged);
            }

            if (_inspectorRoot != null)
            {
                _inspectorRoot.SetActive(IsEditMode);
            }

            RefreshInspectorUi();
        }

        public void EnterEditMode()
        {
            if (_activeProfile == null)
            {
                LoadActiveLayout();
            }

            IsEditMode = true;
            foreach (var kvp in _widgets)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.SetEditModeEnabled(true);
                }
            }

            if (_inspectorRoot != null)
            {
                _inspectorRoot.SetActive(true);
            }

            if (!_selectedControlId.HasValue)
            {
                SelectWidget(HudControlId.FireButton);
            }
            else
            {
                RefreshInspectorUi();
            }

            OnEditModeChanged?.Invoke(true);
        }

        public void ExitEditMode(bool saveChanges = true)
        {
            if (saveChanges && _activeProfile != null)
            {
                SaveActiveLayout();
            }

            IsEditMode = false;
            foreach (var kvp in _widgets)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.SetEditModeEnabled(false);
                }
            }

            if (_inspectorRoot != null)
            {
                _inspectorRoot.SetActive(false);
            }

            OnEditModeChanged?.Invoke(false);
        }

        public void SelectWidget(HudControlId controlId)
        {
            _selectedControlId = controlId;
            foreach (var kvp in _widgets)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.SetSelected(IsEditMode && kvp.Key == controlId);
                }
            }

            RefreshInspectorUi();
        }

        public void SetSelectedScale(float scale)
        {
            if (!_selectedControlId.HasValue)
            {
                return;
            }

            if (_widgets.TryGetValue(_selectedControlId.Value, out DraggableHudWidget widget) && widget != null)
            {
                widget.SetScale(scale);
            }
            else if (_activeProfile != null)
            {
                HudControlLayout layout = _activeProfile.FindControl(_selectedControlId.Value);
                if (layout != null)
                {
                    layout.scale = HudLayoutValidator.ClampScale(scale);
                }
            }

            RefreshInspectorUi();
        }

        public void SetSelectedOpacity(float opacity)
        {
            if (!_selectedControlId.HasValue)
            {
                return;
            }

            if (_widgets.TryGetValue(_selectedControlId.Value, out DraggableHudWidget widget) && widget != null)
            {
                widget.SetOpacity(opacity);
            }
            else if (_activeProfile != null)
            {
                HudControlLayout layout = _activeProfile.FindControl(_selectedControlId.Value);
                if (layout != null)
                {
                    layout.opacity = HudLayoutValidator.ClampOpacity(opacity);
                }
            }

            RefreshInspectorUi();
        }

        public void SetSnapToGrid(bool snapToGrid)
        {
            if (_activeProfile == null)
            {
                _activeProfile = HudLayoutValidator.CreateDefaultPreset1();
            }

            _activeProfile.snapToGrid = snapToGrid;
            foreach (var kvp in _widgets)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.SnapToGrid = snapToGrid;
                }
            }

            if (snapToGrid)
            {
                ApplyProfile(_activeProfile);
            }

            RefreshInspectorUi();
        }

        public void LoadPreset(int presetIndex)
        {
            ISaveService saveService = ResolveSaveService();
            HudLayoutProfile loaded = HudLayoutValidator.LoadPreset(saveService, presetIndex);
            ApplyProfile(loaded);
        }

        public void SavePreset(int presetIndex)
        {
            if (_activeProfile == null)
            {
                _activeProfile = HudLayoutValidator.CreateDefaultPreset1();
            }

            ISaveService saveService = ResolveSaveService();
            if (saveService != null)
            {
                HudLayoutValidator.SavePreset(saveService, presetIndex, _activeProfile);
            }
        }

        public void ResetToDefault(int presetIndex = 1)
        {
            HudLayoutProfile defaults = HudLayoutValidator.ResetToDefault(presetIndex);
            ApplyProfile(defaults);
        }

        public void SaveActiveLayout()
        {
            if (_activeProfile == null)
            {
                _activeProfile = HudLayoutValidator.CreateDefaultPreset1();
            }

            _activeProfile = HudLayoutValidator.ValidateAndNormalize(_activeProfile);

            ISaveService saveService = ResolveSaveService();
            if (saveService != null)
            {
                HudLayoutValidator.SaveProfile(saveService, _activeProfile);
            }

            OnLayoutSaved?.Invoke(_activeProfile);
        }

        public HudLayoutProfile LoadActiveLayout()
        {
            ISaveService saveService = ResolveSaveService();
            HudLayoutProfile loaded = HudLayoutValidator.LoadProfile(saveService);
            ApplyProfile(loaded);
            return _activeProfile;
        }

        public void ApplyProfile(HudLayoutProfile profile)
        {
            _activeProfile = HudLayoutValidator.ValidateAndNormalize(profile);

            foreach (var kvp in _widgets)
            {
                HudControlLayout controlLayout = _activeProfile.FindControl(kvp.Key);
                if (kvp.Value != null && controlLayout != null)
                {
                    kvp.Value.BindLayout(_activeProfile, controlLayout);
                    kvp.Value.SetSelected(IsEditMode && _selectedControlId == kvp.Key);
                }
            }

            RefreshInspectorUi();
            OnLayoutApplied?.Invoke(_activeProfile);
        }

        private ISaveService ResolveSaveService()
        {
            if (_injectedSaveService != null)
            {
                return _injectedSaveService;
            }

            return ServiceLocator.TryGet<ISaveService>(out ISaveService service) ? service : null;
        }

        private void HandleWidgetSelected(DraggableHudWidget widget)
        {
            if (widget == null)
            {
                return;
            }

            SelectWidget(widget.ControlId);
        }

        private void HandleWidgetLayoutChanged(DraggableHudWidget widget, HudControlLayout layout)
        {
            RefreshInspectorUi();
        }

        private void HandleScaleSliderChanged(float value)
        {
            if (!_suppressInspectorCallbacks)
            {
                SetSelectedScale(value);
            }
        }

        private void HandleOpacitySliderChanged(float value)
        {
            if (!_suppressInspectorCallbacks)
            {
                SetSelectedOpacity(value);
            }
        }

        private void HandleSnapToggleChanged(bool isOn)
        {
            if (!_suppressInspectorCallbacks)
            {
                SetSnapToGrid(isOn);
            }
        }

        private void RefreshInspectorUi()
        {
            _suppressInspectorCallbacks = true;
            try
            {
                if (_activeProfile == null)
                {
                    return;
                }

                if (_snapToGridToggle != null)
                {
                    _snapToGridToggle.isOn = _activeProfile.snapToGrid;
                }

                if (!_selectedControlId.HasValue)
                {
                    return;
                }

                HudControlLayout layout = _activeProfile.FindControl(_selectedControlId.Value);
                if (layout == null)
                {
                    return;
                }

                if (_selectedLabelText != null)
                {
                    _selectedLabelText.text = $"{_selectedControlId.Value} ({layout.scale:0.00}x)";
                }

                if (_scaleSlider != null)
                {
                    _scaleSlider.value = layout.scale;
                }

                if (_opacitySlider != null)
                {
                    _opacitySlider.value = layout.opacity;
                }
            }
            finally
            {
                _suppressInspectorCallbacks = false;
            }
        }
    }
}
