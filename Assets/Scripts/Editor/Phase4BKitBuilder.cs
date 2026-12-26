using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using VanguardBreach.View.Integration;

namespace VanguardBreach.Editor
{
    /// <summary>
    /// Deterministic Phase 4B modular kit builder for Relay Array, Substation Core,
    /// and Citadel Command Nexus. Generates SRP-Batcher URP Lit mesh assets under
    /// Assets/Art/Maps/, prefabs under Assets/Prefabs/Maps/{RelayArray,Substation,Citadel}/
    /// with LODGroups on every prefab over 500 tris, and merges all 20 new prefabIds into
    /// Assets/Data/Maps/MapKitCatalog.asset while preserving all 37 existing entries.
    /// </summary>
    public static class Phase4BKitBuilder
    {
        public const string RelayMeshesDir = "Assets/Art/Maps/RelayArray/Meshes";
        public const string SubstationMeshesDir = "Assets/Art/Maps/Substation/Meshes";
        public const string CitadelMeshesDir = "Assets/Art/Maps/Citadel/Meshes";
        public const string MaterialsDir = "Assets/Art/Maps/Materials";

        public const string RelayPrefabsDir = "Assets/Prefabs/Maps/RelayArray";
        public const string SubstationPrefabsDir = "Assets/Prefabs/Maps/Substation";
        public const string CitadelPrefabsDir = "Assets/Prefabs/Maps/Citadel";

        private const string ExistingEnvMaterialsDir = "Assets/Art/Environment/Materials";

        public static readonly string[] RelayPrefabIds =
        {
            "relay_cliff_slab_8m",
            "relay_catwalk_4m",
            "relay_solar_canopy_8m",
            "relay_server_rack",
            "relay_dish_48m",
            "relay_watch_tower",
            "relay_cable_car"
        };

        public static readonly string[] SubstationPrefabIds =
        {
            "sub_pipe_run_8m",
            "sub_switchgear_cabinet",
            "sub_grating_4m",
            "sub_insulator_stack",
            "sub_reactor_column",
            "sub_turbine_unit",
            "sub_bridge_crane"
        };

        public static readonly string[] CitadelPrefabIds =
        {
            "cit_colonnade_8m",
            "cit_grand_stairs_8m",
            "cit_command_console",
            "cit_blast_shutter_8m",
            "cit_spire",
            "cit_holo_pavilion"
        };

        private sealed class Phase4BMats
        {
            public Material Concrete;
            public Material DarkMetal;
            public Material Titanium;
            public Material Glass;
            public Material AccentCyan;
            public Material HazardAmber;
            public Material PaleStone;
        }

        private sealed class MeshBuilder
        {
            private readonly List<Vector3> _verts = new List<Vector3>();
            private readonly List<Vector3> _norms = new List<Vector3>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<int>[] _subTris;

            public MeshBuilder(int subMeshCount)
            {
                _subTris = new List<int>[subMeshCount];
                for (int i = 0; i < subMeshCount; i++) _subTris[i] = new List<int>();
            }

            public void AddBox(Vector3 center, Vector3 size, int subMesh = 0, float uvScale = 0.25f)
            {
                Vector3 h = size * 0.5f;
                Vector3[] p =
                {
                    center + new Vector3(-h.x, -h.y, -h.z),
                    center + new Vector3( h.x, -h.y, -h.z),
                    center + new Vector3( h.x,  h.y, -h.z),
                    center + new Vector3(-h.x,  h.y, -h.z),
                    center + new Vector3(-h.x, -h.y,  h.z),
                    center + new Vector3( h.x, -h.y,  h.z),
                    center + new Vector3( h.x,  h.y,  h.z),
                    center + new Vector3(-h.x,  h.y,  h.z)
                };

                AddQuad(p[4], p[5], p[6], p[7], Vector3.forward, size.x * uvScale, size.y * uvScale, subMesh);
                AddQuad(p[1], p[0], p[3], p[2], Vector3.back, size.x * uvScale, size.y * uvScale, subMesh);
                AddQuad(p[5], p[1], p[2], p[6], Vector3.right, size.z * uvScale, size.y * uvScale, subMesh);
                AddQuad(p[0], p[4], p[7], p[3], Vector3.left, size.z * uvScale, size.y * uvScale, subMesh);
                AddQuad(p[7], p[6], p[2], p[3], Vector3.up, size.x * uvScale, size.z * uvScale, subMesh);
                AddQuad(p[0], p[1], p[5], p[4], Vector3.down, size.x * uvScale, size.z * uvScale, subMesh);
            }

            public void AddBeveledBox(Vector3 center, Vector3 size, float bevel, int subMesh = 0, float uvScale = 0.25f)
            {
                float b = Mathf.Clamp(bevel, 0.02f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.28f);
                AddBox(center, new Vector3(size.x - b * 2f, size.y, size.z - b * 2f), subMesh, uvScale);
                AddBox(center, new Vector3(size.x, size.y - b * 2f, size.z - b * 2f), subMesh, uvScale);
                AddBox(center, new Vector3(size.x - b * 2f, size.y - b * 2f, size.z), subMesh, uvScale);
            }

            public void AddCylinder(Vector3 baseCenter, float radiusBottom, float radiusTop, float height, int segments, int subMesh = 0, bool capEnds = true)
            {
                int seg = Mathf.Max(6, segments);
                for (int i = 0; i < seg; i++)
                {
                    float a0 = (i / (float)seg) * Mathf.PI * 2f;
                    float a1 = ((i + 1) / (float)seg) * Mathf.PI * 2f;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                    Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));

                    Vector3 v0 = baseCenter + d0 * radiusBottom;
                    Vector3 v1 = baseCenter + d1 * radiusBottom;
                    Vector3 v2 = baseCenter + Vector3.up * height + d1 * radiusTop;
                    Vector3 v3 = baseCenter + Vector3.up * height + d0 * radiusTop;

                    AddQuad(v0, v1, v2, v3, ((d0 + d1) * 0.5f).normalized, 1f / seg, height * 0.5f, subMesh);
                    if (capEnds)
                    {
                        AddTri(baseCenter + Vector3.up * height, v3, v2, Vector3.up, subMesh);
                        AddTri(baseCenter, v1, v0, Vector3.down, subMesh);
                    }
                }
            }

            public void AddDishBowl(Vector3 center, float radius, float depth, int radialSegs, int rings, int subMesh = 0)
            {
                int seg = Mathf.Max(8, radialSegs);
                int rCount = Mathf.Max(2, rings);
                for (int r = 0; r < rCount; r++)
                {
                    float t0 = r / (float)rCount;
                    float t1 = (r + 1) / (float)rCount;
                    float rad0 = t0 * radius;
                    float rad1 = t1 * radius;
                    float y0 = t0 * t0 * depth;
                    float y1 = t1 * t1 * depth;
                    for (int i = 0; i < seg; i++)
                    {
                        float a0 = (i / (float)seg) * Mathf.PI * 2f;
                        float a1 = ((i + 1) / (float)seg) * Mathf.PI * 2f;
                        Vector3 p00 = center + new Vector3(Mathf.Cos(a0) * rad0, y0, Mathf.Sin(a0) * rad0);
                        Vector3 p10 = center + new Vector3(Mathf.Cos(a1) * rad0, y0, Mathf.Sin(a1) * rad0);
                        Vector3 p11 = center + new Vector3(Mathf.Cos(a1) * rad1, y1, Mathf.Sin(a1) * rad1);
                        Vector3 p01 = center + new Vector3(Mathf.Cos(a0) * rad1, y1, Mathf.Sin(a0) * rad1);
                        AddQuadAutoNormal(p00, p01, p11, p10, 0.25f, 0.25f, subMesh);
                        AddQuadAutoNormal(p00 - Vector3.up * 0.35f, p10 - Vector3.up * 0.35f, p11 - Vector3.up * 0.35f, p01 - Vector3.up * 0.35f, 0.25f, 0.25f, subMesh);
                    }
                }
            }

            public void AddArch(Vector3 center, float innerR, float outerR, float depth, int segments, int subMesh = 0)
            {
                int seg = Mathf.Max(6, segments);
                for (int i = 0; i < seg; i++)
                {
                    float a0 = (i / (float)seg) * Mathf.PI;
                    float a1 = ((i + 1) / (float)seg) * Mathf.PI;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                    Vector3 d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                    Vector3 f = Vector3.forward * (depth * 0.5f);

                    AddQuadAutoNormal(center + d0 * innerR - f, center + d1 * innerR - f, center + d1 * outerR - f, center + d0 * outerR - f, 0.25f, 0.25f, subMesh);
                    AddQuadAutoNormal(center + d1 * innerR + f, center + d0 * innerR + f, center + d0 * outerR + f, center + d1 * outerR + f, 0.25f, 0.25f, subMesh);
                    AddQuadAutoNormal(center + d0 * outerR - f, center + d1 * outerR - f, center + d1 * outerR + f, center + d0 * outerR + f, 0.25f, 0.25f, subMesh);
                    AddQuadAutoNormal(center + d1 * innerR - f, center + d0 * innerR - f, center + d0 * innerR + f, center + d1 * innerR + f, 0.25f, 0.25f, subMesh);
                }
            }

            private void AddQuadAutoNormal(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float uMax, float vMax, int subMesh)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (n.sqrMagnitude < 0.0001f) n = Vector3.up;
                AddQuad(a, b, c, d, n, uMax, vMax, subMesh);
            }

            private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float uMax, float vMax, int subMesh)
            {
                int i = _verts.Count;
                _verts.Add(a); _verts.Add(b); _verts.Add(c); _verts.Add(d);
                _norms.Add(normal); _norms.Add(normal); _norms.Add(normal); _norms.Add(normal);
                _uvs.Add(new Vector2(0f, 0f));
                _uvs.Add(new Vector2(uMax, 0f));
                _uvs.Add(new Vector2(uMax, vMax));
                _uvs.Add(new Vector2(0f, vMax));
                List<int> tris = _subTris[subMesh];
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
                tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
            }

            private void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, int subMesh)
            {
                int i = _verts.Count;
                _verts.Add(a); _verts.Add(b); _verts.Add(c);
                _norms.Add(normal); _norms.Add(normal); _norms.Add(normal);
                _uvs.Add(new Vector2(0.5f, 0.5f));
                _uvs.Add(new Vector2(1f, 0f));
                _uvs.Add(new Vector2(0f, 0f));
                List<int> tris = _subTris[subMesh];
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            }

            public Mesh ToMesh(string meshName)
            {
                var mesh = new Mesh { name = meshName };
                mesh.SetVertices(_verts);
                mesh.SetNormals(_norms);
                mesh.SetUVs(0, _uvs);
                mesh.subMeshCount = _subTris.Length;
                for (int i = 0; i < _subTris.Length; i++) mesh.SetTriangles(_subTris[i], i);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        [MenuItem("Tools/Vanguard/Maps/Build Phase 4B Art Kits")]
        public static MapKitCatalog BuildAllPhase4BKits()
        {
            EnsureFolder(RelayMeshesDir);
            EnsureFolder(SubstationMeshesDir);
            EnsureFolder(CitadelMeshesDir);
            EnsureFolder(MaterialsDir);
            EnsureFolder(RelayPrefabsDir);
            EnsureFolder(SubstationPrefabsDir);
            EnsureFolder(CitadelPrefabsDir);

            // Guarantee Phase 4A entries exist first.
            MapKitCatalog catalog = AssetDatabase.LoadAssetAtPath<MapKitCatalog>(CityCentreKitBuilder.KitCatalogPath);
            if (catalog == null || catalog.Entries.Count < 37)
            {
                catalog = CityCentreKitBuilder.BuildAllKitsAndCatalog();
            }

            Phase4BMats mats = LoadOrCreateSharedMaterials();
            var newEntries = new Dictionary<string, GameObject>(StringComparer.Ordinal);

            // 1. Relay Array Kit + Heroes
            newEntries["relay_cliff_slab_8m"] = BuildRelayCliffSlab(mats);
            newEntries["relay_catwalk_4m"] = BuildRelayCatwalk(mats);
            newEntries["relay_solar_canopy_8m"] = BuildRelaySolarCanopy(mats);
            newEntries["relay_server_rack"] = BuildRelayServerRack(mats);
            newEntries["relay_dish_48m"] = BuildRelayDish48mHero(mats);
            newEntries["relay_watch_tower"] = BuildRelayWatchTowerHero(mats);
            newEntries["relay_cable_car"] = BuildRelayCableCarHero(mats);

            // 2. Substation Core Kit + Heroes
            newEntries["sub_pipe_run_8m"] = BuildSubPipeRun(mats);
            newEntries["sub_switchgear_cabinet"] = BuildSubSwitchgear(mats);
            newEntries["sub_grating_4m"] = BuildSubGrating(mats);
            newEntries["sub_insulator_stack"] = BuildSubInsulatorStack(mats);
            newEntries["sub_reactor_column"] = BuildSubReactorColumnHero(mats);
            newEntries["sub_turbine_unit"] = BuildSubTurbineUnitHero(mats);
            newEntries["sub_bridge_crane"] = BuildSubBridgeCraneHero(mats);

            // 3. Citadel Command Nexus Kit + Heroes
            newEntries["cit_colonnade_8m"] = BuildCitColonnade(mats);
            newEntries["cit_grand_stairs_8m"] = BuildCitGrandStairs(mats);
            newEntries["cit_command_console"] = BuildCitCommandConsole(mats);
            newEntries["cit_blast_shutter_8m"] = BuildCitBlastShutter(mats);
            newEntries["cit_spire"] = BuildCitSpireHero(mats);
            newEntries["cit_holo_pavilion"] = BuildCitHoloPavilionHero(mats);

            catalog = MergeCatalogEntries(catalog, newEntries);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Phase4BKitBuilder] Built 20 Phase 4B prefabs. MapKitCatalog now holds {catalog.Entries.Count} entries.");
            return catalog;
        }

        private static Phase4BMats LoadOrCreateSharedMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material concrete = AssetDatabase.LoadAssetAtPath<Material>($"{ExistingEnvMaterialsDir}/M_tex_concrete_wall.mat")
                ?? GetOrCreateLitMat($"{MaterialsDir}/M_CC_Concrete.mat", urpLit, new Color(0.54f, 0.56f, 0.58f), 0.05f, 0.28f, Color.black);
            Material darkMetal = AssetDatabase.LoadAssetAtPath<Material>($"{ExistingEnvMaterialsDir}/M_tex_steel_graphite.mat")
                ?? GetOrCreateLitMat($"{MaterialsDir}/M_CC_DarkMetal.mat", urpLit, new Color(0.20f, 0.23f, 0.27f), 0.72f, 0.52f, Color.black);
            Material titanium = AssetDatabase.LoadAssetAtPath<Material>($"{ExistingEnvMaterialsDir}/M_tex_steel_titanium.mat")
                ?? GetOrCreateLitMat($"{MaterialsDir}/M_CC_Titanium.mat", urpLit, new Color(0.62f, 0.66f, 0.70f), 0.65f, 0.60f, Color.black);
            Material hazard = AssetDatabase.LoadAssetAtPath<Material>($"{ExistingEnvMaterialsDir}/M_tex_hazard_stripes.mat")
                ?? GetOrCreateLitMat($"{MaterialsDir}/M_CC_HazardAmber.mat", urpLit, new Color(0.95f, 0.60f, 0.14f), 0.20f, 0.45f, new Color(0.85f, 0.38f, 0.06f) * 0.8f);
            Material glass = GetOrCreateLitMat($"{MaterialsDir}/M_CC_Glass.mat", urpLit, new Color(0.20f, 0.42f, 0.55f, 1f), 0.25f, 0.88f, new Color(0.06f, 0.16f, 0.22f));
            Material cyan = GetOrCreateLitMat($"{MaterialsDir}/M_CC_AccentCyan.mat", urpLit, new Color(0.14f, 0.82f, 0.96f), 0.15f, 0.65f, new Color(0.12f, 0.78f, 0.95f) * 1.6f);
            Material paleStone = GetOrCreateLitMat($"{MaterialsDir}/M_Cit_PaleStone.mat", urpLit, new Color(0.76f, 0.75f, 0.71f), 0.04f, 0.36f, Color.black);

            return new Phase4BMats
            {
                Concrete = concrete,
                DarkMetal = darkMetal,
                Titanium = titanium,
                Glass = glass,
                AccentCyan = cyan,
                HazardAmber = hazard,
                PaleStone = paleStone
            };
        }

        private static Material GetOrCreateLitMat(string path, Shader shader, Color baseColor, float metallic, float smoothness, Color emission)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader) mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emission.maxColorComponent > 0.01f && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ==================== 1. RELAY ARRAY ====================

        private static GameObject BuildRelayCliffSlab(Phase4BMats mats)
        {
            var mb = new MeshBuilder(2);
            mb.AddBeveledBox(new Vector3(0f, 1.8f, 0f), new Vector3(8.0f, 3.6f, 4.0f), 0.32f, 0);
            mb.AddBox(new Vector3(-1.2f, 3.8f, -0.4f), new Vector3(4.8f, 0.6f, 2.8f), 1);
            return SaveSingleMeshPrefab(RelayMeshesDir, RelayPrefabsDir, "relay_cliff_slab_8m", mb.ToMesh("relay_cliff_slab_8m"),
                new[] { mats.Concrete, mats.Titanium });
        }

        private static GameObject BuildRelayCatwalk(Phase4BMats mats)
        {
            var mb = new MeshBuilder(2);
            mb.AddBox(new Vector3(0f, 0.12f, 0f), new Vector3(4.0f, 0.24f, 2.4f), 0);
            mb.AddBox(new Vector3(0f, 0.72f, -1.15f), new Vector3(4.0f, 0.08f, 0.08f), 1);
            mb.AddBox(new Vector3(0f, 0.72f, 1.15f), new Vector3(4.0f, 0.08f, 0.08f), 1);
            return SaveSingleMeshPrefab(RelayMeshesDir, RelayPrefabsDir, "relay_catwalk_4m", mb.ToMesh("relay_catwalk_4m"),
                new[] { mats.DarkMetal, mats.AccentCyan });
        }

        private static GameObject BuildRelaySolarCanopy(Phase4BMats mats)
        {
            var mb = new MeshBuilder(3);
            mb.AddBox(new Vector3(-2.8f, 1.8f, 0f), new Vector3(0.32f, 3.6f, 0.32f), 0);
            mb.AddBox(new Vector3(2.8f, 1.8f, 0f), new Vector3(0.32f, 3.6f, 0.32f), 0);
            mb.AddBox(new Vector3(0f, 3.7f, 0f), new Vector3(8.0f, 0.18f, 4.4f), 1);
            mb.AddBox(new Vector3(0f, 3.82f, 0f), new Vector3(7.6f, 0.06f, 4.0f), 2);
            return SaveSingleMeshPrefab(RelayMeshesDir, RelayPrefabsDir, "relay_solar_canopy_8m", mb.ToMesh("relay_solar_canopy_8m"),
                new[] { mats.DarkMetal, mats.Titanium, mats.Glass });
        }

        private static GameObject BuildRelayServerRack(Phase4BMats mats)
        {
            var mb = new MeshBuilder(2);
            mb.AddBox(new Vector3(0f, 1.2f, 0f), new Vector3(1.2f, 2.4f, 0.9f), 0);
            for (int i = 0; i < 4; i++)
            {
                mb.AddBox(new Vector3(0f, 0.45f + i * 0.48f, 0.47f), new Vector3(0.9f, 0.08f, 0.04f), 1);
            }
            return SaveSingleMeshPrefab(RelayMeshesDir, RelayPrefabsDir, "relay_server_rack", mb.ToMesh("relay_server_rack"),
                new[] { mats.DarkMetal, mats.AccentCyan });
        }

        private static GameObject BuildRelayDish48mHero(Phase4BMats mats)
        {
            var materials = new[] { mats.Titanium, mats.DarkMetal, mats.AccentCyan };
            Mesh Build(int segs, int rings, bool detail)
            {
                var mb = new MeshBuilder(3);
                mb.AddCylinder(Vector3.zero, 6.5f, 4.2f, 4.5f, segs, 1);
                mb.AddDishBowl(new Vector3(0f, 4.5f, 0f), 24.0f, 6.8f, segs, rings, 0);
                mb.AddCylinder(new Vector3(0f, 4.5f, 0f), 0.7f, 0.3f, 11.5f, segs, 1);
                mb.AddCylinder(new Vector3(0f, 16.0f, 0f), 1.4f, 0.5f, 1.4f, segs, 2);
                if (detail)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * Mathf.PI * 0.5f;
                        mb.AddBox(new Vector3(Mathf.Cos(a) * 8.5f, 6.5f, Mathf.Sin(a) * 8.5f), new Vector3(0.9f, 6.0f, 0.9f), 1);
                    }
                }
                return mb.ToMesh("relay_dish_48m");
            }
            return SaveHeroLodPrefab(RelayMeshesDir, RelayPrefabsDir, "relay_dish_48m",
                Build(20, 4, true), Build(12, 3, true), Build(8, 2, false), materials);
        }

        private static GameObject BuildRelayWatchTowerHero(Phase4BMats mats)
        {
            var materials = new[] { mats.DarkMetal, mats.Titanium, mats.Glass, mats.AccentCyan };
            Mesh Build(int segs, bool detail)
            {
                var mb = new MeshBuilder(4);
                float[] xs = { -3.2f, 3.2f };
                float[] zs = { -3.2f, 3.2f };
                foreach (float x in xs)
                    foreach (float z in zs)
                        mb.AddBox(new Vector3(x, 10.5f, z), new Vector3(0.65f, 21f, 0.65f), 0);
                mb.AddBox(new Vector3(0f, 21.5f, 0f), new Vector3(8.5f, 3.2f, 8.5f), 1);
                mb.AddBox(new Vector3(0f, 21.7f, 0f), new Vector3(8.7f, 1.2f, 8.7f), 2);
                mb.AddCylinder(new Vector3(0f, 23.1f, 0f), 0.3f, 0.15f, 4.5f, segs, 3);
                if (detail)
                {
                    for (int i = 1; i <= 4; i++)
                    {
                        float y = i * 4.2f;
                        mb.AddBox(new Vector3(0f, y, 0f), new Vector3(6.8f, 0.25f, 6.8f), 0);
                    }
                }
                return mb.ToMesh("relay_watch_tower");
            }
            return SaveHeroLodPrefab(RelayMeshesDir, RelayPrefabsDir, "relay_watch_tower",
                Build(14, true), Build(10, true), Build(6, false), materials);
        }

        private static GameObject BuildRelayCableCarHero(Phase4BMats mats)
        {
            var materials = new[] { mats.Titanium, mats.DarkMetal, mats.Glass, mats.HazardAmber };
            Mesh Build(int segs, bool detail)
            {
                var mb = new MeshBuilder(4);
                mb.AddBeveledBox(new Vector3(0f, 1.6f, 0f), new Vector3(5.6f, 2.8f, 3.2f), 0.2f, 0);
                mb.AddBox(new Vector3(0f, 1.85f, 0f), new Vector3(5.7f, 1.1f, 3.3f), 2);
                mb.AddBox(new Vector3(0f, 0.65f, 0f), new Vector3(5.7f, 0.18f, 3.3f), 3);
                mb.AddCylinder(new Vector3(0f, 3.0f, 0f), 0.28f, 0.22f, 1.8f, segs, 1);
                if (detail)
                {
                    mb.AddBox(new Vector3(0f, 4.9f, 0f), new Vector3(2.4f, 0.45f, 0.7f), 1);
                    mb.AddCylinder(new Vector3(-0.8f, 5.15f, 0f), 0.26f, 0.26f, 0.2f, segs, 3);
                    mb.AddCylinder(new Vector3(0.8f, 5.15f, 0f), 0.26f, 0.26f, 0.2f, segs, 3);
                }
                return mb.ToMesh("relay_cable_car");
            }
            return SaveHeroLodPrefab(RelayMeshesDir, RelayPrefabsDir, "relay_cable_car",
                Build(14, true), Build(10, true), Build(6, false), materials);
        }

        // ==================== 2. SUBSTATION CORE ====================

        private static GameObject BuildSubPipeRun(Phase4BMats mats)
        {
            var mb = new MeshBuilder(2);
            mb.AddBox(new Vector3(0f, 1.2f, -0.55f), new Vector3(8.0f, 0.55f, 0.55f), 0);
            mb.AddBox(new Vector3(0f, 1.2f, 0.55f), new Vector3(8.0f, 0.55f, 0.55f), 0);
            mb.AddBox(new Vector3(-3.0f, 0.6f, 0f), new Vector3(0.28f, 1.2f, 1.8f), 1);
            mb.AddBox(new Vector3(3.0f, 0.6f, 0f), new Vector3(0.28f, 1.2f, 1.8f), 1);
            return SaveSingleMeshPrefab(SubstationMeshesDir, SubstationPrefabsDir, "sub_pipe_run_8m", mb.ToMesh("sub_pipe_run_8m"),
                new[] { mats.Titanium, mats.DarkMetal });
        }

        private static GameObject BuildSubSwitchgear(Phase4BMats mats)
        {
            var mb = new MeshBuilder(2);
            mb.AddBox(new Vector3(0f, 1.15f, 0f), new Vector3(2.8f, 2.3f, 1.1f), 0);
            mb.AddBox(new Vector3(0f, 1.75f, 0.57f), new Vector3(2.4f, 0.14f, 0.05f), 1);
            mb.AddBox(new Vector3(0f, 0.65f, 0.57f), new Vector3(2.4f, 0.14f, 0.05f), 1);
            return SaveSingleMeshPrefab(SubstationMeshesDir, SubstationPrefabsDir, "sub_switchgear_cabinet", mb.ToMesh("sub_switchgear_cabinet"),
                new[] { mats.DarkMetal, mats.HazardAmber });
        }

        private static GameObject BuildSubGrating(Phase4BMats mats)
        {
            var mb = new MeshBuilder(2);
            mb.AddBox(new Vector3(0f, 0.1f, 0f), new Vector3(4.0f, 0.2f, 4.0f), 0);
            for (int i = -1; i <= 1; i++)
                mb.AddBox(new Vector3(i * 1.2f, 0.22f, 0f), new Vector3(0.14f, 0.06f, 4.0f), 1);
            return SaveSingleMeshPrefab(SubstationMeshesDir, SubstationPrefabsDir, "sub_grating_4m", mb.ToMesh("sub_grating_4m"),
                new[] { mats.DarkMetal, mats.Titanium });
        }

        private static GameObject BuildSubInsulatorStack(Phase4BMats mats)
        {
            var mb = new MeshBuilder(2);
            mb.AddCylinder(Vector3.zero, 0.72f, 0.62f, 0.5f, 10, 0);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.5f + i * 0.72f;
                mb.AddCylinder(new Vector3(0f, y, 0f), 0.52f, 0.34f, 0.68f, 10, 1);
            }
            return SaveSingleMeshPrefab(SubstationMeshesDir, SubstationPrefabsDir, "sub_insulator_stack", mb.ToMesh("sub_insulator_stack"),
                new[] { mats.DarkMetal, mats.PaleStone });
        }

        private static GameObject BuildSubReactorColumnHero(Phase4BMats mats)
        {
            var materials = new[] { mats.DarkMetal, mats.Titanium, mats.AccentCyan };
            Mesh Build(int segs, bool detail)
            {
                var mb = new MeshBuilder(3);
                mb.AddCylinder(Vector3.zero, 2.2f, 1.95f, 12.0f, segs, 0);
                mb.AddCylinder(new Vector3(0f, 2.4f, 0f), 2.35f, 2.35f, 0.7f, segs, 2);
                mb.AddCylinder(new Vector3(0f, 6.0f, 0f), 2.35f, 2.35f, 0.7f, segs, 2);
                mb.AddCylinder(new Vector3(0f, 9.6f, 0f), 2.35f, 2.35f, 0.7f, segs, 2);
                if (detail)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * Mathf.PI * 0.5f;
                        mb.AddBox(new Vector3(Mathf.Cos(a) * 2.1f, 6.0f, Mathf.Sin(a) * 2.1f), new Vector3(0.55f, 11.4f, 0.55f), 1);
                    }
                }
                return mb.ToMesh("sub_reactor_column");
            }
            return SaveHeroLodPrefab(SubstationMeshesDir, SubstationPrefabsDir, "sub_reactor_column",
                Build(18, true), Build(12, true), Build(8, false), materials);
        }

        private static GameObject BuildSubTurbineUnitHero(Phase4BMats mats)
        {
            var materials = new[] { mats.Titanium, mats.DarkMetal, mats.HazardAmber };
            Mesh Build(int segs, bool detail)
            {
                var mb = new MeshBuilder(3);
                mb.AddBeveledBox(new Vector3(0f, 1.8f, 0f), new Vector3(9.5f, 3.2f, 4.2f), 0.3f, 0);
                mb.AddBox(new Vector3(0f, 0.35f, 0f), new Vector3(10.2f, 0.7f, 4.8f), 1);
                mb.AddCylinder(new Vector3(-2.6f, 3.4f, 0f), 0.85f, 0.65f, 2.4f, segs, 1);
                mb.AddCylinder(new Vector3(2.6f, 3.4f, 0f), 0.85f, 0.65f, 2.4f, segs, 1);
                if (detail)
                {
                    mb.AddBox(new Vector3(0f, 2.1f, 2.15f), new Vector3(8.2f, 0.25f, 0.08f), 2);
                    mb.AddBox(new Vector3(0f, 2.1f, -2.15f), new Vector3(8.2f, 0.25f, 0.08f), 2);
                }
                return mb.ToMesh("sub_turbine_unit");
            }
            return SaveHeroLodPrefab(SubstationMeshesDir, SubstationPrefabsDir, "sub_turbine_unit",
                Build(16, true), Build(10, true), Build(6, false), materials);
        }

        private static GameObject BuildSubBridgeCraneHero(Phase4BMats mats)
        {
            var materials = new[] { mats.HazardAmber, mats.DarkMetal };
            Mesh Build(bool detail)
            {
                var mb = new MeshBuilder(2);
                mb.AddBox(new Vector3(0f, 0.5f, -2.2f), new Vector3(22.0f, 1.1f, 0.9f), 0);
                mb.AddBox(new Vector3(0f, 0.5f, 2.2f), new Vector3(22.0f, 1.1f, 0.9f), 0);
                mb.AddBox(new Vector3(0f, 1.25f, 0f), new Vector3(4.2f, 0.9f, 5.4f), 1);
                if (detail)
                {
                    for (int i = -4; i <= 4; i++)
                    {
                        mb.AddBox(new Vector3(i * 2.4f, 0.5f, 0f), new Vector3(0.32f, 0.35f, 4.4f), 1);
                    }
                    mb.AddBox(new Vector3(0f, -1.6f, 0f), new Vector3(0.9f, 2.8f, 0.9f), 0);
                }
                return mb.ToMesh("sub_bridge_crane");
            }
            return SaveHeroLodPrefab(SubstationMeshesDir, SubstationPrefabsDir, "sub_bridge_crane",
                Build(true), Build(true), Build(false), materials);
        }

        // ==================== 3. CITADEL COMMAND NEXUS ====================

        private static GameObject BuildCitColonnade(Phase4BMats mats)
        {
            var mb = new MeshBuilder(2);
            mb.AddBox(new Vector3(-3.2f, 3.0f, 0f), new Vector3(0.9f, 6.0f, 0.9f), 0);
            mb.AddBox(new Vector3(3.2f, 3.0f, 0f), new Vector3(0.9f, 6.0f, 0.9f), 0);
            mb.AddBox(new Vector3(0f, 6.4f, 0f), new Vector3(8.0f, 0.95f, 1.25f), 0);
            mb.AddBox(new Vector3(0f, 6.95f, 0f), new Vector3(8.2f, 0.2f, 1.4f), 1);
            return SaveSingleMeshPrefab(CitadelMeshesDir, CitadelPrefabsDir, "cit_colonnade_8m", mb.ToMesh("cit_colonnade_8m"),
                new[] { mats.PaleStone, mats.DarkMetal });
        }

        private static GameObject BuildCitGrandStairs(Phase4BMats mats)
        {
            var mb = new MeshBuilder(2);
            const int steps = 8;
            for (int i = 0; i < steps; i++)
            {
                float h = (i + 1) * 0.5f;
                float z = -2f + (i + 0.5f) * 0.5f;
                mb.AddBox(new Vector3(0f, h * 0.5f, z), new Vector3(8.0f, h, 0.52f), 0);
            }
            mb.AddBox(new Vector3(-4.15f, 2f, 0f), new Vector3(0.35f, 4f, 4.2f), 1);
            mb.AddBox(new Vector3(4.15f, 2f, 0f), new Vector3(0.35f, 4f, 4.2f), 1);
            return SaveSingleMeshPrefab(CitadelMeshesDir, CitadelPrefabsDir, "cit_grand_stairs_8m", mb.ToMesh("cit_grand_stairs_8m"),
                new[] { mats.PaleStone, mats.DarkMetal });
        }

        private static GameObject BuildCitCommandConsole(Phase4BMats mats)
        {
            var mb = new MeshBuilder(3);
            mb.AddBox(new Vector3(0f, 0.52f, 0f), new Vector3(3.2f, 1.04f, 1.1f), 0);
            mb.AddBox(new Vector3(0f, 1.32f, -0.25f), new Vector3(2.8f, 0.56f, 0.08f), 1);
            mb.AddBox(new Vector3(0f, 1.08f, 0.1f), new Vector3(2.6f, 0.08f, 0.45f), 2);
            return SaveSingleMeshPrefab(CitadelMeshesDir, CitadelPrefabsDir, "cit_command_console", mb.ToMesh("cit_command_console"),
                new[] { mats.DarkMetal, mats.Glass, mats.AccentCyan });
        }

        private static GameObject BuildCitBlastShutter(Phase4BMats mats)
        {
            var mb = new MeshBuilder(2);
            mb.AddBox(new Vector3(0f, 2.6f, 0f), new Vector3(8.0f, 5.2f, 0.65f), 0);
            mb.AddBox(new Vector3(0f, 1.2f, 0.36f), new Vector3(7.6f, 0.25f, 0.06f), 1);
            mb.AddBox(new Vector3(0f, 1.2f, -0.36f), new Vector3(7.6f, 0.25f, 0.06f), 1);
            return SaveSingleMeshPrefab(CitadelMeshesDir, CitadelPrefabsDir, "cit_blast_shutter_8m", mb.ToMesh("cit_blast_shutter_8m"),
                new[] { mats.DarkMetal, mats.HazardAmber });
        }

        private static GameObject BuildCitSpireHero(Phase4BMats mats)
        {
            var materials = new[] { mats.PaleStone, mats.DarkMetal, mats.AccentCyan };
            Mesh Build(int segs, bool detail)
            {
                var mb = new MeshBuilder(3);
                // Ground arch pass-through so both teams arrive cleanly through the Spire
                mb.AddBox(new Vector3(-7.5f, 6.0f, 0f), new Vector3(3.4f, 12.0f, 5.2f), 0);
                mb.AddBox(new Vector3(7.5f, 6.0f, 0f), new Vector3(3.4f, 12.0f, 5.2f), 0);
                mb.AddArch(new Vector3(0f, 6.0f, 0f), 5.6f, 9.2f, 4.8f, segs, 0);
                mb.AddBeveledBox(new Vector3(0f, 15.2f, 0f), new Vector3(11.0f, 2.2f, 4.8f), 0.3f, 1);
                mb.AddCylinder(new Vector3(0f, 16.3f, 0f), 1.8f, 0.25f, 8.0f, segs, 0);
                if (detail)
                {
                    mb.AddCylinder(new Vector3(0f, 17.5f, 0f), 1.55f, 1.55f, 0.35f, segs, 2);
                    mb.AddCylinder(new Vector3(0f, 21.0f, 0f), 0.95f, 0.95f, 0.35f, segs, 2);
                }
                return mb.ToMesh("cit_spire");
            }
            return SaveHeroLodPrefab(CitadelMeshesDir, CitadelPrefabsDir, "cit_spire",
                Build(16, true), Build(10, true), Build(6, false), materials);
        }

        private static GameObject BuildCitHoloPavilionHero(Phase4BMats mats)
        {
            var materials = new[] { mats.PaleStone, mats.DarkMetal, mats.AccentCyan };
            Mesh Build(int segs, bool detail)
            {
                var mb = new MeshBuilder(3);
                mb.AddCylinder(Vector3.zero, 5.5f, 5.2f, 0.45f, segs, 0);
                mb.AddCylinder(new Vector3(0f, 0.45f, 0f), 1.6f, 1.2f, 1.2f, segs, 1);
                mb.AddCylinder(new Vector3(0f, 1.65f, 0f), 0.85f, 0.85f, 2.6f, segs, 2);
                if (detail)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float a = (i / 6f) * Mathf.PI * 2f;
                        mb.AddCylinder(new Vector3(Mathf.Cos(a) * 4.6f, 0.45f, Mathf.Sin(a) * 4.6f), 0.28f, 0.24f, 4.4f, segs, 0);
                    }
                    mb.AddCylinder(new Vector3(0f, 4.85f, 0f), 5.1f, 5.1f, 0.45f, segs, 1);
                }
                return mb.ToMesh("cit_holo_pavilion");
            }
            return SaveHeroLodPrefab(CitadelMeshesDir, CitadelPrefabsDir, "cit_holo_pavilion",
                Build(16, true), Build(10, true), Build(6, false), materials);
        }

        // ==================== HELPERS ====================

        private static GameObject SaveSingleMeshPrefab(string meshDir, string prefabDir, string id, Mesh mesh, Material[] materials)
        {
            Mesh savedMesh = SaveMeshAsset($"{meshDir}/{id}.asset", mesh);
            var go = new GameObject(id);
            go.AddComponent<MeshFilter>().sharedMesh = savedMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = ShadowCastingMode.On;

            int tris = CityCentreKitBuilder.CountTriangles(savedMesh);
            if (tris > 500)
            {
                var lodGroup = go.AddComponent<LODGroup>();
                lodGroup.SetLODs(new[]
                {
                    new LOD(0.20f, new Renderer[] { mr }),
                    new LOD(0.02f, Array.Empty<Renderer>())
                });
                lodGroup.RecalculateBounds();
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{prefabDir}/{id}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject SaveHeroLodPrefab(string meshDir, string prefabDir, string id, Mesh lod0, Mesh lod1, Mesh lod2, Material[] materials)
        {
            Mesh m0 = SaveMeshAsset($"{meshDir}/{id}_LOD0.asset", lod0);
            Mesh m1 = SaveMeshAsset($"{meshDir}/{id}_LOD1.asset", lod1);
            Mesh m2 = SaveMeshAsset($"{meshDir}/{id}_LOD2.asset", lod2);

            var root = new GameObject(id);
            MeshRenderer r0 = CreateLodChild(root.transform, $"{id}_LOD0", m0, materials);
            MeshRenderer r1 = CreateLodChild(root.transform, $"{id}_LOD1", m1, materials);
            MeshRenderer r2 = CreateLodChild(root.transform, $"{id}_LOD2", m2, materials);

            var lodGroup = root.AddComponent<LODGroup>();
            lodGroup.SetLODs(new[]
            {
                new LOD(0.35f, new Renderer[] { r0 }),
                new LOD(0.12f, new Renderer[] { r1 }),
                new LOD(0.02f, new Renderer[] { r2 })
            });
            lodGroup.RecalculateBounds();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{prefabDir}/{id}.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static MeshRenderer CreateLodChild(Transform parent, string name, Mesh mesh, Material[] materials)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = child.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = ShadowCastingMode.On;
            return mr;
        }

        private static Mesh SaveMeshAsset(string assetPath, Mesh mesh)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = Path.GetFileNameWithoutExtension(assetPath);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        private static MapKitCatalog MergeCatalogEntries(MapKitCatalog catalog, Dictionary<string, GameObject> newEntries)
        {
            var merged = new List<MapKitEntry>();
            var indexMap = new Dictionary<string, int>(StringComparer.Ordinal);

            for (int i = 0; i < catalog.Entries.Count; i++)
            {
                MapKitEntry e = catalog.Entries[i];
                if (string.IsNullOrEmpty(e.prefabId) || e.prefab == null) continue;
                indexMap[e.prefabId] = merged.Count;
                merged.Add(e);
            }

            foreach (KeyValuePair<string, GameObject> kvp in newEntries)
            {
                if (kvp.Value == null) continue;
                if (indexMap.TryGetValue(kvp.Key, out int idx))
                {
                    merged[idx] = new MapKitEntry { prefabId = kvp.Key, prefab = kvp.Value };
                }
                else
                {
                    merged.Add(new MapKitEntry { prefabId = kvp.Key, prefab = kvp.Value });
                }
            }

            var so = new SerializedObject(catalog);
            SerializedProperty prop = so.FindProperty("entries");
            prop.ClearArray();
            for (int i = 0; i < merged.Count; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                SerializedProperty elem = prop.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("prefabId").stringValue = merged[i].prefabId;
                elem.FindPropertyRelative("prefab").objectReferenceValue = merged[i].prefab;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
