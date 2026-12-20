using FPS.Core.Story;
using UnityEngine;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// Bridges Level1ContentTable sector/obstacle data into Level1SectorHudController
    /// for objectives, story beats, entry prompts, and traversal route hints.
    /// </summary>
    public sealed class Level1ObjectivePresenter : MonoBehaviour
    {
        [SerializeField] private Level1SectorHudController _hudController;
        [SerializeField] private Level1ContentTable _contentTable;

        public string CurrentObjective { get; private set; } = string.Empty;
        public string CurrentStoryBeat { get; private set; } = string.Empty;
        public string CurrentEntryPrompt { get; private set; } = string.Empty;

        private Level1ContentTable Table => _contentTable != null
            ? _contentTable
            : (_contentTable = Level1ContentTable.CreateDefault());

        public void Bind(Level1SectorHudController hudController, Level1ContentTable contentTable = null)
        {
            _hudController = hudController;
            if (contentTable != null)
            {
                _contentTable = contentTable;
            }
        }

        public void UpdateForSector(int sectorIndex, string sectorDisplayName = null)
        {
            int clampedIndex = Mathf.Clamp(sectorIndex, 1, Level1SectorHudController.TotalSectors);
            Level1ContentTable.SectorContent entry = Table.GetSectorByIndex(clampedIndex);
            if (entry == null)
            {
                CurrentObjective = string.Empty;
                CurrentStoryBeat = string.Empty;
                CurrentEntryPrompt = string.Empty;
                return;
            }

            CurrentObjective = entry.Objective;
            CurrentStoryBeat = entry.StoryBeat;
            CurrentEntryPrompt = entry.EntryPrompt;

            if (_hudController != null)
            {
                _hudController.SetSectorProgress(
                    clampedIndex,
                    Level1SectorHudController.TotalSectors,
                    entry.EntryPrompt);
                _hudController.SetObjectiveAndBeat(entry.Objective, entry.StoryBeat);
            }
        }

        public void ShowObstaclePrompt(LevelObstacleType obstacleType)
        {
            if (_hudController == null)
            {
                return;
            }

            if (Table.TryGetObstaclePrompt(obstacleType, out string promptText, out bool isHazard))
            {
                _hudController.ShowTraversalPrompt(promptText, isHazard);
            }
            else
            {
                _hudController.HideTraversalPrompt();
            }
        }
    }
}
