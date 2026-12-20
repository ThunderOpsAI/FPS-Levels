using System.Collections.Generic;
using FPS.Core.Story;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanguardBreach.View.Integration;

namespace FPS.Tests.Integration.Editor
{
    public sealed class Level1SectorDressingTests
    {
        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void EnvironmentPrefabs_AllFiveImportWithValidMeshesAndMaterials()
        {
            string[] paths =
            {
                "Environment/env_cargo_container",
                "Environment/env_catwalk_4m",
                "Environment/env_cover_barrier",
                "Environment/env_pillar_structural",
                "Environment/env_wall_panel_4m"
            };

            for (int i = 0; i < paths.Length; i++)
            {
                GameObject prefab = Resources.Load<GameObject>(paths[i]);
                Assert.That(prefab, Is.Not.Null, $"Missing prefab at Resources/{paths[i]}");
                bool valid = Level1SectorDressingBuilder.IsRenderablePrefab(prefab, out int tris);
                Assert.That(valid, Is.True, $"Prefab '{paths[i]}' failed mesh/material validation");
                Debug.Log($"[EnvPrefabCheck] {paths[i]}: valid={valid}, triangles={tris}");
            }
        }

        [Test]
        public void BuildAllSectors_PlacesPropsInsideSectorBounds_WithNoActiveColliders()
        {
            var root = new GameObject("TestDressingRoot").transform;
            Material mat = Resources.Load<Material>("Environment/M_ArenaModular");
            Level1SectorDressingBuilder.DressingBuildResult result =
                Level1SectorDressingBuilder.BuildAllSectors(root, mat);

            IReadOnlyList<LevelSectorSpec> sectors = LevelOneLayoutBlueprint.GetSectors();
            Assert.That(result.SectorMetrics.Count, Is.EqualTo(sectors.Count));

            for (int i = 0; i < result.SectorMetrics.Count; i++)
            {
                Level1SectorDressingBuilder.SectorMetrics m = result.SectorMetrics[i];
                Assert.That(m.PropCount, Is.GreaterThan(0), $"Sector {m.SectorId} has 0 props");
                Assert.That(m.FallbackCount, Is.EqualTo(0), $"Sector {m.SectorId} used primitive fallback");
                Debug.Log($"[DressingMetrics] {m.SectorId}: props={m.PropCount}, drawCalls={m.DrawCalls}, tris={m.Triangles}, fallbacks={m.FallbackCount}");
            }

            var sectorById = new Dictionary<string, LevelSectorSpec>();
            for (int i = 0; i < sectors.Count; i++)
            {
                sectorById[sectors[i].CheckpointId] = sectors[i];
            }

            for (int i = 0; i < result.PlacedProps.Count; i++)
            {
                Level1SectorDressingBuilder.PlacedProp prop = result.PlacedProps[i];
                LevelSectorSpec s = sectorById[prop.SectorId];
                Assert.That(Mathf.Abs(prop.WorldPosition.x - s.Center.X), Is.LessThanOrEqualTo(s.HalfExtents.X));
                Assert.That(Mathf.Abs(prop.WorldPosition.y - s.Center.Y), Is.LessThanOrEqualTo(s.HalfExtents.Y));
                Assert.That(Mathf.Abs(prop.WorldPosition.z - s.Center.Z), Is.LessThanOrEqualTo(s.HalfExtents.Z));
                Debug.Log($"[DressingProp] {prop.SectorId} | {prop.RoleLabel} | {prop.ResourcePath} | ({prop.WorldPosition.x:F1}, {prop.WorldPosition.y:F1}, {prop.WorldPosition.z:F1}) | tris={prop.Triangles} | fallback={prop.UsedFallback}");
            }

            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Assert.That(colliders[i].enabled, Is.False, $"Dressing collider '{colliders[i].name}' should be disabled");
            }
        }
    }
}
