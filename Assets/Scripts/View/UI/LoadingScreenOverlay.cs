using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// Reusable uGUI loading screen overlay with mission title, tactical tip, and progress bar.
    /// </summary>
    public sealed class LoadingScreenOverlay : MonoBehaviour
    {
        private static readonly string[] TacticalTips =
        {
            "TIP: Use cover and flank routes in Sector 2 to bypass sentry fire.",
            "TIP: Headshots deal bonus damage. Tap-fire at long range.",
            "TIP: Ziplines and jump pads let you reposition rapidly across vertical lanes.",
            "TIP: Watch for hazard zones in Sector 4—stay on elevated catwalks."
        };

        private GameObject _root;
        private TMP_Text _titleText;
        private TMP_Text _tipText;
        private Image _progressFill;

        public bool IsVisible => _root != null && _root.activeSelf;

        public void Show(string title, float progress = 0f, int tipIndex = -1)
        {
            EnsureBuilt();
            _root.SetActive(true);
            _titleText.text = string.IsNullOrEmpty(title) ? "DEPLOYING..." : title;
            int idx = tipIndex >= 0 ? tipIndex % TacticalTips.Length : Random.Range(0, TacticalTips.Length);
            _tipText.text = TacticalTips[idx];
            SetProgress(progress);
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
            if (_root != null)
            {
                _root.SetActive(false);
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
            _root.GetComponent<Image>().color = new Color(0.03f, 0.05f, 0.08f, 0.96f);

            _titleText = CreateText("LoadingTitle", _root.transform, "DEPLOYING...", 32,
                new Vector2(0.1f, 0.55f), new Vector2(0.9f, 0.65f), new Color(0.75f, 0.96f, 1f));

            _tipText = CreateText("LoadingTip", _root.transform, string.Empty, 18,
                new Vector2(0.15f, 0.42f), new Vector2(0.85f, 0.50f), new Color(0.68f, 0.76f, 0.84f));

            var barBg = new GameObject("ProgressBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(_root.transform, false);
            var bgRect = (RectTransform)barBg.transform;
            bgRect.anchorMin = new Vector2(0.2f, 0.34f);
            bgRect.anchorMax = new Vector2(0.8f, 0.365f);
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

        private static TMP_Text CreateText(string name, Transform parent, string text, float size,
            Vector2 anchorMin, Vector2 anchorMax, Color color)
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
            tmp.alignment = TextAlignmentOptions.Center;
            return tmp;
        }
    }
}
