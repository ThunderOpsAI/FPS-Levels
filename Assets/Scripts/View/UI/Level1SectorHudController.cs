using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// Controls Level 1 multi-checkpoint (6-sector) progress readout and context-sensitive
    /// traversal prompt banners without obstructing the center combat crosshair.
    /// </summary>
    public sealed class Level1SectorHudController : MonoBehaviour
    {
        public const int TotalSectors = 6;
        public const string PromptClimbLadder = "[F] CLIMB LADDER";
        public const string PromptMantle = "[SPACE] MANTLE";
        public const string PromptVault = "[SPACE] VAULT";
        public const string PromptHazardZone = "HAZARD ZONE";

        private static readonly Color NormalPromptBgColor = new Color(0.06f, 0.11f, 0.17f, 0.82f);
        private static readonly Color NormalPromptTextColor = new Color(0.75f, 0.96f, 1.00f, 1.00f);
        private static readonly Color HazardPromptBgColor = new Color(0.32f, 0.06f, 0.06f, 0.88f);
        private static readonly Color HazardPromptTextColor = new Color(1.00f, 0.72f, 0.25f, 1.00f);

        private GameObject _promptRoot;
        private Image _promptBackground;
        private Button _promptButton;
        private TMP_Text _promptText;

        private GameObject _sectorRoot;
        private TMP_Text _sectorProgressText;
        private TMP_Text _sectorHintText;
        private TMP_Text _objectiveBeatText;

        public event Action OnPromptTapped;

        public int CurrentSector { get; private set; } = 1;
        public int SectorCount { get; private set; } = TotalSectors;
        public string ActiveRouteHint { get; private set; } = string.Empty;
        public string ActiveObjectiveBeat { get; private set; } = string.Empty;
        public string ActivePromptText { get; private set; } = string.Empty;
        public bool IsPromptVisible => _promptRoot != null && _promptRoot.activeSelf;
        public bool IsHazardPromptActive { get; private set; }

        public Level1ObjectivePresenter GetOrAddObjectivePresenter()
        {
            var presenter = GetComponent<Level1ObjectivePresenter>();
            if (presenter == null)
            {
                presenter = gameObject.AddComponent<Level1ObjectivePresenter>();
            }
            presenter.Bind(this);
            return presenter;
        }

        public void Bind(
            GameObject promptRoot,
            Image promptBackground,
            TMP_Text promptText,
            GameObject sectorRoot,
            TMP_Text sectorProgressText,
            TMP_Text sectorHintText,
            TMP_Text objectiveBeatText = null)
        {
            if (_promptButton != null)
            {
                _promptButton.onClick.RemoveListener(HandlePromptButtonClicked);
            }

            _promptRoot = promptRoot;
            _promptBackground = promptBackground;
            _promptText = promptText;
            _sectorRoot = sectorRoot;
            _sectorProgressText = sectorProgressText;
            _sectorHintText = sectorHintText;
            _objectiveBeatText = objectiveBeatText;

            if (_promptRoot != null)
            {
                _promptButton = _promptRoot.GetComponent<Button>();
                if (_promptButton == null)
                {
                    _promptButton = _promptRoot.AddComponent<Button>();
                    _promptButton.transition = Selectable.Transition.ColorTint;
                }
                if (_promptBackground != null)
                {
                    _promptButton.targetGraphic = _promptBackground;
                }
                _promptButton.onClick.AddListener(HandlePromptButtonClicked);
            }

            HideTraversalPrompt();
            SetSectorProgress(1, TotalSectors, "CLEAR BREACH ENTRY");
        }

        private void OnDestroy()
        {
            if (_promptButton != null)
            {
                _promptButton.onClick.RemoveListener(HandlePromptButtonClicked);
            }
        }

        private void HandlePromptButtonClicked()
        {
            if (!IsHazardPromptActive)
            {
                OnPromptTapped?.Invoke();
            }
        }

        public void TriggerPromptTapForTest()
        {
            HandlePromptButtonClicked();
        }

        public void SetObjectiveAndBeat(string objective, string storyBeat)
        {
            string obj = string.IsNullOrWhiteSpace(objective) ? string.Empty : objective.Trim();
            string beat = string.IsNullOrWhiteSpace(storyBeat) ? string.Empty : storyBeat.Trim();
            ActiveObjectiveBeat = string.IsNullOrEmpty(beat) ? obj : $"{obj} — {beat}";

            if (_objectiveBeatText != null)
            {
                _objectiveBeatText.text = ActiveObjectiveBeat;
            }
        }

        public void SetSectorHudVisible(bool visible)
        {
            if (_sectorRoot != null)
            {
                _sectorRoot.SetActive(visible);
            }
        }

        public void SetSectorProgress(int currentSector, int totalSectors = TotalSectors, string routeHint = "")
        {
            int safeTotal = Mathf.Max(1, totalSectors);
            int safeCurrent = Mathf.Clamp(currentSector, 1, safeTotal);

            CurrentSector = safeCurrent;
            SectorCount = safeTotal;
            ActiveRouteHint = string.IsNullOrWhiteSpace(routeHint) ? "ADVANCE TO NEXT CHECKPOINT" : routeHint.Trim();

            if (_sectorProgressText != null)
            {
                _sectorProgressText.text = $"SECTOR {safeCurrent}/{safeTotal}";
            }

            if (_sectorHintText != null)
            {
                _sectorHintText.text = ActiveRouteHint;
            }
        }

        public void ShowTraversalPrompt(string promptText, bool isHazardWarning = false)
        {
            if (string.IsNullOrWhiteSpace(promptText))
            {
                HideTraversalPrompt();
                return;
            }

            ActivePromptText = promptText.Trim();
            IsHazardPromptActive = isHazardWarning;

            if (_promptText != null)
            {
                _promptText.text = ActivePromptText;
                _promptText.color = isHazardWarning ? HazardPromptTextColor : NormalPromptTextColor;
            }

            if (_promptBackground != null)
            {
                _promptBackground.color = isHazardWarning ? HazardPromptBgColor : NormalPromptBgColor;
                _promptBackground.raycastTarget = !isHazardWarning;
            }

            if (_promptButton != null)
            {
                _promptButton.interactable = !isHazardWarning;
            }

            if (_promptRoot != null)
            {
                _promptRoot.SetActive(true);
            }
        }

        public void HideTraversalPrompt()
        {
            ActivePromptText = string.Empty;
            IsHazardPromptActive = false;

            if (_promptBackground != null)
            {
                _promptBackground.raycastTarget = false;
            }

            if (_promptButton != null)
            {
                _promptButton.interactable = false;
            }

            if (_promptRoot != null)
            {
                _promptRoot.SetActive(false);
            }
        }
    }
}
