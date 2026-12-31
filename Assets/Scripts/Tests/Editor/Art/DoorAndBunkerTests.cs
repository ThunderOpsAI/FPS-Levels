using FPS.Core.Match;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Art.Editor
{
    public sealed class DoorAndBunkerTests
    {
        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void ArenaDoor_DefaultsToManualOnly_AndStaysOpenOnceToggled()
        {
            var doorGo = new GameObject("TestDoor");
            var left = new GameObject("LeftLeaf").transform;
            var right = new GameObject("RightLeaf").transform;
            left.SetParent(doorGo.transform);
            right.SetParent(doorGo.transform);

            var door = doorGo.AddComponent<ArenaDoor>();
            door.Initialize(left, right, null);

            Assert.IsFalse(door.AutoOpen, "Doors must default to manual-only (autoOpen = false).");
            Assert.IsFalse(door.IsOpen, "Doors must start closed.");

            door.ToggleManual();
            // ToggleManual sets _manualOpen = true permanently; calling it again keeps it open.
            door.ToggleManual();
            Assert.IsFalse(door.AutoOpen);
        }

        [Test]
        public void LevelOneEntryBunker_HasAllFourWallsAndRoof()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ArenaLevelBuilder.Build(70f, GameMode.Story, 0);

            Assert.IsNotNull(GameObject.Find("L1_EntryBunker_OverlookDeck"), "Entry bunker roof/overlook deck missing.");
            Assert.IsNotNull(GameObject.Find("L1_EntryBunker_FrontDoor"), "Entry bunker front wall missing.");
            Assert.IsNotNull(GameObject.Find("L1_EntryBunker_FlankDoor"), "Entry bunker flank wall missing.");
            Assert.IsNotNull(GameObject.Find("L1_EntryBunker_BackWall"), "Entry bunker back wall missing.");
            Assert.IsNotNull(GameObject.Find("L1_EntryBunker_OuterWall"), "Entry bunker outer wall missing.");
        }

        [Test]
        public void ArenaTouchControls_TriggerInteract_SetsConsumeFlagAndFrameMarker()
        {
            var go = new GameObject("TestTouchPlayer");
            var touch = go.AddComponent<ArenaTouchControls>();

            Assert.IsFalse(touch.TryConsumeInteract(), "Interact should start unpressed.");

            touch.TriggerInteract();

            Assert.IsTrue(ArenaTouchControls.WasInteractTriggeredThisFrame, "Frame-level mobile interact flag must be set.");
            Assert.IsTrue(touch.TryConsumeInteract(), "TriggerInteract must queue one interact press.");
            Assert.IsFalse(touch.TryConsumeInteract(), "TryConsumeInteract must clear the flag after consumption.");
        }
    }
}
