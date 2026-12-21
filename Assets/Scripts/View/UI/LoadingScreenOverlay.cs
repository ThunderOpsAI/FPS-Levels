using System;
using FPS.Core.Catalog;
using FPS.Core.Models;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// Reusable opaque uGUI loading screen overlay featuring the player's selected 3D operator
    /// (via <see cref="OperatorPreviewBinder"/>), operator name/role, equipped primary weapon,
    /// mission/mode title, tactical tip, and progress bar.
    /// </summary>
    public sealed class LoadingScreenOverlay : MonoBehaviour
    {
        private const string SelectedOperatorPrefKey = "vanguard_selected_operator";
        private const string SelectedPrimaryWeaponPrefKey = "vanguard_selected_primary_weapon";

        private static readonly string[] TacticalTips =
        {
            "TIP: Use cover and flank routes in Sector 2 to bypass sentry fire.",
            "TIP: Headshots deal bonus damage. Tap-fire at long range.",
            "TIP: Ziplines and jump pads let you reposition rapidly across vertical lanes.",
            "TIP: Watch for hazard zones in Sector 4—stay on elevated catwalks."
        };

        /// <summary>
        /// Cycle-free binder hook registered by FPS.View.Integration to attach
        /// <c>OperatorShowcasePreview</c> onto the loading screen RawImage without creating
        /// an asmdef dependency from FPS.View.UI to FPS.View.Integration.
        /// </summary>
        public static Func<RawImage, Color, Component> OperatorPreviewBinder { get; set; }

        private readonly DefaultCatalogRegistry _catalog = new DefaultCatalogRegistry();

        private GameObject _root;
        private Image _backdropImage;
        private RawImage _operatorPreviewImage;
        private Component _attachedPreviewComponent;
        private TMP_Text _operatorNameText;
        private TMP_Text _operatorRoleText;
        private TMP_Text _weaponText;
        private TMP_Text _titleText;
        private TMP_Text _tipText;
        private Image _progressFill;

        public bool IsVisible => _root != null && _root.activeSelf;
        public Color BackdropColor => _backdropImage != null ? _backdropImage.color : Color.clear;
        public string DisplayedOperatorName => _operatorNameText != null ? _operatorNameText.text : string.Empty;
        public string DisplayedOperatorRole => _operatorRoleText != null ? _operatorRoleText.text : string.Empty;
        public string DisplayedWeaponName => _weaponText != null ? _weaponText.text : string.Empty;
        public Component AttachedPreviewComponent => _attachedPreviewComponent;

        public void Show(
            string title,
            float progress = 0f,
            int tipIndex = -1,
            string operatorId = null,
            string weaponId = null)
        {
            EnsureBuilt();
            _root.SetActive(true);
            _titleText.text = string.IsNullOrEmpty(title) ? "DEPLOYING..." : title;

            int idx = tipIndex >= 0
                ? tipIndex % TacticalTips.Length
                : UnityEngine.Random.Range(0, TacticalTips.Length);
            _tipText.text = TacticalTips[idx];
            SetProgress(progress);

            string resolvedOpId = !string.IsNullOrEmpty(operatorId)
                ? operatorId
                : PlayerPrefs.GetString(SelectedOperatorPrefKey, "op_vanguard");
            string resolvedWeaponId = !string.IsNullOrEmpty(weaponId)
                ? weaponId
                : PlayerPrefs.GetString(SelectedPrimaryWeaponPrefKey, "wpn_ar9_pulse");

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

            if (_catalog.TryGetWeapon(resolvedWeaponId, out WeaponDefinition weaponDef))
            {
                _weaponText.text = $"PRIMARY:  {weaponDef.DisplayName.ToUpperInvariant()}";
            }
            else
            {
                _weaponText.text = $"PRIMARY:  {resolvedWeaponId.ToUpperInvariant()}";
            }

            CleanupPreview();
            if (_operatorPreviewImage != null && OperatorPreviewBinder != null)
            {
                _attachedPreviewComponent = OperatorPreviewBinder.Invoke(_operatorPreviewImage, accentColor);
            }
        }

        public void SetProgress(float progress)
        {
            if (_progressFill != null)
            {
                _progressFill.fillAmount = Mathf.Clamp01(progress);
            }
        }

        public void Hide()
        {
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

        private void EnsureBuilt()
        {
            if (_root != null)
            {
                return;
            }

            _root = new GameObject("LoadingScreenOverlay", typeof(RectTransform), typeof(Image));
            _root.transform.SetParent(transform, false);
            var rootRect = (RectTransform)_root.transform;
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            _backdropImage = _root.GetComponent<Image>();
            _backdropImage.color = new Color(0.02f, 0.035f, 0.06f, 1f);
            _backdropImage.raycastTarget = true;

            // Left Operator Showcase Card
            var showcaseBg = new GameObject("OperatorShowcaseBg", typeof(RectTransform), typeof(Image));
            showcaseBg.transform.SetParent(_root.transform, false);
            var showcaseBgRect = (RectTransform)showcaseBg.transform;
            showcaseBgRect.anchorMin = new Vector2(0.08f, 0.16f);
            showcaseBgRect.anchorMax = new Vector2(0.36f, 0.84f);
            showcaseBgRect.offsetMin = Vector2.zero;
            showcaseBgRect.offsetMax = Vector2.zero;
            showcaseBg.GetComponent<Image>().color = new Color(0.03f, 0.055f, 0.095f, 1f);

            var previewGo = new GameObject("OperatorPreviewImage", typeof(RectTransform), typeof(RawImage));
            previewGo.transform.SetParent(_root.transform, false);
            var previewRect = (RectTransform)previewGo.transform;
            previewRect.anchorMin = new Vector2(0.09f, 0.30f);
            previewRect.anchorMax = new Vector2(0.35f, 0.82f);
            previewRect.offsetMin = Vector2.zero;
            previewRect.offsetMax = Vector2.zero;
            _operatorPreviewImage = previewGo.GetComponent<RawImage>();
            _operatorPreviewImage.raycastTarget = false;

            _operatorNameText = CreateText("OperatorName", _root.transform, "VANGUARD", 28,
                new Vector2(0.09f, 0.24f), new Vector2(0.35f, 0.295f), new Color(0.18f, 0.76f, 1f), TextAlignmentOptions.Center);

            _operatorRoleText = CreateText("OperatorRole", _root.transform, "ASSAULT", 15,
                new Vector2(0.09f, 0.20f), new Vector2(0.35f, 0.24f), new Color(0.75f, 0.84f, 0.92f), TextAlignmentOptions.Center);

            _weaponText = CreateText("EquippedPrimary", _root.transform, "PRIMARY:  AR-9 PULSE RIFLE", 15,
                new Vector2(0.09f, 0.165f), new Vector2(0.35f, 0.20f), Color.white, TextAlignmentOptions.Center);

            // Right Mission & Progress Info
            _titleText = CreateText("LoadingTitle", _root.transform, "DEPLOYING...", 38,
                new Vector2(0.40f, 0.58f), new Vector2(0.92f, 0.72f), new Color(0.75f, 0.96f, 1f), TextAlignmentOptions.Left);

            _tipText = CreateText("LoadingTip", _root.transform, string.Empty, 20,
                new Vector2(0.40f, 0.44f), new Vector2(0.92f, 0.54f), new Color(0.68f, 0.76f, 0.84f), TextAlignmentOptions.Left);

            var barBg = new GameObject("ProgressBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(_root.transform, false);
            var bgRect = (RectTransform)barBg.transform;
            bgRect.anchorMin = new Vector2(0.40f, 0.34f);
            bgRect.anchorMax = new Vector2(0.92f, 0.37f);
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            barBg.GetComponent<Image>().color = new Color(0.12f, 0.18f, 0.24f, 1f);

            var barFill = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            barFill.transform.SetParent(barBg.transform, false);
            var fillRect = (RectTransform)barFill.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            _progressFill = barFill.GetComponent<Image>();
            _progressFill.color = new Color(0.18f, 0.82f, 0.95f, 1f);
            _progressFill.type = Image.Type.Filled;
            _progressFill.fillMethod = Image.FillMethod.Horizontal;
            _progressFill.fillAmount = 0f;
        }

        private static TMP_Text CreateText(
            string name,
            Transform parent,
            string text,
            float size,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
