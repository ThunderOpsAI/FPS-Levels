using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FPS.Tests.Integration
{
    public sealed class EnvironmentIntegrationSmokeTests
    {
        private static readonly string[] ModularEnvironmentPrefabs =
        {
            "Assets/Resources/Environment/env_wall_panel_4m.prefab",
            "Assets/Resources/Environment/env_pillar_structural.prefab",
            "Assets/Resources/Environment/env_catwalk_4m.prefab",
            "Assets/Resources/Environment/env_cover_barrier.prefab",
            "Assets/Resources/Environment/env_cargo_container.prefab"
        };

        [Test]
        public void ModularEnvironmentPrefabs_HaveRenderersUrpMaterialsAndColliders()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Assert.IsNotNull(urpLit, "The modular environment requires URP/Lit.");

            foreach (string path in ModularEnvironmentPrefabs)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing modular environment prefab: {path}");

                Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(includeInactive: true);
                Assert.IsNotEmpty(renderers, $"Prefab has no visible mesh: {path}");

                Collider[] colliders = prefab.GetComponentsInChildren<Collider>(includeInactive: true);
                Assert.IsNotEmpty(colliders, $"Prefab has no collision geometry: {path}");

                foreach (Renderer renderer in renderers)
                {
                    Assert.IsNotEmpty(renderer.sharedMaterials, $"Renderer has no materials: {path}");
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        Assert.IsNotNull(material, $"Renderer has a missing material: {path}");
                        Assert.AreSame(urpLit, material.shader, $"Expected URP/Lit on {path}");
                    }
                }
            }
        }
    }
}
