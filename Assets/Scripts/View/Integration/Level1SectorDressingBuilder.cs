using System.Collections.Generic;
using FPS.Core.Story;
using UnityEngine;
using VanguardBreach.View.UI;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Spawns non-colliding sector dressing props from Level1ContentTable within
    /// LevelOneLayoutBlueprint sector bounds, sharing materials for mobile batching.
    /// </summary>
    public static class Level1SectorDressingBuilder
    {
        public readonly struct SectorMetrics
        {
            public string SectorId { get; }
            public int PropCount { get; }
            public int DrawCalls { get; }
            public int Triangles { get; }
            public int FallbackCount { get; }

            public SectorMetrics(string sectorId, int propCount, int drawCalls, int triangles, int fallbackCount)
            {
                SectorId = sectorId;
                PropCount = propCount;
                DrawCalls = drawCalls;
                Triangles = triangles;
                FallbackCount = fallbackCount;
            }
        }

        public readonly struct PlacedProp
        {
            public string SectorId { get; }
            public string RoleLabel { get; }
            public string ResourcePath { get; }
            public Vector3 WorldPosition { get; }
            public int Triangles { get; }
            public bool UsedFallback { get; }

            public PlacedProp(
                string sectorId,
                string roleLabel,
                string resourcePath,
                Vector3 worldPosition,
                int triangles,
                bool usedFallback)
            {
                SectorId = sectorId;
                RoleLabel = roleLabel;
                ResourcePath = resourcePath;
                WorldPosition = worldPosition;
                Triangles = triangles;
                UsedFallback = usedFallback;
            }
        }

        public sealed class DressingBuildResult
        {
            public readonly List<SectorMetrics> SectorMetrics = new List<SectorMetrics>();
            public readonly List<PlacedProp> PlacedProps = new List<PlacedProp>();
        }

        public static DressingBuildResult BuildAllSectors(
            Transform root,
            Material sharedModularMat,
            Level1ContentTable tableOverride = null)
        {
            var result = new DressingBuildResult();
            if (root == null)
            {
                return result;
            }

            Level1ContentTable table = tableOverride != null
                ? tableOverride
                : Level1ContentTable.CreateDefault();
            bool ownsTable = tableOverride == null;

            try
            {
                var dressingRoot = new GameObject("L1_SectorDressing").transform;
                dressingRoot.SetParent(root, false);

                IReadOnlyList<LevelSectorSpec> sectors = LevelOneLayoutBlueprint.GetSectors();
                for (int i = 0; i < sectors.Count; i++)
                {
                    LevelSectorSpec bpSector = sectors[i];
                    Level1ContentTable.SectorContent content = table.GetSectorById(bpSector.CheckpointId);
                    if (content == null || content.Props == null)
                    {
                        result.SectorMetrics.Add(new SectorMetrics(bpSector.CheckpointId, 0, 0, 0, 0));
                        continue;
                    }

                    var sectorGroup = new GameObject($"Dressing_{bpSector.CheckpointId}").transform;
                    sectorGroup.SetParent(dressingRoot, false);

                    int sectorTris = 0;
                    int sectorDrawCalls = 0;
                    int fallbackCount = 0;

                    for (int p = 0; p < content.Props.Length; p++)
                    {
                        Level1ContentTable.PropPlacementSpec spec = content.Props[p];
                        Vector3 worldPos = ComputePositionInBounds(bpSector, spec.NormalizedBoundsOffset);
                        bool usedFallback;
                        int tris;

                        GameObject instance = InstantiateValidatedProp(
                            spec,
                            worldPos,
                            sharedModularMat,
                            out usedFallback,
                            out tris);

                        instance.name = $"L1_Prop_{bpSector.CheckpointId}_{spec.RoleLabel}";
                        instance.transform.SetParent(sectorGroup, true);

                        if (string.Equals(spec.PrefabResourcePath, "Enemies/enm_sentry_turret", System.StringComparison.Ordinal))
                        {
                            DisableAllColliders(instance);
                            var turret = instance.AddComponent<Level1SentryTurretActor>();
                            turret.Initialize();
                        }
                        else if (string.Equals(spec.PrefabResourcePath, "Equipment/pickup_ablative_plate", System.StringComparison.Ordinal))
                        {
                            DisableAllColliders(instance);
                            var pickup = instance.AddComponent<Level1ArmorPickupActor>();
                            pickup.Initialize();
                        }
                        else
                        {
                            DisableAllColliders(instance);
                        }

                        sectorTris += tris;
                        sectorDrawCalls += 1;
                        if (usedFallback)
                        {
                            fallbackCount++;
                        }

                        result.PlacedProps.Add(new PlacedProp(
                            bpSector.CheckpointId,
                            spec.RoleLabel,
                            spec.PrefabResourcePath,
                            worldPos,
                            tris,
                            usedFallback));
                    }

                    result.SectorMetrics.Add(new SectorMetrics(
                        bpSector.CheckpointId,
                        content.Props.Length,
                        sectorDrawCalls,
                        sectorTris,
                        fallbackCount));
                }
            }
            finally
            {
                if (ownsTable && table != null)
                {
                    Object.DestroyImmediate(table);
                }
            }

            return result;
        }

        public static Vector3 ComputePositionInBounds(
            in LevelSectorSpec sector,
            Vector3 normalizedOffset)
        {
            float clampedX = Mathf.Clamp(normalizedOffset.x, -0.85f, 0.85f);
            float clampedY = Mathf.Clamp(normalizedOffset.y, -0.85f, 0.85f);
            float clampedZ = Mathf.Clamp(normalizedOffset.z, -0.85f, 0.85f);

            return new Vector3(
                sector.Center.X + clampedX * sector.HalfExtents.X,
                sector.Center.Y + clampedY * sector.HalfExtents.Y,
                sector.Center.Z + clampedZ * sector.HalfExtents.Z);
        }

        private static GameObject InstantiateValidatedProp(
            in Level1ContentTable.PropPlacementSpec spec,
            Vector3 worldPos,
            Material sharedModularMat,
            out bool usedFallback,
            out int triangles)
        {
            GameObject prefab = string.IsNullOrEmpty(spec.PrefabResourcePath)
                ? null
                : Resources.Load<GameObject>(spec.PrefabResourcePath);

            if (IsRenderablePrefab(prefab, out int meshTriangles))
            {
                GameObject go = Object.Instantiate(prefab, worldPos, Quaternion.Euler(spec.EulerRotation));
                go.transform.localScale = spec.UniformScale == Vector3.zero ? Vector3.one : spec.UniformScale;
                if (sharedModularMat != null)
                {
                    MeshRenderer[] renderers = go.GetComponentsInChildren<MeshRenderer>(true);
                    for (int i = 0; i < renderers.Length; i++)
                    {
                        if (renderers[i].sharedMaterial == null ||
                            renderers[i].sharedMaterial.shader == null ||
                            renderers[i].sharedMaterial.shader.name == "Hidden/InternalErrorShader")
                        {
                            renderers[i].sharedMaterial = sharedModularMat;
                        }
                    }
                }
                usedFallback = false;
                triangles = meshTriangles;
                return go;
            }

            GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fallback.transform.SetPositionAndRotation(worldPos, Quaternion.Euler(spec.EulerRotation));
            fallback.transform.localScale = new Vector3(1.8f, 1.2f, 0.9f);
            if (sharedModularMat != null && fallback.TryGetComponent(out Renderer r))
            {
                r.sharedMaterial = sharedModularMat;
            }

            usedFallback = true;
            triangles = 12;
            return fallback;
        }

        public static bool IsRenderablePrefab(GameObject prefab, out int triangles)
        {
            triangles = 0;
            if (prefab == null)
            {
                return false;
            }

            MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            MeshRenderer[] renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            if (filters.Length == 0 || renderers.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < filters.Length; i++)
            {
                Mesh mesh = filters[i].sharedMesh;
                if (mesh == null || mesh.vertexCount == 0)
                {
                    return false;
                }
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    triangles += (int)(mesh.GetIndexCount(s) / 3);
                }
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                Material mat = renderers[i].sharedMaterial;
                if (mat == null || mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader")
                {
                    return false;
                }
            }

            return triangles > 0;
        }

        private static void DisableAllColliders(GameObject root)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }
        }
    }
}
