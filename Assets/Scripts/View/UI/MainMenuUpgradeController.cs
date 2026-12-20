using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// Near-future 2046 main menu header, mode badge, and privacy/consent entry point.
    /// </summary>
    public sealed class MainMenuUpgradeController : MonoBehaviour
    {
        public event Action OnPrivacySettingsRequested;

        private GameObject _headerRoot;
        private TMP_Text _subtitleText;

        public void Initialize(Transform canvasRoot)
        {
            if (canvasRoot == null || _headerRoot != null)
            {
                return;
            }

            _headerRoot = new GameObject("MainMenuUpgradeHeader", typeof(RectTransform));
            _headerRoot.transform.SetParent(canvasRoot, false);
            var rect = (RectTransform)_headerRoot.transform;
            rect.anchorMin = new Vector2(0.05f, 0.86f);
            rect.anchorMax = new Vector2(0.95f, 0.96f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var subGo = new GameObject("EraSubtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(_headerRoot.transform, false);
            var subRect = (RectTransform)subGo.transform;
            subRect.anchorMin = new Vector2(0f, 0f);
            subRect.anchorMax = new Vector2(0.7f, 1f);
            subRect.offsetMin = Vector2.zero;
            subRect.offsetMax = Vector2.zero;
            _subtitleText = subGo.GetComponent<TextMeshProUGUI>();
            _subtitleText.text = "SECTOR 2046 // TACTICAL DEPLOYMENT";
            _subtitleText.fontSize = 16f;
            _subtitleText.color = new Color(0.54f, 0.78f, 0.88f, 1f);
            _subtitleText.alignment = TextAlignmentOptions.Left;

            var btnGo = new GameObject("PrivacyButton", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(_headerRoot.transform, false);
            var btnRect = (RectTransform)btnGo.transform;
            btnRect.anchorMin = new Vector2(0.78f, 0.15f);
            btnRect.anchorMax = new Vector2(0.98f, 0.85f);
            btnRect.offsetMin = Vector2.zero;
            btnRect.offsetMax = Vector2.zero;
            btnGo.GetComponent<Image>().color = new Color(0.10f, 0.16f, 0.22f, 0.9f);
            btnGo.GetComponent<Button>().onClick.AddListener(() => OnPrivacySettingsRequested?.Invoke());

            var btnTxtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            btnTxtGo.transform.SetParent(btnGo.transform, false);
            var btnTxtRect = (RectTransform)btnTxtGo.transform;
            btnTxtRect.anchorMin = Vector2.zero;
            btnTxtRect.anchorMax = Vector2.one;
            btnTxtRect.offsetMin = Vector2.zero;
            btnTxtRect.offsetMax = Vector2.zero;
            var btnTmp = btnTxtGo.GetComponent<TextMeshProUGUI>();
            btnTmp.text = "PRIVACY";
            btnTmp.fontSize = 14f;
            btnTmp.color = Color.white;
            btnTmp.alignment = TextAlignmentOptions.Center;
        }
    }
}
