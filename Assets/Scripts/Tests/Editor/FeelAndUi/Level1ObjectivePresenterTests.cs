using System.Collections.Generic;
using FPS.Core.Story;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VanguardBreach.View.UI;

namespace FPS.Tests.FeelAndUi.Editor
{
    public sealed class Level1ObjectivePresenterTests
    {
        [Test]
        public void ContentTable_HasAllSixBlueprintSectors_WithUniqueNonEmptyFieldsAndResolvableProps()
        {
            Level1ContentTable table = Level1ContentTable.CreateDefault();
            try
            {
                IReadOnlyList<LevelSectorSpec> blueprintSectors = LevelOneLayoutBlueprint.GetSectors();
                Assert.That(table.Sectors.Count, Is.EqualTo(LevelOneLayoutBlueprint.SectorCount));
                Assert.That(table.Sectors.Count, Is.EqualTo(blueprintSectors.Count));

                var seenBeats = new HashSet<string>();
                for (int i = 0; i < blueprintSectors.Count; i++)
                {
                    LevelSectorSpec bp = blueprintSectors[i];
                    Level1ContentTable.SectorContent entry = table.Sectors[i];

                    Assert.That(entry.Id, Is.EqualTo(bp.CheckpointId), $"Sector {i} id mismatch");
                    Assert.That(entry.Title, Is.EqualTo(bp.DisplayName), $"Sector {i} title mismatch");
                    Assert.That(entry.Objective, Is.Not.Null.And.Not.Empty, $"Sector {entry.Id} objective empty");
                    Assert.That(entry.StoryBeat, Is.Not.Null.And.Not.Empty, $"Sector {entry.Id} story beat empty");
                    Assert.That(entry.EntryPrompt, Is.Not.Null.And.Not.Empty, $"Sector {entry.Id} entry prompt empty");
                    Assert.That(seenBeats.Add(entry.StoryBeat), Is.True, $"Duplicate story beat at sector {entry.Id}");
                    Assert.That(entry.Props, Is.Not.Null.And.Not.Empty, $"Sector {entry.Id} has no props");

                    for (int p = 0; p < entry.Props.Length; p++)
                    {
                        string path = entry.Props[p].PrefabResourcePath;
                        Assert.That(path, Is.Not.Null.And.Not.Empty, $"Sector {entry.Id} prop {p} path empty");
                        GameObject prefab = Resources.Load<GameObject>(path);
                        Assert.That(prefab, Is.Not.Null, $"Resources.Load failed for '{path}' in sector {entry.Id}");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(table);
            }
        }

        [Test]
        public void UpdateForSector_AllSixSectors_HaveNonEmptyObjectivesBeatsAndPrompts()
        {
            var go = new GameObject("ObjectivePresenterTest");
            try
            {
                var presenter = go.AddComponent<Level1ObjectivePresenter>();
                for (int sector = 1; sector <= Level1SectorHudController.TotalSectors; sector++)
                {
                    presenter.UpdateForSector(sector);
                    Assert.That(presenter.CurrentObjective, Is.Not.Null.And.Not.Empty, $"Sector {sector} objective empty");
                    Assert.That(presenter.CurrentStoryBeat, Is.Not.Null.And.Not.Empty, $"Sector {sector} story beat empty");
                    Assert.That(presenter.CurrentEntryPrompt, Is.Not.Null.And.Not.Empty, $"Sector {sector} entry prompt empty");
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ShowObstaclePrompt_UpdatesBoundHudController()
        {
            var go = new GameObject("ObjectivePresenterHudTest");
            var promptRoot = new GameObject("PromptRoot");
            var promptTextGo = new GameObject("PromptText");
            var sectorRoot = new GameObject("SectorRoot");
            var sectorHintGo = new GameObject("SectorHint");
            try
            {
                var hud = go.AddComponent<Level1SectorHudController>();
                var promptImg = promptRoot.AddComponent<Image>();
                var promptTxt = promptTextGo.AddComponent<TextMeshProUGUI>();
                var sectorProgTxt = sectorRoot.AddComponent<TextMeshProUGUI>();
                var sectorHintTxt = sectorHintGo.AddComponent<TextMeshProUGUI>();
                hud.Bind(promptRoot, promptImg, promptTxt, sectorRoot, sectorProgTxt, sectorHintTxt);

                Level1ObjectivePresenter presenter = hud.GetOrAddObjectivePresenter();
                presenter.UpdateForSector(1);
                Assert.That(hud.CurrentSector, Is.EqualTo(1));
                Assert.That(hud.ActiveRouteHint, Is.Not.Empty);
                Assert.That(hud.ActiveObjectiveBeat, Is.Not.Empty);

                presenter.ShowObstaclePrompt(LevelObstacleType.LadderClimb);
                Assert.That(hud.IsPromptVisible, Is.True);
                Assert.That(hud.ActivePromptText, Is.EqualTo(Level1SectorHudController.PromptClimbLadder));
                Assert.That(hud.IsHazardPromptActive, Is.False);

                presenter.ShowObstaclePrompt(LevelObstacleType.HazardZone);
                Assert.That(hud.IsPromptVisible, Is.True);
                Assert.That(hud.IsHazardPromptActive, Is.True);

                presenter.ShowObstaclePrompt(LevelObstacleType.JumpGap);
                Assert.That(hud.IsPromptVisible, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(promptRoot);
                Object.DestroyImmediate(promptTextGo);
                Object.DestroyImmediate(sectorRoot);
                Object.DestroyImmediate(sectorHintGo);
            }
        }
    }
}
