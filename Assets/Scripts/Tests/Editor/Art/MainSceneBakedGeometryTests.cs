using System.Linq;
using FPS.Core.Match;
using VanguardBreach.View.Integration;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FPS.Tests.Art.Editor
{
    public class MainSceneBakedGeometryTests
    {
        [TearDown]
        public void TearDown()
        {
            // Do not leak MainScene (baked geometry) into other EditMode tests.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void MainScene_IncompleteBakedGeometry_BuildsFourCollidablePerimeterWalls()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity", OpenSceneMode.Single);

            GameObject baked = SceneManager.GetActiveScene()
                .GetRootGameObjects()
                .FirstOrDefault(go => go != null && go.name == "BakedArenaGeometry");
            Assert.IsNotNull(baked, "BakedArenaGeometry should exist in MainScene.");
            if (!baked.activeSelf)
            {
                baked.SetActive(true);
            }
            Assert.IsTrue(baked.activeInHierarchy, "BakedArenaGeometry should be active.");

            Light[] directionalLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .Where(l => l != null && l.isActiveAndEnabled && l.type == LightType.Directional)
                .ToArray();
            Assert.GreaterOrEqual(directionalLights.Length, 1, "MainScene should have at least one active Directional Light.");

            MeshRenderer[] renderers = baked.GetComponentsInChildren<MeshRenderer>(false);
            bool hasNonNullMaterial = renderers.Any(r => r != null && r.enabled && r.sharedMaterials.Any(m => m != null));
            Assert.IsTrue(hasNonNullMaterial, "BakedArenaGeometry should have at least one enabled MeshRenderer with a non-null material.");

            ArenaLevelBuilder.Build(0f, GameMode.Story, 0);
            Assert.IsFalse(baked.activeInHierarchy, "The incomplete baked kit must be disabled before procedural fallback.");
            Physics.SyncTransforms();

            Vector3 origin = new Vector3(0f, 4f, 0f);
            Vector3[] directions = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            string[] wallNames = { "L1_Wall_East", "L1_Wall_West", "L1_Wall_North", "L1_Wall_South" };
            for (int i = 0; i < directions.Length; i++)
            {
                bool foundBoundary = Physics.RaycastAll(origin, directions[i], 74f)
                    .Any(hit => hit.collider != null && hit.collider.gameObject.name == wallNames[i] && hit.distance <= 72f);
                Assert.IsTrue(foundBoundary,
                    $"The {wallNames[i]} collider must stop a centre ray within the 72m arena half-size.");
            }

            Assert.IsNotNull(GameObject.Find("L1_Floor"), "The procedural floor must be present when the baked kit is incomplete.");

            string[] expectedDoors =
            {
                "L1_EntryBunker_FrontDoor",
                "L1_EntryBunker_FlankDoor",
                "L1_CargoYard_BlastDoor",
                "L1_ExtractBunker_FrontDoor",
                "L1_ExtractBunker_FlankDoor"
            };
            foreach (string doorName in expectedDoors)
            {
                ArenaDoor door = Object.FindObjectsByType<ArenaDoor>(FindObjectsSortMode.None)
                    .FirstOrDefault(candidate => candidate != null && candidate.gameObject.name == doorName);
                Assert.IsNotNull(door, $"Playable Level 1 must contain the {doorName} interaction.");

                Transform leftLeaf = door.transform.Find("LeftLeaf");
                Transform rightLeaf = door.transform.Find("RightLeaf");
                Assert.IsNotNull(leftLeaf != null ? leftLeaf.GetComponent<Collider>() : null,
                    $"{doorName} needs a collidable left door leaf.");
                Assert.IsNotNull(rightLeaf != null ? rightLeaf.GetComponent<Collider>() : null,
                    $"{doorName} needs a collidable right door leaf.");
                Assert.IsNotNull(leftLeaf != null ? leftLeaf.GetComponent<Renderer>() : null,
                    $"{doorName} needs a visible left door leaf.");
                Assert.IsNotNull(rightLeaf != null ? rightLeaf.GetComponent<Renderer>() : null,
                    $"{doorName} needs a visible right door leaf.");
            }
        }
    }
}
