using System.Linq;
using FPS.Core.Match;
using VanguardBreach.View.Integration;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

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
        public void MainScene_BakedGeometryValid_HasDirectionalLight_AndSkipsProceduralSlabs()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity", OpenSceneMode.Single);

            Light[] directionalLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .Where(l => l != null && l.isActiveAndEnabled && l.type == LightType.Directional)
                .ToArray();
            Assert.GreaterOrEqual(directionalLights.Length, 1, "MainScene should have at least one active Directional Light.");

            GameObject baked = GameObject.Find("BakedArenaGeometry");
            Assert.IsNotNull(baked, "BakedArenaGeometry should exist in MainScene.");
            Assert.IsTrue(baked.activeInHierarchy, "BakedArenaGeometry should be active.");

            MeshRenderer[] renderers = baked.GetComponentsInChildren<MeshRenderer>(false);
            bool hasNonNullMaterial = renderers.Any(r => r != null && r.enabled && r.sharedMaterials.Any(m => m != null));
            Assert.IsTrue(hasNonNullMaterial, "BakedArenaGeometry should have at least one enabled MeshRenderer with a non-null material.");

            ArenaLevelBuilder.Build(0f, GameMode.Story, 0);

            GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            bool hasL1Slab = allObjects.Any(go => go != null && go.name.StartsWith("L1_") && !go.transform.IsChildOf(baked.transform));
            Assert.IsFalse(hasL1Slab, "No L1_* procedural slab should be spawned when BakedArenaGeometry is valid.");

            bool hasFloorColliderOrRenderer = (Physics.Raycast(new Vector3(0f, 5f, 0f), Vector3.down, out RaycastHit hit, 10f)
                    && hit.collider.gameObject.name == "L1_Floor")
                || Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                    .Any(r => r != null && r.enabled && r.gameObject.name == "L1_Floor");
            Assert.IsTrue(hasFloorColliderOrRenderer, "L1_Floor collider or renderer must exist after Build(GameMode.Story, 0).");
        }
    }
}
