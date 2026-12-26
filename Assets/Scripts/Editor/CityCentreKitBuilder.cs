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
    /// Deterministic Phase 4A modular kit builder for Shared + City Centre (MP_CityCentre).
    /// Generates SRP-Batcher-compatible URP Lit mesh assets under Assets/Art/Maps/,
    /// prefabs under Assets/Prefabs/Maps/{Shared,CityCentre}/ with LODGroups on every prop
    /// over 500 triangles, and registers both new and reused env_*/bld_*/trv_* assets
    /// inside Assets/Data/Maps/MapKitCatalog.asset.
    /// </summary>
    public static class CityCentreKitBuilder
    {
        public const string ArtMapsRoot = "Assets/Art/Maps";
        public const string SharedMeshesDir = "Assets/Art/Maps/Shared/Meshes";
        public const string CityMeshesDir = "Assets/Art/Maps/CityCentre/Meshes";
        public const string MaterialsDir = "Assets/Art/Maps/Materials";
        public const string SharedPrefabsDir = "Assets/Prefabs/Maps/Shared";
        public const string CityPrefabsDir = "Assets/Prefabs/Maps/CityCentre";
        public const string KitCatalogPath = "Assets/Data/Maps/MapKitCatalog.asset";

        private const string ExistingEnvPrefabsDir = "Assets/Resources/Environment";
        private const string ExistingEnvMaterialsDir = "Assets/Art/Environment/Materials";

        public static readonly string[] ReusedExistingPrefabIds =
        {
            "env_wall_panel_4m",
            "env_pillar_structural",
            "env_catwalk_4m",
            "env_cover_barrier",
            "env_cargo_container",
            "env_blast_door",
            "env_ramp_stairs_ladder",
            "env_floor_roof_deck",
            "env_railing_parapet",
            "trv_tether_anchor",
            "trv_zipline_kit",
            "bld_guardhouse_checkpoint",
            "bld_maintenance_shed",
            "bld_comms_relay_shack",
            "bld_med_bay_bunker"
        };

        private sealed class KitMaterials
        {
            public Material Concrete;
            public Material DarkMetal;
            public Material Titanium;
            public Material Glass;
            public Material AccentCyan;
            public Material HazardAmber;
            public Material Foliage;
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

                AddQuad(p[4], p[5], p[6], p[7], Vector3.forward, size.x * uvScale, size.y * uvScale, subMesh);  // +Z
                AddQuad(p[1], p[0], p[3], p[2], Vector3.back, size.x * uvScale, size.y * uvScale, subMesh);     // -Z
                AddQuad(p[5], p[1], p[2], p[6], Vector3.right, size.z * uvScale, size.y * uvScale, subMesh);    // +X
                AddQuad(p[0], p[4], p[7], p[3], Vector3.left, size.z * uvScale, size.y * uvScale, subMesh);     // -X
                AddQuad(p[7], p[6], p[2], p[3], Vector3.up, size.x * uvScale, size.z * uvScale, subMesh);       // +Y
                AddQuad(p[0], p[1], p[5], p[4], Vector3.down, size.x * uvScale, size.z * uvScale, subMesh);     // -Y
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

                    Vector3 n = ((d0 + d1) * 0.5f).normalized;
                    AddQuad(v0, v1, v2, v3, n, 1f / seg, height * 0.5f, subMesh);

                    if (capEnds)
                    {
                        AddTri(baseCenter + Vector3.up * height, v3, v2, Vector3.up, subMesh);
                        AddTri(baseCenter, v1, v0, Vector3.down, subMesh);
                    }
                }
            }

            public void AddTaperedBox(Vector3 baseCenter, Vector3 bottomSize, Vector3 topSize, float height, int subMesh = 0, float uvScale = 0.25f)
            {
                Vector2 hb = new Vector2(bottomSize.x * 0.5f, bottomSize.z * 0.5f);
                Vector2 ht = new Vector2(topSize.x * 0.5f, topSize.z * 0.5f);
                Vector3 b0 = baseCenter + new Vector3(-hb.x, 0f, -hb.y);
                Vector3 b1 = baseCenter + new Vector3( hb.x, 0f, -hb.y);
                Vector3 b2 = baseCenter + new Vector3( hb.x, 0f,  hb.y);
                Vector3 b3 = baseCenter + new Vector3(-hb.x, 0f,  hb.y);
                Vector3 t0 = baseCenter + new Vector3(-ht.x, height, -ht.y);
                Vector3 t1 = baseCenter + new Vector3( ht.x, height, -ht.y);
                Vector3 t2 = baseCenter + new Vector3( ht.x, height,  ht.y);
                Vector3 t3 = baseCenter + new Vector3(-ht.x, height,  ht.y);

                AddQuadAutoNormal(b3, b2, t2, t3, bottomSize.x * uvScale, height * uvScale, subMesh);
                AddQuadAutoNormal(b1, b0, t0, t1, bottomSize.x * uvScale, height * uvScale, subMesh);
                AddQuadAutoNormal(b2, b1, t1, t2, bottomSize.z * uvScale, height * uvScale, subMesh);
                AddQuadAutoNormal(b0, b3, t3, t0, bottomSize.z * uvScale, height * uvScale, subMesh);
                AddQuad(t3, t2, t1, t0, Vector3.up, topSize.x * uvScale, topSize.z * uvScale, subMesh);
                AddQuad(b0, b1, b2, b3, Vector3.down, bottomSize.x * uvScale, bottomSize.z * uvScale, subMesh);
            }

            public void AddArchRing(Vector3 center, float innerR, float outerR, float depth, int segments, float startAngleRad, float endAngleRad, int subMesh = 0)
            {
                int seg = Mathf.Max(6, segments);
                for (int i = 0; i < seg; i++)
                {
                    float t0 = i / (float)seg;
                    float t1 = (i + 1) / (float)seg;
                    float a0 = Mathf.Lerp(startAngleRad, endAngleRad, t0);
                    float a1 = Mathf.Lerp(startAngleRad, endAngleRad, t1);
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                    Vector3 d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                    Vector3 f = Vector3.forward * (depth * 0.5f);

                    AddQuadAutoNormal(center + d0 * innerR - f, center + d1 * innerR - f, center + d1 * outerR - f, center + d0 * outerR - f, 0.25f, 0.25f, subMesh);
                    AddQuadAutoNormal(center + d1 * innerR + f, center + d0 * innerR + f, center + d0 * outerR + f, center + d1 * outerR + f, 0.25f, 0.25f, subMesh);
                    AddQuadAutoNormal(center + d0 * outerR - f, center + d1 * outerR - f, center + d1 * outerR + f, center + d0 * outerR + f, 0.25f, depth * 0.25f, subMesh);
                    AddQuadAutoNormal(center + d1 * innerR - f, center + d0 * innerR - f, center + d0 * innerR + f, center + d1 * innerR + f, 0.25f, depth * 0.25f, subMesh);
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
                for (int i = 0; i < _subTris.Length; i++)
                {
                    mesh.SetTriangles(_subTris[i], i);
                }
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        [MenuItem("Tools/Vanguard/Maps/Build City Centre Art Kit")]
        public static MapKitCatalog BuildAllKitsAndCatalog()
        {
            EnsureFolder(ArtMapsRoot);
            EnsureFolder(SharedMeshesDir);
            EnsureFolder(CityMeshesDir);
            EnsureFolder(MaterialsDir);
            EnsureFolder(SharedPrefabsDir);
            EnsureFolder(CityPrefabsDir);
            EnsureFolder("Assets/Data/Maps");

            KitMaterials mats = LoadOrCreateSharedMaterials();
            var catalogEntries = new List<MapKitEntry>();

            // 1. Register reused existing env_* / bld_* / trv_* prefabs first (Section 8)
            for (int i = 0; i < ReusedExistingPrefabIds.Length; i++)
            {
                string id = ReusedExistingPrefabIds[i];
                GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>($"{ExistingEnvPrefabsDir}/{id}.prefab");
                if (existing != null)
                {
                    catalogEntries.Add(new MapKitEntry { prefabId = id, prefab = existing });
                }
            }

            // 2. Build Shared Kit (Assets/Prefabs/Maps/Shared/)
            Register(catalogEntries, "shared_stairs_4m", BuildSharedStairs4m(mats));
            Register(catalogEntries, "shared_safety_rail_4m", BuildSharedSafetyRail4m(mats));
            Register(catalogEntries, "shared_door_frame", BuildSharedDoorFrame(mats));
            Register(catalogEntries, "shared_window_4m", BuildSharedWindow4m(mats));
            Register(catalogEntries, "shared_roof_edge_4m", BuildSharedRoofEdge4m(mats));
            Register(catalogEntries, "shared_core_barrier_4m", BuildSharedCoreBarrier4m(mats));
            Register(catalogEntries, "shared_ladder_4m", BuildSharedLadder4m(mats));
            Register(catalogEntries, "shared_jump_pad", BuildSharedJumpPad(mats));
            Register(catalogEntries, "shared_zipline_pylon", BuildSharedZiplinePylonHero(mats));
            Register(catalogEntries, "shared_tether_anchor", BuildSharedTetherAnchorHero(mats));

            // 3. Build City Centre Kit (Assets/Prefabs/Maps/CityCentre/)
            Register(catalogEntries, "cc_storefront_4m", BuildCcStorefront4m(mats));
            Register(catalogEntries, "cc_monorail_track_8m", BuildCcMonorailTrack8m(mats));
            Register(catalogEntries, "cc_metro_stairs_4m", BuildCcMetroStairs4m(mats));
            Register(catalogEntries, "cc_parking_ramp_4m", BuildCcParkingRamp4m(mats));
            Register(catalogEntries, "cc_kiosk", BuildCcKiosk(mats));
            Register(catalogEntries, "cc_bench", BuildCcBench(mats));
            Register(catalogEntries, "cc_planter", BuildCcPlanter(mats));
            Register(catalogEntries, "cc_tram_shelter", BuildCcTramShelter(mats));
            Register(catalogEntries, "cc_stalled_bus", BuildCcStalledBusHero(mats));
            Register(catalogEntries, "cc_monorail_car", BuildCcMonorailCarHero(mats));
            Register(catalogEntries, "cc_plaza_obelisk", BuildCcPlazaObeliskHero(mats));
            Register(catalogEntries, "cc_tram", BuildCcTramHero(mats));

            MapKitCatalog catalog = SaveCatalog(catalogEntries);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[CityCentreKitBuilder] Built Shared + City Centre kits and registered {catalogEntries.Count} entries in '{KitCatalogPath}'.");
            return catalog;
        }

        private static void Register(List<MapKitEntry> list, string id, GameObject prefab)
        {
            if (prefab != null)
            {
                list.Add(new MapKitEntry { prefabId = id, prefab = prefab });
            }
        }

        private static KitMaterials LoadOrCreateSharedMaterials()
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
            Material accentCyan = GetOrCreateLitMat($"{MaterialsDir}/M_CC_AccentCyan.mat", urpLit, new Color(0.14f, 0.82f, 0.96f), 0.15f, 0.65f, new Color(0.12f, 0.78f, 0.95f) * 1.6f);
            Material foliage = GetOrCreateLitMat($"{MaterialsDir}/M_CC_Foliage.mat", urpLit, new Color(0.22f, 0.38f, 0.24f), 0.0f, 0.20f, Color.black);

            return new KitMaterials
            {
                Concrete = concrete,
                DarkMetal = darkMetal,
                Titanium = titanium,
                Glass = glass,
                AccentCyan = accentCyan,
                HazardAmber = hazard,
                Foliage = foliage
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
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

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

        // ==================== SHARED KIT ====================

        private static GameObject BuildSharedStairs4m(KitMaterials mats)
        {
            var mb = new MeshBuilder(2); // 0=Concrete, 1=DarkMetal
            const int steps = 10;
            for (int i = 0; i < steps; i++)
            {
                float y = (i + 0.5f) * (4f / steps);
                float z = -2f + (i + 0.5f) * (4f / steps);
                mb.AddBox(new Vector3(0f, y * 0.5f, z), new Vector3(3.8f, y, 4f / steps), 0);
            }
            mb.AddBox(new Vector3(-1.95f, 2f, 0f), new Vector3(0.14f, 4f, 4.1f), 1);
            mb.AddBox(new Vector3(1.95f, 2f, 0f), new Vector3(0.14f, 4f, 4.1f), 1);
            return SaveSingleMeshPrefab(SharedMeshesDir, SharedPrefabsDir, "shared_stairs_4m", mb.ToMesh("shared_stairs_4m"),
                new[] { mats.Concrete, mats.DarkMetal }, new Vector3(0f, 2f, 0f), new Vector3(4f, 4f, 4f));
        }

        private static GameObject BuildSharedSafetyRail4m(KitMaterials mats)
        {
            var mb = new MeshBuilder(2); // 0=DarkMetal, 1=HazardAmber
            for (int i = 0; i <= 2; i++)
            {
                float x = -1.9f + i * 1.9f;
                mb.AddBox(new Vector3(x, 0.55f, 0f), new Vector3(0.08f, 1.1f, 0.08f), 0);
            }
            mb.AddBox(new Vector3(0f, 1.08f, 0f), new Vector3(4.0f, 0.07f, 0.09f), 1);
            mb.AddBox(new Vector3(0f, 0.60f, 0f), new Vector3(4.0f, 0.05f, 0.05f), 0);
            mb.AddBox(new Vector3(0f, 0.12f, 0f), new Vector3(4.0f, 0.18f, 0.06f), 0);
            return SaveSingleMeshPrefab(SharedMeshesDir, SharedPrefabsDir, "shared_safety_rail_4m", mb.ToMesh("shared_safety_rail_4m"),
                new[] { mats.DarkMetal, mats.HazardAmber }, new Vector3(0f, 0.55f, 0f), new Vector3(4f, 1.1f, 0.12f));
        }

        private static GameObject BuildSharedDoorFrame(KitMaterials mats)
        {
            // Clear opening: 3.0m wide x 3.2m tall (>= 2.4 x 2.8m MAPS_SPEC requirement)
            var mb = new MeshBuilder(2); // 0=DarkMetal, 1=AccentCyan
            mb.AddBox(new Vector3(-1.75f, 2.0f, 0f), new Vector3(0.50f, 4.0f, 0.45f), 0);
            mb.AddBox(new Vector3(1.75f, 2.0f, 0f), new Vector3(0.50f, 4.0f, 0.45f), 0);
            mb.AddBox(new Vector3(0f, 3.60f, 0f), new Vector3(4.0f, 0.80f, 0.45f), 0);
            mb.AddBox(new Vector3(0f, 3.22f, 0.23f), new Vector3(2.8f, 0.08f, 0.04f), 1);
            mb.AddBox(new Vector3(0f, 3.22f, -0.23f), new Vector3(2.8f, 0.08f, 0.04f), 1);
            return SaveSingleMeshPrefab(SharedMeshesDir, SharedPrefabsDir, "shared_door_frame", mb.ToMesh("shared_door_frame"),
                new[] { mats.DarkMetal, mats.AccentCyan }, new Vector3(0f, 2f, 0f), new Vector3(4f, 4f, 0.5f), addCollider: false);
        }

        private static GameObject BuildSharedWindow4m(KitMaterials mats)
        {
            var mb = new MeshBuilder(3); // 0=Concrete, 1=DarkMetal, 2=Glass
            mb.AddBox(new Vector3(0f, 0.55f, 0f), new Vector3(4f, 1.1f, 0.35f), 0);
            mb.AddBox(new Vector3(0f, 3.65f, 0f), new Vector3(4f, 0.7f, 0.35f), 0);
            mb.AddBox(new Vector3(-1.85f, 2.2f, 0f), new Vector3(0.3f, 2.2f, 0.35f), 1);
            mb.AddBox(new Vector3(1.85f, 2.2f, 0f), new Vector3(0.3f, 2.2f, 0.35f), 1);
            mb.AddBox(new Vector3(0f, 2.2f, 0f), new Vector3(0.12f, 2.2f, 0.16f), 1);
            mb.AddBox(new Vector3(0f, 2.2f, 0f), new Vector3(3.4f, 2.2f, 0.06f), 2);
            return SaveSingleMeshPrefab(SharedMeshesDir, SharedPrefabsDir, "shared_window_4m", mb.ToMesh("shared_window_4m"),
                new[] { mats.Concrete, mats.DarkMetal, mats.Glass }, new Vector3(0f, 2f, 0f), new Vector3(4f, 4f, 0.35f));
        }

        private static GameObject BuildSharedRoofEdge4m(KitMaterials mats)
        {
            var mb = new MeshBuilder(2); // 0=Concrete, 1=Titanium
            mb.AddBox(new Vector3(0f, 0.55f, 0f), new Vector3(4.0f, 1.1f, 0.35f), 0);
            mb.AddBox(new Vector3(0f, 1.15f, 0f), new Vector3(4.05f, 0.12f, 0.48f), 1);
            return SaveSingleMeshPrefab(SharedMeshesDir, SharedPrefabsDir, "shared_roof_edge_4m", mb.ToMesh("shared_roof_edge_4m"),
                new[] { mats.Concrete, mats.Titanium }, new Vector3(0f, 0.6f, 0f), new Vector3(4f, 1.2f, 0.48f));
        }

        private static GameObject BuildSharedCoreBarrier4m(KitMaterials mats)
        {
            var mb = new MeshBuilder(2); // 0=DarkMetal, 1=HazardAmber
            mb.AddBox(new Vector3(-1.85f, 1.5f, 0f), new Vector3(0.28f, 3.0f, 0.45f), 0);
            mb.AddBox(new Vector3(1.85f, 1.5f, 0f), new Vector3(0.28f, 3.0f, 0.45f), 0);
            mb.AddBox(new Vector3(0f, 0.55f, 0f), new Vector3(3.6f, 1.1f, 0.28f), 0);
            mb.AddBox(new Vector3(0f, 1.5f, 0f), new Vector3(3.6f, 0.16f, 0.12f), 1);
            mb.AddBox(new Vector3(0f, 2.3f, 0f), new Vector3(3.6f, 0.16f, 0.12f), 1);
            return SaveSingleMeshPrefab(SharedMeshesDir, SharedPrefabsDir, "shared_core_barrier_4m", mb.ToMesh("shared_core_barrier_4m"),
                new[] { mats.DarkMetal, mats.HazardAmber }, new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 0.45f), addCollider: false);
        }

        private static GameObject BuildSharedLadder4m(KitMaterials mats)
        {
            var mb = new MeshBuilder(2); // 0=DarkMetal, 1=HazardAmber
            mb.AddBox(new Vector3(-0.32f, 2f, 0f), new Vector3(0.06f, 4f, 0.06f), 0);
            mb.AddBox(new Vector3(0.32f, 2f, 0f), new Vector3(0.06f, 4f, 0.06f), 0);
            for (int i = 0; i < 12; i++)
            {
                float y = 0.25f + i * 0.32f;
                mb.AddBox(new Vector3(0f, y, 0f), new Vector3(0.62f, 0.04f, 0.04f), 1);
            }
            return SaveSingleMeshPrefab(SharedMeshesDir, SharedPrefabsDir, "shared_ladder_4m", mb.ToMesh("shared_ladder_4m"),
                new[] { mats.DarkMetal, mats.HazardAmber }, new Vector3(0f, 2f, 0f), new Vector3(0.7f, 4f, 0.12f), addCollider: false);
        }

        private static GameObject BuildSharedJumpPad(KitMaterials mats)
        {
            var mb = new MeshBuilder(2); // 0=DarkMetal, 1=AccentCyan
            mb.AddCylinder(Vector3.zero, 1.45f, 1.30f, 0.22f, 12, 0);
            mb.AddCylinder(new Vector3(0f, 0.22f, 0f), 0.95f, 0.95f, 0.05f, 12, 1);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                mb.AddBox(new Vector3(Mathf.Cos(a) * 1.15f, 0.26f, Mathf.Sin(a) * 1.15f), new Vector3(0.28f, 0.06f, 0.28f), 1);
            }
            return SaveSingleMeshPrefab(SharedMeshesDir, SharedPrefabsDir, "shared_jump_pad", mb.ToMesh("shared_jump_pad"),
                new[] { mats.DarkMetal, mats.AccentCyan }, new Vector3(0f, 0.14f, 0f), new Vector3(2.9f, 0.3f, 2.9f), addCollider: false);
        }

        private static GameObject BuildSharedZiplinePylonHero(KitMaterials mats)
        {
            var materials = new[] { mats.DarkMetal, mats.Titanium, mats.AccentCyan };
            Mesh Build(int segs, bool detail)
            {
                var mb = new MeshBuilder(3);
                mb.AddBox(new Vector3(0f, 0.22f, 0f), new Vector3(1.1f, 0.44f, 1.1f), 0);
                mb.AddCylinder(new Vector3(0f, 0.44f, 0f), 0.24f, 0.18f, 3.6f, segs, 0);
                mb.AddBox(new Vector3(0f, 3.85f, 0.42f), new Vector3(0.32f, 0.28f, 1.25f), 1);
                mb.AddCylinder(new Vector3(0f, 3.65f, 0.85f), 0.22f, 0.22f, 0.18f, segs, 2);
                if (detail)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float y = 0.8f + i * 0.48f;
                        mb.AddBox(new Vector3(0f, y, 0f), new Vector3(0.52f, 0.08f, 0.52f), 1);
                    }
                    mb.AddBeveledBox(new Vector3(0f, 4.2f, 0.0f), new Vector3(0.45f, 0.4f, 0.45f), 0.06f, 2);
                    mb.AddCylinder(new Vector3(0f, 3.55f, 0.55f), 0.08f, 0.08f, 0.5f, segs, 1);
                    mb.AddCylinder(new Vector3(0f, 3.55f, 0.25f), 0.08f, 0.08f, 0.5f, segs, 1);
                }
                return mb.ToMesh("shared_zipline_pylon");
            }
            return SaveHeroLodPrefab(SharedMeshesDir, SharedPrefabsDir, "shared_zipline_pylon",
                Build(16, true), Build(10, true), Build(6, false), materials,
                new Vector3(0f, 2.2f, 0.2f), new Vector3(1.1f, 4.4f, 1.6f), addCollider: false);
        }

        private static GameObject BuildSharedTetherAnchorHero(KitMaterials mats)
        {
            var materials = new[] { mats.DarkMetal, mats.Titanium, mats.AccentCyan };
            Mesh Build(int segs, bool detail)
            {
                var mb = new MeshBuilder(3);
                mb.AddCylinder(Vector3.zero, 0.48f, 0.42f, 0.22f, segs, 0);
                mb.AddArchRing(new Vector3(0f, 0.52f, 0f), 0.26f, 0.40f, 0.16f, segs, 0f, Mathf.PI * 2f, 1);
                mb.AddCylinder(new Vector3(0f, 0.44f, 0f), 0.14f, 0.14f, 0.2f, segs, 2);
                if (detail)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f;
                        mb.AddBox(new Vector3(Mathf.Cos(a) * 0.42f, 0.26f, Mathf.Sin(a) * 0.42f), new Vector3(0.08f, 0.16f, 0.08f), 2);
                    }
                    mb.AddBeveledBox(new Vector3(0f, 0.18f, 0f), new Vector3(0.68f, 0.12f, 0.68f), 0.03f, 1);
                }
                return mb.ToMesh("shared_tether_anchor");
            }
            return SaveHeroLodPrefab(SharedMeshesDir, SharedPrefabsDir, "shared_tether_anchor",
                Build(16, true), Build(10, true), Build(6, false), materials,
                new Vector3(0f, 0.48f, 0f), new Vector3(0.95f, 0.95f, 0.95f), addCollider: false);
        }

        // ==================== CITY CENTRE KIT ====================

        private static GameObject BuildCcStorefront4m(KitMaterials mats)
        {
            var mb = new MeshBuilder(4); // 0=Concrete, 1=DarkMetal, 2=Glass, 3=AccentCyan
            mb.AddBox(new Vector3(-1.75f, 2.0f, 0f), new Vector3(0.5f, 4.0f, 0.6f), 0);
            mb.AddBox(new Vector3(1.75f, 2.0f, 0f), new Vector3(0.5f, 4.0f, 0.6f), 0);
            mb.AddBox(new Vector3(0f, 3.6f, 0f), new Vector3(4.0f, 0.8f, 0.6f), 0);
            mb.AddBox(new Vector3(0f, 0.4f, 0f), new Vector3(3.0f, 0.8f, 0.45f), 1);
            mb.AddBox(new Vector3(0f, 2.0f, -0.05f), new Vector3(3.0f, 2.4f, 0.08f), 2);
            mb.AddBox(new Vector3(0f, 3.18f, 0.72f), new Vector3(4.0f, 0.12f, 1.3f), 1); // awning canopy
            mb.AddBox(new Vector3(0f, 3.58f, 0.34f), new Vector3(3.2f, 0.22f, 0.06f), 3); // sign fascia
            return SaveSingleMeshPrefab(CityMeshesDir, CityPrefabsDir, "cc_storefront_4m", mb.ToMesh("cc_storefront_4m"),
                new[] { mats.Concrete, mats.DarkMetal, mats.Glass, mats.AccentCyan }, new Vector3(0f, 2f, 0f), new Vector3(4f, 4f, 0.6f), addCollider: false);
        }

        private static GameObject BuildCcMonorailTrack8m(KitMaterials mats)
        {
            var mb = new MeshBuilder(3); // 0=Concrete, 1=DarkMetal, 2=HazardAmber
            mb.AddBox(new Vector3(0f, -0.55f, 0f), new Vector3(8.0f, 1.1f, 3.8f), 0);
            mb.AddBox(new Vector3(0f, 0.08f, -1.0f), new Vector3(8.0f, 0.18f, 0.35f), 1);
            mb.AddBox(new Vector3(0f, 0.08f, 1.0f), new Vector3(8.0f, 0.18f, 0.35f), 1);
            mb.AddBox(new Vector3(0f, 0.45f, -3.1f), new Vector3(8.0f, 0.9f, 0.25f), 0);
            mb.AddBox(new Vector3(0f, 0.45f, 3.1f), new Vector3(8.0f, 0.9f, 0.25f), 0);
            mb.AddBox(new Vector3(0f, 0.92f, -3.1f), new Vector3(8.0f, 0.08f, 0.28f), 2);
            mb.AddBox(new Vector3(0f, 0.92f, 3.1f), new Vector3(8.0f, 0.08f, 0.28f), 2);
            return SaveSingleMeshPrefab(CityMeshesDir, CityPrefabsDir, "cc_monorail_track_8m", mb.ToMesh("cc_monorail_track_8m"),
                new[] { mats.Concrete, mats.DarkMetal, mats.HazardAmber }, new Vector3(0f, 0f, 0f), new Vector3(8f, 1f, 6.4f), addCollider: false);
        }

        private static GameObject BuildCcMetroStairs4m(KitMaterials mats)
        {
            var mb = new MeshBuilder(3); // 0=Concrete, 1=DarkMetal, 2=AccentCyan
            for (int i = 0; i < 8; i++)
            {
                float y = -0.25f - i * 0.45f;
                float z = -2f + i * 0.55f;
                mb.AddBox(new Vector3(0f, y, z), new Vector3(4.0f, 0.45f, 0.6f), 0);
            }
            mb.AddBox(new Vector3(-2.05f, 1.4f, -2.0f), new Vector3(0.24f, 2.8f, 0.24f), 1);
            mb.AddBox(new Vector3(2.05f, 1.4f, -2.0f), new Vector3(0.24f, 2.8f, 0.24f), 1);
            mb.AddBox(new Vector3(0f, 2.85f, -2.0f), new Vector3(4.4f, 0.55f, 0.36f), 1);
            mb.AddBox(new Vector3(0f, 2.85f, -2.2f), new Vector3(3.6f, 0.22f, 0.06f), 2);
            return SaveSingleMeshPrefab(CityMeshesDir, CityPrefabsDir, "cc_metro_stairs_4m", mb.ToMesh("cc_metro_stairs_4m"),
                new[] { mats.Concrete, mats.DarkMetal, mats.AccentCyan }, new Vector3(0f, 1f, 0f), new Vector3(4.4f, 3.2f, 4.4f), addCollider: false);
        }

        private static GameObject BuildCcParkingRamp4m(KitMaterials mats)
        {
            var mb = new MeshBuilder(2); // 0=Concrete, 1=HazardAmber
            mb.AddBox(new Vector3(0f, -0.2f, 0f), new Vector3(4.0f, 0.4f, 4.0f), 0);
            mb.AddBox(new Vector3(-1.85f, 0.18f, 0f), new Vector3(0.25f, 0.36f, 4.0f), 1);
            mb.AddBox(new Vector3(1.85f, 0.18f, 0f), new Vector3(0.25f, 0.36f, 4.0f), 1);
            return SaveSingleMeshPrefab(CityMeshesDir, CityPrefabsDir, "cc_parking_ramp_4m", mb.ToMesh("cc_parking_ramp_4m"),
                new[] { mats.Concrete, mats.HazardAmber }, new Vector3(0f, 0f, 0f), new Vector3(4f, 0.4f, 4f), addCollider: false);
        }

        private static GameObject BuildCcKiosk(KitMaterials mats)
        {
            var mb = new MeshBuilder(3); // 0=DarkMetal, 1=Glass, 2=AccentCyan
            mb.AddBox(new Vector3(0f, 0.5f, 0f), new Vector3(3.2f, 1.0f, 1.4f), 0);
            mb.AddBox(new Vector3(-1.5f, 1.6f, 0f), new Vector3(0.2f, 1.2f, 1.2f), 0);
            mb.AddBox(new Vector3(1.5f, 1.6f, 0f), new Vector3(0.2f, 1.2f, 1.2f), 0);
            mb.AddBox(new Vector3(0f, 1.6f, 0.5f), new Vector3(2.8f, 1.2f, 0.1f), 1);
            mb.AddBox(new Vector3(0f, 2.35f, -0.1f), new Vector3(3.8f, 0.25f, 2.0f), 0);
            mb.AddBox(new Vector3(0f, 2.35f, 0.92f), new Vector3(3.2f, 0.12f, 0.06f), 2);
            return SaveSingleMeshPrefab(CityMeshesDir, CityPrefabsDir, "cc_kiosk", mb.ToMesh("cc_kiosk"),
                new[] { mats.DarkMetal, mats.Glass, mats.AccentCyan }, new Vector3(0f, 0.5f, 0f), new Vector3(3.2f, 1.0f, 1.4f));
        }

        private static GameObject BuildCcBench(KitMaterials mats)
        {
            var mb = new MeshBuilder(2); // 0=DarkMetal, 1=Titanium
            mb.AddBox(new Vector3(-0.9f, 0.24f, 0f), new Vector3(0.14f, 0.48f, 0.52f), 0);
            mb.AddBox(new Vector3(0.9f, 0.24f, 0f), new Vector3(0.14f, 0.48f, 0.52f), 0);
            mb.AddBox(new Vector3(0f, 0.50f, 0f), new Vector3(2.2f, 0.08f, 0.56f), 1);
            mb.AddBox(new Vector3(0f, 0.78f, -0.24f), new Vector3(2.2f, 0.34f, 0.08f), 1);
            return SaveSingleMeshPrefab(CityMeshesDir, CityPrefabsDir, "cc_bench", mb.ToMesh("cc_bench"),
                new[] { mats.DarkMetal, mats.Titanium }, new Vector3(0f, 0.45f, 0f), new Vector3(2.2f, 0.9f, 0.6f), addCollider: false);
        }

        private static GameObject BuildCcPlanter(KitMaterials mats)
        {
            var mb = new MeshBuilder(2); // 0=Concrete, 1=Foliage
            mb.AddBox(new Vector3(0f, 0.42f, 0f), new Vector3(3.8f, 0.84f, 2.3f), 0);
            mb.AddBox(new Vector3(0f, 0.90f, 0f), new Vector3(4.0f, 0.16f, 2.5f), 0);
            mb.AddTaperedBox(new Vector3(-0.9f, 0.95f, 0f), new Vector3(1.1f, 0f, 1.1f), new Vector3(0.45f, 0f, 0.45f), 0.75f, 1);
            mb.AddTaperedBox(new Vector3(0.9f, 0.95f, 0f), new Vector3(1.2f, 0f, 1.2f), new Vector3(0.55f, 0f, 0.55f), 0.90f, 1);
            return SaveSingleMeshPrefab(CityMeshesDir, CityPrefabsDir, "cc_planter", mb.ToMesh("cc_planter"),
                new[] { mats.Concrete, mats.Foliage }, new Vector3(0f, 0.5f, 0f), new Vector3(4f, 1f, 2.5f));
        }

        private static GameObject BuildCcTramShelter(KitMaterials mats)
        {
            var mb = new MeshBuilder(4); // 0=DarkMetal, 1=Glass, 2=Titanium, 3=AccentCyan
            mb.AddBox(new Vector3(-2.6f, 1.35f, -0.8f), new Vector3(0.16f, 2.7f, 0.16f), 0);
            mb.AddBox(new Vector3(2.6f, 1.35f, -0.8f), new Vector3(0.16f, 2.7f, 0.16f), 0);
            mb.AddBox(new Vector3(0f, 2.75f, 0f), new Vector3(5.8f, 0.16f, 2.2f), 2);
            mb.AddBox(new Vector3(0f, 1.35f, -0.85f), new Vector3(5.0f, 2.2f, 0.06f), 1);
            mb.AddBox(new Vector3(0f, 0.50f, -0.35f), new Vector3(3.0f, 0.10f, 0.50f), 0);
            mb.AddBox(new Vector3(0f, 2.75f, 1.12f), new Vector3(5.2f, 0.08f, 0.05f), 3);
            return SaveSingleMeshPrefab(CityMeshesDir, CityPrefabsDir, "cc_tram_shelter", mb.ToMesh("cc_tram_shelter"),
                new[] { mats.DarkMetal, mats.Glass, mats.Titanium, mats.AccentCyan }, new Vector3(0f, 1.4f, 0f), new Vector3(5.8f, 2.8f, 2.2f), addCollider: false);
        }

        private static GameObject BuildCcStalledBusHero(KitMaterials mats)
        {
            var materials = new[] { mats.Titanium, mats.DarkMetal, mats.Glass, mats.HazardAmber };
            Mesh Build(int wheelSegs, bool detail)
            {
                var mb = new MeshBuilder(4);
                // 12m x 2.2m x 3.0m full cover silhouette
                mb.AddBeveledBox(new Vector3(0f, 1.12f, 0f), new Vector3(11.8f, 1.95f, 2.85f), 0.16f, 0);
                mb.AddBox(new Vector3(0f, 1.48f, 1.44f), new Vector3(10.2f, 0.65f, 0.05f), 2);
                mb.AddBox(new Vector3(0f, 1.48f, -1.44f), new Vector3(10.2f, 0.65f, 0.05f), 2);
                mb.AddBox(new Vector3(5.92f, 1.48f, 0f), new Vector3(0.06f, 0.72f, 2.4f), 2);
                mb.AddBox(new Vector3(0f, 2.16f, 0f), new Vector3(6.8f, 0.18f, 1.8f), 1); // roof HVAC
                mb.AddBox(new Vector3(5.92f, 0.55f, 0f), new Vector3(0.14f, 0.25f, 2.5f), 3); // bumper strip
                float[] wx = { -3.8f, 3.8f };
                for (int i = 0; i < wx.Length; i++)
                {
                    mb.AddCylinder(new Vector3(wx[i], 0.42f, 1.28f), 0.42f, 0.42f, 0.28f, wheelSegs, 1);
                    mb.AddCylinder(new Vector3(wx[i], 0.42f, -1.56f), 0.42f, 0.42f, 0.28f, wheelSegs, 1);
                }
                if (detail)
                {
                    for (int i = -4; i <= 4; i += 2)
                    {
                        mb.AddBox(new Vector3(i * 1.0f, 1.48f, 1.46f), new Vector3(0.12f, 0.68f, 0.08f), 1);
                        mb.AddBox(new Vector3(i * 1.0f, 1.48f, -1.46f), new Vector3(0.12f, 0.68f, 0.08f), 1);
                    }
                    mb.AddBox(new Vector3(-5.92f, 0.55f, 0f), new Vector3(0.14f, 0.25f, 2.5f), 3);
                }
                return mb.ToMesh("cc_stalled_bus");
            }
            return SaveHeroLodPrefab(CityMeshesDir, CityPrefabsDir, "cc_stalled_bus",
                Build(16, true), Build(10, true), Build(6, false), materials,
                new Vector3(0f, 1.1f, 0f), new Vector3(12f, 2.2f, 3.0f), addCollider: true);
        }

        private static GameObject BuildCcMonorailCarHero(KitMaterials mats)
        {
            var materials = new[] { mats.Titanium, mats.DarkMetal, mats.Glass, mats.AccentCyan };
            Mesh Build(int segs, bool detail)
            {
                var mb = new MeshBuilder(4);
                // 18m sleek elevated monorail hero car
                mb.AddBeveledBox(new Vector3(0f, 1.85f, 0f), new Vector3(15.2f, 2.9f, 3.4f), 0.24f, 0);
                mb.AddTaperedBox(new Vector3(8.5f, 0.55f, 0f), new Vector3(2.2f, 0f, 3.2f), new Vector3(1.1f, 0f, 2.2f), 2.5f, 0);
                mb.AddTaperedBox(new Vector3(-8.5f, 0.55f, 0f), new Vector3(2.2f, 0f, 3.2f), new Vector3(1.1f, 0f, 2.2f), 2.5f, 0);
                mb.AddBox(new Vector3(0f, 0.35f, 0f), new Vector3(14.8f, 0.65f, 2.5f), 1); // bogie skirt
                mb.AddBox(new Vector3(0f, 2.05f, 1.72f), new Vector3(13.6f, 0.95f, 0.06f), 2);
                mb.AddBox(new Vector3(0f, 2.05f, -1.72f), new Vector3(13.6f, 0.95f, 0.06f), 2);
                mb.AddBox(new Vector3(0f, 1.15f, 1.73f), new Vector3(14.8f, 0.14f, 0.06f), 3);
                mb.AddBox(new Vector3(0f, 1.15f, -1.73f), new Vector3(14.8f, 0.14f, 0.06f), 3);
                if (detail)
                {
                    for (int i = -5; i <= 5; i += 2)
                    {
                        mb.AddBox(new Vector3(i * 1.25f, 2.05f, 1.74f), new Vector3(0.14f, 1.0f, 0.08f), 1);
                        mb.AddBox(new Vector3(i * 1.25f, 2.05f, -1.74f), new Vector3(0.14f, 1.0f, 0.08f), 1);
                    }
                    mb.AddCylinder(new Vector3(-4.5f, 3.3f, 0f), 0.35f, 0.25f, 0.32f, segs, 1);
                    mb.AddCylinder(new Vector3(4.5f, 3.3f, 0f), 0.35f, 0.25f, 0.32f, segs, 1);
                }
                return mb.ToMesh("cc_monorail_car");
            }
            return SaveHeroLodPrefab(CityMeshesDir, CityPrefabsDir, "cc_monorail_car",
                Build(16, true), Build(10, true), Build(6, false), materials,
                new Vector3(0f, 1.75f, 0f), new Vector3(18f, 3.5f, 3.5f), addCollider: false);
        }

        private static GameObject BuildCcPlazaObeliskHero(KitMaterials mats)
        {
            var materials = new[] { mats.Concrete, mats.DarkMetal, mats.AccentCyan };
            Mesh Build(int segs, bool detail)
            {
                var mb = new MeshBuilder(3);
                // 3.2m x 6.0m x 4.0m sculpted obelisk plinth matching Plaza_Obelisk_W/E
                mb.AddBeveledBox(new Vector3(0f, 0.45f, 0f), new Vector3(3.1f, 0.9f, 3.8f), 0.08f, 1);
                mb.AddTaperedBox(new Vector3(0f, 0.9f, 0f), new Vector3(2.4f, 0f, 2.9f), new Vector3(1.1f, 0f, 1.3f), 4.2f, 0);
                mb.AddTaperedBox(new Vector3(0f, 5.1f, 0f), new Vector3(1.1f, 0f, 1.3f), new Vector3(0.08f, 0f, 0.08f), 0.9f, 2);
                mb.AddBox(new Vector3(0f, 3.0f, 1.08f), new Vector3(0.14f, 3.8f, 0.12f), 2);
                mb.AddBox(new Vector3(0f, 3.0f, -1.08f), new Vector3(0.14f, 3.8f, 0.12f), 2);
                if (detail)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float y = 1.4f + i * 0.95f;
                        float s = Mathf.Lerp(2.3f, 1.35f, i / 3f);
                        mb.AddCylinder(new Vector3(0f, y, 0f), s * 0.55f, s * 0.52f, 0.14f, segs, 1);
                    }
                }
                return mb.ToMesh("cc_plaza_obelisk");
            }
            return SaveHeroLodPrefab(CityMeshesDir, CityPrefabsDir, "cc_plaza_obelisk",
                Build(16, true), Build(10, true), Build(6, false), materials,
                new Vector3(0f, 3.0f, 0f), new Vector3(3.2f, 6.0f, 4.0f), addCollider: true);
        }

        private static GameObject BuildCcTramHero(KitMaterials mats)
        {
            var materials = new[] { mats.Titanium, mats.DarkMetal, mats.Glass, mats.HazardAmber };
            Mesh Build(int wheelSegs, bool detail)
            {
                var mb = new MeshBuilder(4);
                // 12m x 2.2m x 3.0m Tram Depot hero car
                mb.AddBeveledBox(new Vector3(0f, 1.15f, 0f), new Vector3(11.6f, 2.0f, 2.9f), 0.15f, 0);
                mb.AddBox(new Vector3(0f, 1.45f, 1.47f), new Vector3(9.6f, 0.72f, 0.05f), 2);
                mb.AddBox(new Vector3(0f, 1.45f, -1.47f), new Vector3(9.6f, 0.72f, 0.05f), 2);
                mb.AddBox(new Vector3(5.82f, 1.45f, 0f), new Vector3(0.06f, 0.78f, 2.4f), 2);
                mb.AddBox(new Vector3(-5.82f, 1.45f, 0f), new Vector3(0.06f, 0.78f, 2.4f), 2);
                mb.AddBox(new Vector3(0f, 0.62f, 1.48f), new Vector3(11.4f, 0.16f, 0.05f), 3);
                mb.AddBox(new Vector3(0f, 0.62f, -1.48f), new Vector3(11.4f, 0.16f, 0.05f), 3);
                // Pantograph frame on roof
                mb.AddBox(new Vector3(0f, 2.28f, 0f), new Vector3(1.8f, 0.14f, 1.2f), 1);
                mb.AddBox(new Vector3(0f, 2.65f, 0f), new Vector3(0.10f, 0.65f, 1.8f), 1);
                if (detail)
                {
                    float[] wx = { -4.2f, -2.6f, 2.6f, 4.2f };
                    for (int i = 0; i < wx.Length; i++)
                    {
                        mb.AddCylinder(new Vector3(wx[i], 0.36f, 1.18f), 0.36f, 0.36f, 0.24f, wheelSegs, 1);
                        mb.AddCylinder(new Vector3(wx[i], 0.36f, -1.42f), 0.36f, 0.36f, 0.24f, wheelSegs, 1);
                    }
                }
                return mb.ToMesh("cc_tram");
            }
            return SaveHeroLodPrefab(CityMeshesDir, CityPrefabsDir, "cc_tram",
                Build(14, true), Build(10, true), Build(6, false), materials,
                new Vector3(0f, 1.1f, 0f), new Vector3(12f, 2.2f, 3.0f), addCollider: true);
        }

        // ==================== HELPERS ====================

        private static GameObject SaveSingleMeshPrefab(
            string meshDir,
            string prefabDir,
            string id,
            Mesh mesh,
            Material[] materials,
            Vector3 colCenter,
            Vector3 colSize,
            bool addCollider = true)
        {
            string meshPath = $"{meshDir}/{id}.asset";
            Mesh savedMesh = SaveMeshAsset(meshPath, mesh);

            var go = new GameObject(id);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = savedMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = ShadowCastingMode.On;

            if (addCollider)
            {
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.center = colCenter;
                bc.size = colSize;
            }

            // Guarantee LODGroup rule if any single piece ever crosses 500 triangles
            int tris = CountTriangles(savedMesh);
            if (tris > 500)
            {
                var lodGroup = go.AddComponent<LODGroup>();
                lodGroup.SetLODs(new[]
                {
                    new LOD(0.18f, new Renderer[] { mr }),
                    new LOD(0.02f, Array.Empty<Renderer>())
                });
                lodGroup.RecalculateBounds();
            }

            string prefabPath = $"{prefabDir}/{id}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject SaveHeroLodPrefab(
            string meshDir,
            string prefabDir,
            string id,
            Mesh lod0,
            Mesh lod1,
            Mesh lod2,
            Material[] materials,
            Vector3 colCenter,
            Vector3 colSize,
            bool addCollider)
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

            if (addCollider)
            {
                BoxCollider bc = root.AddComponent<BoxCollider>();
                bc.center = colCenter;
                bc.size = colSize;
            }

            string prefabPath = $"{prefabDir}/{id}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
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

        private static MapKitCatalog SaveCatalog(List<MapKitEntry> entries)
        {
            MapKitCatalog catalog = AssetDatabase.LoadAssetAtPath<MapKitCatalog>(KitCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<MapKitCatalog>();
                AssetDatabase.CreateAsset(catalog, KitCatalogPath);
            }

            var so = new SerializedObject(catalog);
            SerializedProperty prop = so.FindProperty("entries");
            prop.ClearArray();
            for (int i = 0; i < entries.Count; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                SerializedProperty elem = prop.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("prefabId").stringValue = entries[i].prefabId;
                elem.FindPropertyRelative("prefab").objectReferenceValue = entries[i].prefab;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        public static int CountTriangles(Mesh mesh)
        {
            if (mesh == null) return 0;
            int total = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                total += (int)mesh.GetIndexCount(s) / 3;
            }
            return total;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
