using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// Near-future 2046 CoD/Fortnite-inspired main menu chrome:
    /// - Top header bar with codename, Player Profile Pill (RANK / XP / SCRAP), and PRIVACY button
    /// - Left-docked playlist stack styling preserving exact BootHubCanvas button names/listeners
    /// - Bottom-right active operator/weapon LOADOUT READY badge
    /// </summary>
    public sealed class MainMenuUpgradeController : MonoBehaviour
    {
        public event Action OnPrivacySettingsRequested;

        private GameObject _headerRoot;
        private TMP_Text _subtitleText;
        private TMP_Text _profilePillText;
        private GameObject _loadoutBadgeRoot;
        private Image _loadoutAccentBar;
        private TMP_Text _loadoutOperatorText;
        private TMP_Text _loadoutWeaponText;

        public bool IsLobbyStyled { get; private set; }
        public string ProfilePillText => _profilePillText != null ? _profilePillText.text : string.Empty;
        public string LoadoutBadgeOperatorText => _loadoutOperatorText != null ? _loadoutOperatorText.text : string.Empty;

        public void Initialize(Transform canvasRoot)
        {
            if (canvasRoot == null || _headerRoot != null)
            {
                return;
            }

            _headerRoot = new GameObject("MainMenuUpgradeHeader", typeof(RectTransform), typeof(Image));
            _headerRoot.transform.SetParent(canvasRoot, false);
            var rect = (RectTransform)_headerRoot.transform;
            rect.anchorMin = new Vector2(0.04f, 0.89f);
            rect.anchorMax = new Vector2(0.96f, 0.97f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var headerBg = _headerRoot.GetComponent<Image>();
            headerBg.color = new Color(0.02f, 0.04f, 0.07f, 0.82f);
            headerBg.raycastTarget = false;

            CreateBar("HeaderAccentLine", _headerRoot.transform, new Color(0.18f, 0.78f, 1f, 0.95f),
                new Vector2(0f, 0f), new Vector2(1f, 0.04f));

            var subGo = new GameObject("EraSubtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(_headerRoot.transform, false);
            Stretch((RectTransform)subGo.transform, new Vector2(0.02f, 0.08f), new Vector2(0.46f, 0.92f));
            _subtitleText = subGo.GetComponent<TextMeshProUGUI>();
            _subtitleText.text = "VANGUARD BREACH // 2046  •  HANGAR LOBBY";
            _subtitleText.fontSize = 18f;
            _subtitleText.fontStyle = FontStyles.Bold;
            _subtitleText.color = new Color(0.76f, 0.92f, 1f, 1f);
            _subtitleText.alignment = TextAlignmentOptions.Left;
            _subtitleText.raycastTarget = false;

            // Player Profile Pill (Rank / XP / Scrap)
            var pillBg = CreateBar("PlayerProfilePill", _headerRoot.transform,
                new Color(0.05f, 0.09f, 0.14f, 0.94f), new Vector2(0.56f, 0.18f), new Vector2(0.84f, 0.82f));
            CreateBar("ProfilePillAccent", pillBg.transform,
                new Color(0.96f, 0.72f, 0.20f, 0.95f), new Vector2(0f, 0f), new Vector2(0.018f, 1f));
            var pillTxtGo = new GameObject("ProfilePillText", typeof(RectTransform), typeof(TextMeshProUGUI));
            pillTxtGo.transform.SetParent(pillBg.transform, false);
            Stretch((RectTransform)pillTxtGo.transform, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));
            _profilePillText = pillTxtGo.GetComponent<TextMeshProUGUI>();
            _profilePillText.text = "RANK 1  //  0 XP  •  0 SCRAP";
            _profilePillText.fontSize = 14f;
            _profilePillText.fontStyle = FontStyles.Bold;
            _profilePillText.color = new Color(0.94f, 0.96f, 0.99f, 1f);
            _profilePillText.alignment = TextAlignmentOptions.Center;
            _profilePillText.raycastTarget = false;

            var btnGo = new GameObject("PrivacyButton", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(_headerRoot.transform, false);
            Stretch((RectTransform)btnGo.transform, new Vector2(0.86f, 0.18f), new Vector2(0.98f, 0.82f));
            var btnImg = btnGo.GetComponent<Image>();
            btnImg.color = new Color(0.10f, 0.16f, 0.24f, 0.95f);
            var btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = btnImg;
            ApplyTacticalColorBlock(btn, btnImg.color);
            btn.onClick.AddListener(() => OnPrivacySettingsRequested?.Invoke());

            var btnTxtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            btnTxtGo.transform.SetParent(btnGo.transform, false);
            Stretch((RectTransform)btnTxtGo.transform, Vector2.zero, Vector2.one);
            var btnTmp = btnTxtGo.GetComponent<TextMeshProUGUI>();
            btnTmp.text = "PRIVACY";
            btnTmp.fontSize = 14f;
            btnTmp.fontStyle = FontStyles.Bold;
            btnTmp.color = Color.white;
            btnTmp.alignment = TextAlignmentOptions.Center;
            btnTmp.raycastTarget = false;

            BuildLoadoutReadyBadge(canvasRoot);
        }

        private void BuildLoadoutReadyBadge(Transform canvasRoot)
        {
            if (_loadoutBadgeRoot != null)
            {
                return;
            }

            _loadoutBadgeRoot = new GameObject("LoadoutReadyBadge", typeof(RectTransform), typeof(Image));
            _loadoutBadgeRoot.transform.SetParent(canvasRoot, false);
            Stretch((RectTransform)_loadoutBadgeRoot.transform, new Vector2(0.68f, 0.06f), new Vector2(0.96f, 0.18f));
            var bg = _loadoutBadgeRoot.GetComponent<Image>();
            bg.color = new Color(0.025f, 0.048f, 0.082f, 0.90f);
            bg.raycastTarget = false;

            _loadoutAccentBar = CreateBar("LoadoutAccentBar", _loadoutBadgeRoot.transform,
                new Color(0.18f, 0.78f, 1f, 1f), new Vector2(0f, 0f), new Vector2(0.016f, 1f));

            var tagGo = new GameObject("LoadoutTag", typeof(RectTransform), typeof(TextMeshProUGUI));
            tagGo.transform.SetParent(_loadoutBadgeRoot.transform, false);
            Stretch((RectTransform)tagGo.transform, new Vector2(0.05f, 0.66f), new Vector2(0.95f, 0.92f));
            var tagTmp = tagGo.GetComponent<TextMeshProUGUI>();
            tagTmp.text = "LOADOUT READY  //  ACTIVE OPERATOR";
            tagTmp.fontSize = 12f;
            tagTmp.fontStyle = FontStyles.Bold;
            tagTmp.color = new Color(0.32f, 0.92f, 0.64f, 1f);
            tagTmp.alignment = TextAlignmentOptions.Left;
            tagTmp.raycastTarget = false;

            var opGo = new GameObject("LoadoutOperator", typeof(RectTransform), typeof(TextMeshProUGUI));
            opGo.transform.SetParent(_loadoutBadgeRoot.transform, false);
            Stretch((RectTransform)opGo.transform, new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.68f));
            _loadoutOperatorText = opGo.GetComponent<TextMeshProUGUI>();
            _loadoutOperatorText.text = "VANGUARD  //  ASSAULT";
            _loadoutOperatorText.fontSize = 21f;
            _loadoutOperatorText.fontStyle = FontStyles.Bold;
            _loadoutOperatorText.color = Color.white;
            _loadoutOperatorText.alignment = TextAlignmentOptions.Left;
            _loadoutOperatorText.raycastTarget = false;

            var wpnGo = new GameObject("LoadoutWeapon", typeof(RectTransform), typeof(TextMeshProUGUI));
            wpnGo.transform.SetParent(_loadoutBadgeRoot.transform, false);
            Stretch((RectTransform)wpnGo.transform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.34f));
            _loadoutWeaponText = wpnGo.GetComponent<TextMeshProUGUI>();
            _loadoutWeaponText.text = "PRIMARY:  AR-9 PULSE RIFLE";
            _loadoutWeaponText.fontSize = 14f;
            _loadoutWeaponText.color = new Color(0.72f, 0.84f, 0.94f, 1f);
            _loadoutWeaponText.alignment = TextAlignmentOptions.Left;
            _loadoutWeaponText.raycastTarget = false;
        }

        public void UpdateProfileBadge(int rank, int xp, int scrap)
        {
            if (_profilePillText != null)
            {
                _profilePillText.text = $"RANK {Mathf.Max(1, rank)}  //  {Mathf.Max(0, xp)} XP  •  {Mathf.Max(0, scrap)} SCRAP";
            }
        }

        public void UpdateLoadoutBadge(string operatorDisplay, string role, string weaponDisplay, Color accentColor)
        {
            if (_loadoutAccentBar != null)
            {
                _loadoutAccentBar.color = accentColor;
            }
            if (_loadoutOperatorText != null)
            {
                _loadoutOperatorText.text = $"{operatorDisplay.ToUpperInvariant()}  //  {role.ToUpperInvariant()}";
            }
            if (_loadoutWeaponText != null)
            {
                _loadoutWeaponText.text = $"PRIMARY:  {weaponDisplay.ToUpperInvariant()}";
            }
        }

        /// <summary>
        /// Restyles the existing BootHubCanvas playlist cards/buttons into a crisp left-docked
        /// CoD/Fortnite lobby stack so the live 3D hero operator stands unobstructed on the right-center.
        /// Preserves every button GameObject name and persistent onClick listener.
        /// </summary>
        public void ApplyLobbyLayoutStyle(Transform canvasRoot)
        {
            if (canvasRoot == null)
            {
                return;
            }

            // Hide legacy opaque top bar / right card backgrounds so the live 3D Hangar shines through.
            Transform legacyHeader = canvasRoot.Find("HeaderBar");
            if (legacyHeader != null)
            {
                legacyHeader.gameObject.SetActive(false);
            }

            Transform campaignPanel = canvasRoot.Find("CampaignCardPanel");
            Transform mpPanel = canvasRoot.Find("MultiplayerCardPanel");
            if (campaignPanel != null)
            {
                var rt = campaignPanel.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.04f, 0.56f);
                rt.anchorMax = new Vector2(0.39f, 0.84f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                if (campaignPanel.TryGetComponent(out Image cImg))
                {
                    cImg.color = new Color(0.02f, 0.045f, 0.08f, 0.84f);
                }
            }

            if (mpPanel != null)
            {
                var rt = mpPanel.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.04f, 0.08f);
                rt.anchorMax = new Vector2(0.39f, 0.54f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                if (mpPanel.TryGetComponent(out Image mImg))
                {
                    mImg.color = new Color(0.02f, 0.04f, 0.072f, 0.82f);
                }
            }

            RestylePlaylistButton(
                canvasRoot,
                "Btn_PlaySoloStory",
                "CAMPAIGN: BREACH DRILL",
                "6-SECTOR SOLO OPERATION  //  VALKYRIE-4",
                new Color(0.09f, 0.44f, 0.72f, 0.96f),
                new Color(0.20f, 0.86f, 1f, 1f));

            RestylePlaylistButton(
                canvasRoot,
                "Btn_PlayBotTdm",
                "4v4 TEAM DEATHMATCH",
                "ALPHA VS BRAVO  //  FIRST TO 40",
                new Color(0.08f, 0.24f, 0.40f, 0.95f),
                new Color(0.24f, 0.72f, 1f, 1f));

            RestylePlaylistButton(
                canvasRoot,
                "Btn_PlayBotDomination",
                "4v4 DOMINATION",
                "CAPTURE & HOLD 3 TACTICAL ZONES",
                new Color(0.08f, 0.20f, 0.34f, 0.95f),
                new Color(0.96f, 0.72f, 0.22f, 1f));

            RestylePlaylistButton(
                canvasRoot,
                "Btn_PlayBotFFA",
                "FREE-FOR-ALL",
                "LONE WOLF  //  EVERY OPERATOR FOR THEMSELVES",
                new Color(0.14f, 0.16f, 0.26f, 0.95f),
                new Color(0.95f, 0.34f, 0.38f, 1f));

            IsLobbyStyled = true;
        }

        private static void RestylePlaylistButton(
            Transform canvasRoot,
            string buttonName,
            string primaryLabel,
            string subDescription,
            Color baseColor,
            Color accentColor)
        {
            Button btn = FindButtonByName(canvasRoot, buttonName);
            if (btn == null)
            {
                return;
            }

            if (btn.TryGetComponent(out Image img))
            {
                img.color = baseColor;
                btn.targetGraphic = img;
                ApplyTacticalColorBlock(btn, baseColor);
            }

            Transform existingAccent = btn.transform.Find("LeftAccentBar");
            if (existingAccent == null)
            {
                CreateBar("LeftAccentBar", btn.transform, accentColor, new Vector2(0f, 0f), new Vector2(0.018f, 1f));
            }
            else if (existingAccent.TryGetComponent(out Image accImg))
            {
                accImg.color = accentColor;
            }

            Transform labelTr = btn.transform.Find("Label");
            if (labelTr != null && labelTr.TryGetComponent(out TMP_Text label))
            {
                label.text = $"{primaryLabel}\n<size=62%><color=#B8D4E8>{subDescription}</color></size>";
                label.fontSize = 20f;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Left;
                Stretch((RectTransform)labelTr, new Vector2(0.05f, 0.08f), new Vector2(0.96f, 0.92f));
            }
        }

        private static Button FindButtonByName(Transform root, string targetName)
        {
            if (root.name == targetName)
            {
                return root.GetComponent<Button>();
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Button found = FindButtonByName(root.GetChild(i), targetName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static void ApplyTacticalColorBlock(Button btn, Color baseColor)
        {
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.16f, 1.16f, 1.22f, 1f);
            cb.pressedColor = new Color(0.78f, 0.92f, 1f, 1f);
            cb.selectedColor = cb.highlightedColor;
            cb.disabledColor = new Color(0.45f, 0.48f, 0.52f, 0.65f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
        }

        private static Image CreateBar(string name, Transform parent, Color color, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform, min, max);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
