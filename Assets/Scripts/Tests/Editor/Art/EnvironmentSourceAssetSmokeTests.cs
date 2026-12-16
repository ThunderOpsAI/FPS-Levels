using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace VanguardBreach.Tests.Editor.Art
{
    public sealed class EnvironmentSourceAssetSmokeTests
    {
        private static readonly string[] ModelPaths =
        {
            "Assets/Art/Environment/Models/env_wall_panel_4m.fbx",
            "Assets/Art/Environment/Models/env_pillar_structural.fbx",
            "Assets/Art/Environment/Models/env_catwalk_4m.fbx",
            "Assets/Art/Environment/Models/env_cover_barrier.fbx",
            "Assets/Art/Environment/Models/env_cargo_container.fbx"
        };

        [Test]
        public void ModularEnvironmentModels_AreImportedWithMeshGeometry()
        {
            foreach (string path in ModelPaths)
            {
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(model, $"Missing or unimported environment model: {path}");

                MeshFilter[] meshFilters = model.GetComponentsInChildren<MeshFilter>(includeInactive: true);
                Assert.IsNotEmpty(meshFilters, $"Environment model has no MeshFilters: {path}");

                int triangleCount = 0;
                foreach (MeshFilter meshFilter in meshFilters)
                {
                    Assert.IsNotNull(meshFilter.sharedMesh, $"Missing mesh in {path}");
                    triangleCount += meshFilter.sharedMesh.triangles.Length / 3;
                }

                Assert.Greater(triangleCount, 0, $"Environment model has no triangles: {path}");
            }
        }
    }
}
