using System.Collections.Generic;
using FPS.Core.Story;
using TMPro;
using UnityEngine;
using VanguardBreach.View.Art;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Level 1 visual overhaul helper called by ArenaLevelBuilder.BuildLevelOne4x:
    /// - Skins doorways, elevated decks, exposed railings, and ramps with Batch-3 prefabs (colliders disabled)
    /// - Zones the 9 Resources/Environment/M_tex_* PBR materials across all 6 sectors with shared instances
    /// - Adds diegetic sector signage (S-01..S-06), emissive floor guide strips, and HoloBarrier checkpoint arches
    /// - Builds the cheap (< 400 tris) non-colliding L1_ExteriorVista ring outside the 144m perimeter
    /// - Spawns capped (<= 24 particles) ambient mobile VFX emitters from Resources/VFX/M_vfx_*
    /// </summary>
    public static class Level1VisualEnhancer
    {
        public sealed class EnhancedLevelRefs
        {
            public readonly List<Material> CheckpointArchMaterials = new List<Material>();
            public Level1ExtractionDropshipProp DropshipProp;
            public int SharedMaterialCount;
            public int ExteriorVistaTriangles;
        }

        private sealed class PbrZoneLibrary
        {
            public Material ConcreteWorn;
            public Material ConcreteClean;
            public Material ConcreteWall;
            public Material SteelGraphite;
            public Material SteelTitanium;
            public Material Grating;
            public Material HazardStripes;
            public Material RubberFloor;
            public Material GripPanel;
            public readonly List<Material> AllUnique = new List<Material>();
        }

        public static EnhancedLevelRefs EnhanceLevelOne(Transform root, float halfSize)
        {
            var refs = new EnhancedLevelRefs();
            if (root == null)
            {
                return refs;
            }

            PbrZoneLibrary pbr = LoadSharedPbrZones();
            ApplySectorPbrZoning(root, pbr);
            PlaceBatch3ArchitecturalSkins(root);
            BuildDiegeticSignageAndArches(root, refs);
            BuildExtraTacticalBuildings(root, pbr);
            BuildExteriorVista(root, halfSize, pbr, refs);
            BuildAmbientVfx(root);

            var dropshipGo = new GameObject("L1_Valkyrie4_Dropship");
            dropshipGo.transform.SetParent(root, false);
            refs.DropshipProp = dropshipGo.AddComponent<Level1ExtractionDropshipProp>();
            refs.DropshipProp.Build(new Vector3(-54f, 11f, 60f));

            refs.SharedMaterialCount = pbr.AllUnique.Count;
            return refs;
        }

        private static PbrZoneLibrary LoadSharedPbrZones()
        {
            var lib = new PbrZoneLibrary
            {
                ConcreteWorn = CloneShared("Environment/M_tex_concrete_floor_worn", new Vector2(8f, 8f), new Color(0.24f, 0.25f, 0.26f)),
                ConcreteClean = CloneShared("Environment/M_tex_concrete_floor_clean", new Vector2(8f, 8f), new Color(0.32f, 0.35f, 0.39f)),
                ConcreteWall = CloneShared("Environment/M_tex_concrete_wall", new Vector2(6f, 2f), new Color(0.20f, 0.23f, 0.27f)),
                SteelGraphite = CloneShared("Environment/M_tex_steel_graphite", new Vector2(3f, 3f), new Color(0.22f, 0.26f, 0.31f)),
                SteelTitanium = CloneShared("Environment/M_tex_steel_titanium", new Vector2(3f, 3f), new Color(0.38f, 0.42f, 0.48f)),
                Grating = CloneShared("Environment/M_tex_grating", new Vector2(4f, 4f), new Color(0.20f, 0.24f, 0.28f)),
                HazardStripes = CloneShared("Environment/M_tex_hazard_stripes", new Vector2(3f, 1f), new Color(0.92f, 0.62f, 0.14f)),
                RubberFloor = CloneShared("Environment/M_tex_rubber_floor", new Vector2(3f, 3f), new Color(0.14f, 0.15f, 0.17f)),
                GripPanel = CloneShared("Environment/M_tex_grip_panel", new Vector2(2f, 2f), new Color(0.12f, 0.24f, 0.30f))
            };

            lib.AllUnique.Add(lib.ConcreteWorn);
            lib.AllUnique.Add(lib.ConcreteClean);
            lib.AllUnique.Add(lib.ConcreteWall);
            lib.AllUnique.Add(lib.SteelGraphite);
            lib.AllUnique.Add(lib.SteelTitanium);
            lib.AllUnique.Add(lib.Grating);
            lib.AllUnique.Add(lib.HazardStripes);
            lib.AllUnique.Add(lib.RubberFloor);
            lib.AllUnique.Add(lib.GripPanel);
            return lib;
        }

        private static Material CloneShared(string resourcePath, Vector2 scale, Color fallbackColor)
        {
            Material src = Resources.Load<Material>(resourcePath);
            Material mat;
            if (src != null)
            {
                mat = new Material(src)
                {
                    name = src.name + "_L1Shared",
                    mainTextureScale = scale,
                    enableInstancing = true
                };
            }
            else
            {
                Shader shader = TacticalShaderIds.FindArenaTrimShader();
                mat = new Material(shader)
                {
                    name = "Fallback_" + resourcePath.Replace('/', '_'),
                    color = fallbackColor,
                    enableInstancing = true
                };
                if (mat.HasProperty(TacticalShaderIds.BaseColor))
                {
                    mat.SetColor(TacticalShaderIds.BaseColor, fallbackColor);
                }
            }
            return mat;
        }

        private static void ApplySectorPbrZoning(Transform root, PbrZoneLibrary pbr)
        {
            AssignMat(root, "L1_Floor", pbr.ConcreteWorn);
            AssignMat(root, "L1_Wall_North", pbr.ConcreteWall);
            AssignMat(root, "L1_Wall_South", pbr.ConcreteWall);
            AssignMat(root, "L1_Wall_West", pbr.ConcreteWall);
            AssignMat(root, "L1_Wall_East", pbr.ConcreteWall);

            // Trench & Cargo: worn concrete + graphite steel containers
            AssignMat(root, "L1_TrenchWall_E", pbr.ConcreteWorn);
            AssignMat(root, "L1_TrenchCover_A", pbr.RubberFloor);
            AssignMat(root, "L1_TrenchCover_B", pbr.RubberFloor);
            AssignMat(root, "L1_Cargo_ContainerA", pbr.SteelGraphite);
            AssignMat(root, "L1_Cargo_ContainerB", pbr.SteelGraphite);
            AssignMat(root, "L1_Cargo_UpperDeck", pbr.ConcreteWorn);
            AssignMat(root, "L1_Cargo_Ramp", pbr.Grating);

            // Climb Tower & Conduit Bridge: steel graphite + grating
            AssignMat(root, "L1_Tower_BaseTier", pbr.Grating);
            AssignMat(root, "L1_Tower_UpperTier", pbr.SteelGraphite);
            AssignMat(root, "L1_Tower_CorePillar", pbr.SteelTitanium);
            AssignMat(root, "L1_Tower_EntryRamp", pbr.Grating);
            AssignMat(root, "L1_Conduit_SouthDeck", pbr.Grating);
            AssignMat(root, "L1_Conduit_NorthDeck", pbr.Grating);
            AssignMat(root, "L1_Conduit_SideCoverA", pbr.SteelGraphite);
            AssignMat(root, "L1_Conduit_SideCoverB", pbr.SteelGraphite);

            // Reactor Catwalk: grip panel + hazard stripes
            AssignMat(root, "L1_Reactor_MainDeck", pbr.GripPanel);
            AssignMat(root, "L1_Reactor_Core", pbr.GripPanel);
            AssignMat(root, "L1_Reactor_JumpBlock1", pbr.HazardStripes);
            AssignMat(root, "L1_Reactor_JumpBlock2", pbr.HazardStripes);

            // Extraction Dock: clean concrete + titanium steel
            AssignMat(root, "L1_Extract_Plaza", pbr.ConcreteClean);
            AssignMat(root, "L1_Extract_CatwalkRamp", pbr.SteelTitanium);
        }

        private static void AssignMat(Transform root, string childName, Material mat)
        {
            if (mat == null) return;
            Transform t = root.Find(childName);
            if (t != null && t.TryGetComponent(out Renderer r))
            {
                r.sharedMaterial = mat;
            }
        }

        private static void PlaceBatch3ArchitecturalSkins(Transform root)
        {
            var archRoot = new GameObject("L1_Batch3Architecture").transform;
            archRoot.SetParent(root, false);

            // 1. env_blast_door visual frames around the 3 operable ArenaDoor openings (clearance >= 3.2m)
            SpawnVisualPrefab(archRoot, "Environment/env_blast_door", "L1_Arch_EntryDoorFrame",
                new Vector3(-54f, 0f, -47f), Quaternion.identity, new Vector3(1.15f, 1.1f, 1.0f));
            SpawnVisualPrefab(archRoot, "Environment/env_blast_door", "L1_Arch_CargoDoorFrame",
                new Vector3(-2f, 0f, -44f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.15f, 1.15f, 1.0f));
            SpawnVisualPrefab(archRoot, "Environment/env_blast_door", "L1_Arch_ExtractDoorFrame",
                new Vector3(-56f, 0f, 49f), Quaternion.identity, new Vector3(1.15f, 1.1f, 1.0f));

            // 2. env_floor_roof_deck skinning elevated decks (offset slightly above/flush, non-colliding)
            SpawnVisualPrefab(archRoot, "Environment/env_floor_roof_deck", "L1_Skin_CargoUpperDeck",
                new Vector3(-20f, 2.46f, -34f), Quaternion.identity, new Vector3(2.2f, 0.25f, 1.8f));
            SpawnVisualPrefab(archRoot, "Environment/env_floor_roof_deck", "L1_Skin_TowerBaseDeck",
                new Vector3(26f, 4.11f, -32f), Quaternion.identity, new Vector3(3.0f, 0.25f, 3.0f));
            SpawnVisualPrefab(archRoot, "Environment/env_floor_roof_deck", "L1_Skin_TowerUpperDeck",
                new Vector3(26f, 8.11f, -30f), Quaternion.identity, new Vector3(2.6f, 0.25f, 2.6f));
            SpawnVisualPrefab(archRoot, "Environment/env_floor_roof_deck", "L1_Skin_ConduitSouthDeck",
                new Vector3(36f, 8.11f, -8f), Quaternion.identity, new Vector3(2.2f, 0.25f, 2.6f));
            SpawnVisualPrefab(archRoot, "Environment/env_floor_roof_deck", "L1_Skin_ConduitNorthDeck",
                new Vector3(36f, 8.11f, 14f), Quaternion.identity, new Vector3(2.2f, 0.25f, 3.0f));
            SpawnVisualPrefab(archRoot, "Environment/env_floor_roof_deck", "L1_Skin_ReactorMainDeck",
                new Vector3(-6f, 6.11f, 42f), Quaternion.identity, new Vector3(4.8f, 0.25f, 3.0f));

            // 3. env_railing_parapet lining exposed high edges (openings kept clear for ladders/ramps/gaps/zips)
            SpawnVisualPrefab(archRoot, "Environment/env_railing_parapet", "L1_Rail_TowerBase_E",
                new Vector3(32.6f, 4.1f, -32f), Quaternion.Euler(0f, 90f, 0f), new Vector3(2.6f, 1.0f, 1.0f));
            SpawnVisualPrefab(archRoot, "Environment/env_railing_parapet", "L1_Rail_TowerUpper_N",
                new Vector3(26f, 8.1f, -24.4f), Quaternion.identity, new Vector3(2.2f, 1.0f, 1.0f));
            SpawnVisualPrefab(archRoot, "Environment/env_railing_parapet", "L1_Rail_Conduit_W",
                new Vector3(31.2f, 8.1f, 14f), Quaternion.Euler(0f, 90f, 0f), new Vector3(2.4f, 1.0f, 1.0f));
            SpawnVisualPrefab(archRoot, "Environment/env_railing_parapet", "L1_Rail_Conduit_E",
                new Vector3(40.8f, 8.1f, -8f), Quaternion.Euler(0f, 90f, 0f), new Vector3(2.2f, 1.0f, 1.0f));
            SpawnVisualPrefab(archRoot, "Environment/env_railing_parapet", "L1_Rail_Reactor_N",
                new Vector3(-6f, 6.1f, 48.6f), Quaternion.identity, new Vector3(4.4f, 1.0f, 1.0f));
            SpawnVisualPrefab(archRoot, "Environment/env_railing_parapet", "L1_Rail_Extract_W",
                new Vector3(-62.5f, 2.1f, 52f), Quaternion.Euler(0f, 90f, 0f), new Vector3(4.0f, 1.0f, 1.0f));

            // 4. env_ramp_stairs_ladder skinning ramps and ascents
            SpawnVisualPrefab(archRoot, "Environment/env_ramp_stairs_ladder", "L1_Skin_CargoRamp",
                new Vector3(-13.5f, 1.1f, -34f), Quaternion.Euler(0f, -90f, 0f), new Vector3(0.8f, 0.7f, 0.8f));
            SpawnVisualPrefab(archRoot, "Environment/env_ramp_stairs_ladder", "L1_Skin_TowerRamp",
                new Vector3(15.5f, 2.0f, -34f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.1f, 1.0f, 1.2f));
            SpawnVisualPrefab(archRoot, "Environment/env_ramp_stairs_ladder", "L1_Skin_ExtractRamp",
                new Vector3(-28.5f, 3.8f, 46f), Quaternion.Euler(0f, -75f, 0f), new Vector3(1.4f, 1.0f, 1.8f));
        }

        private static GameObject SpawnVisualPrefab(
            Transform parent,
            string resourcePath,
            string instanceName,
            Vector3 worldPos,
            Quaternion rot,
            Vector3 scale)
        {
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                return null;
            }

            GameObject go = Object.Instantiate(prefab, worldPos, rot, parent);
            go.name = instanceName;
            go.transform.localScale = scale;

            Collider[] cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                cols[i].enabled = false;
            }

            return go;
        }

        private static void BuildDiegeticSignageAndArches(Transform root, EnhancedLevelRefs refs)
        {
            var signageRoot = new GameObject("L1_DiegeticSignage").transform;
            signageRoot.SetParent(root, false);

            Shader unlitShader = TacticalShaderIds.FindUrpUnlitShader();
            Shader holoShader = TacticalShaderIds.FindHoloBarrierShader();

            var plateMat = new Material(unlitShader) { name = "L1_SignPlateMat" };
            plateMat.color = new Color(0.03f, 0.06f, 0.10f, 0.95f);
            if (plateMat.HasProperty(TacticalShaderIds.BaseColor))
            {
                plateMat.SetColor(TacticalShaderIds.BaseColor, plateMat.color);
            }

            var stripMat = new Material(unlitShader) { name = "L1_RouteStripMat" };
            Color cyan = new Color(0.18f, 0.86f, 1f, 1f);
            stripMat.color = cyan;
            if (stripMat.HasProperty(TacticalShaderIds.BaseColor))
            {
                stripMat.SetColor(TacticalShaderIds.BaseColor, cyan);
            }

            IReadOnlyList<LevelSectorSpec> sectors = LevelOneLayoutBlueprint.GetSectors();
            for (int i = 0; i < sectors.Count; i++)
            {
                LevelSectorSpec s = sectors[i];
                Vector3 center = new Vector3(s.Center.X, s.Center.Y, s.Center.Z);

                // Sector callout plate (S-01 .. S-06)
                var signPos = center + new Vector3(0f, 4.6f, 0f);
                var plate = CreateVisualBox(signageRoot, $"L1_SignPlate_S0{i + 1}", signPos, new Vector3(3.4f, 0.9f, 0.14f), plateMat);
                var txtGo = new GameObject($"L1_SignText_S0{i + 1}", typeof(TextMeshPro));
                txtGo.transform.SetParent(plate.transform, false);
                txtGo.transform.localPosition = new Vector3(0f, 0f, -0.58f);
                txtGo.transform.localScale = new Vector3(0.32f, 1.1f, 1f);
                var tmp = txtGo.GetComponent<TextMeshPro>();
                tmp.text = $"S-0{i + 1} // {s.DisplayName.ToUpperInvariant()}";
                tmp.fontSize = 3.2f;
                tmp.color = i == sectors.Count - 1 ? new Color(0.24f, 0.98f, 0.56f) : cyan;
                tmp.alignment = TextAlignmentOptions.Center;

                // Translucent HoloBarrier checkpoint arch (shifts cyan -> emerald when cleared)
                var archMat = new Material(holoShader) { name = $"L1_CheckpointArchMat_{i + 1}" };
                Color archColor = new Color(0.18f, 0.85f, 1f, 0.45f);
                if (archMat.HasProperty(TacticalShaderIds.TeamColor))
                {
                    archMat.SetColor(TacticalShaderIds.TeamColor, archColor);
                }
                if (archMat.HasProperty(TacticalShaderIds.BaseColor))
                {
                    archMat.SetColor(TacticalShaderIds.BaseColor, archColor);
                }
                if (archMat.HasProperty(TacticalShaderIds.BaseAlpha))
                {
                    archMat.SetFloat(TacticalShaderIds.BaseAlpha, 0.28f);
                }
                archMat.color = archColor;
                refs.CheckpointArchMaterials.Add(archMat);

                var archGo = CreateVisualBox(
                    signageRoot,
                    $"StoryCheckpointArch_{i + 1}",
                    center + new Vector3(0f, 2.2f, 0f),
                    new Vector3(4.6f, 4.2f, 0.12f),
                    archMat);
                archGo.transform.rotation = Quaternion.Euler(0f, 35f * i, 0f);

                // Floor route strip leading toward the next sector
                if (i < sectors.Count - 1)
                {
                    LevelSectorSpec next = sectors[i + 1];
                    Vector3 nextCenter = new Vector3(next.Center.X, next.Center.Y, next.Center.Z);
                    Vector3 delta = nextCenter - center;
                    float length = Mathf.Max(1f, delta.magnitude - 6f);
                    Vector3 mid = (center + nextCenter) * 0.5f;
                    mid.y = Mathf.Max(center.y, nextCenter.y) * 0.0f + 0.06f;
                    var strip = CreateVisualBox(signageRoot, $"L1_RouteStrip_{i + 1}", mid, new Vector3(0.45f, 0.04f, length), stripMat);
                    Vector3 flat = new Vector3(delta.x, 0f, delta.z);
                    if (flat.sqrMagnitude > 0.01f)
                    {
                        strip.transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
                    }
                }
            }
        }

        private static void BuildExtraTacticalBuildings(Transform root, PbrZoneLibrary pbr)
        {
            var buildingsRoot = new GameObject("L1_ExtraBuildings").transform;
            buildingsRoot.SetParent(root, false);

            Shader unlitShader = TacticalShaderIds.FindUrpUnlitShader();
            var cyanAccentMat = new Material(unlitShader) { name = "L1_Bld_CyanAccentMat" };
            Color cyan = new Color(0.18f, 0.88f, 1f, 1f);
            cyanAccentMat.color = cyan;
            if (cyanAccentMat.HasProperty(TacticalShaderIds.BaseColor))
            {
                cyanAccentMat.SetColor(TacticalShaderIds.BaseColor, cyan);
            }

            var floodMat = new Material(unlitShader) { name = "L1_Bld_FloodlightMat" };
            Color warmWhite = new Color(1f, 0.94f, 0.78f, 1f);
            floodMat.color = warmWhite;
            if (floodMat.HasProperty(TacticalShaderIds.BaseColor))
            {
                floodMat.SetColor(TacticalShaderIds.BaseColor, warmWhite);
            }

            var beaconMat = new Material(unlitShader) { name = "L1_Bld_BeaconMat" };
            Color amber = new Color(1f, 0.42f, 0.14f, 1f);
            beaconMat.color = amber;
            if (beaconMat.HasProperty(TacticalShaderIds.BaseColor))
            {
                beaconMat.SetColor(TacticalShaderIds.BaseColor, amber);
            }

            // 1. L1_Bld_GuardhouseCheckpoint (Entry Trench / Cargo Yard edge)
            BuildGuardhouseCheckpoint(buildingsRoot, new Vector3(-28f, 0f, -18f), pbr, floodMat);

            // 2. L1_Bld_MaintenanceShed (Cargo Yard flank, climbable flat roof)
            BuildMaintenanceShed(buildingsRoot, new Vector3(-48f, 0f, -10f), pbr);

            // 3. L1_Bld_CommsRelayShack (Near Climb Tower / Conduit Bridge, 2-story)
            BuildCommsRelayShack(buildingsRoot, new Vector3(54f, 0f, -10f), pbr, beaconMat);

            // 4. L1_Bld_MedBayBunker (Near Armoury / Extraction side, cyan accent strip)
            BuildMedBayBunker(buildingsRoot, new Vector3(22f, 0f, 52f), pbr, cyanAccentMat);
        }

        private static void BuildGuardhouseCheckpoint(Transform parent, Vector3 worldPos, PbrZoneLibrary pbr, Material floodMat)
        {
            var bld = new GameObject("L1_Bld_GuardhouseCheckpoint").transform;
            bld.SetParent(parent, false);
            bld.position = worldPos;

            // Floor slab (8m x 7m)
            CreateLocalBox(bld, "Guardhouse_Floor", new Vector3(0f, 0.1f, 0f), new Vector3(8f, 0.2f, 7f), pbr.ConcreteWorn);
            // Back (North) wall solid
            CreateLocalBox(bld, "Guardhouse_Wall_N", new Vector3(0f, 2.0f, 3.3f), new Vector3(8f, 3.8f, 0.4f), pbr.ConcreteWall);
            // Front (South) wall with 2.4m doorway opening
            CreateLocalBox(bld, "Guardhouse_Wall_S_L", new Vector3(-2.6f, 2.0f, -3.3f), new Vector3(2.8f, 3.8f, 0.4f), pbr.ConcreteWall);
            CreateLocalBox(bld, "Guardhouse_Wall_S_R", new Vector3(2.6f, 2.0f, -3.3f), new Vector3(2.8f, 3.8f, 0.4f), pbr.ConcreteWall);
            CreateLocalBox(bld, "Guardhouse_DoorLintel", new Vector3(0f, 3.3f, -3.3f), new Vector3(2.4f, 1.2f, 0.4f), pbr.SteelGraphite);
            // Side walls with horizontal slit windows
            CreateLocalBox(bld, "Guardhouse_Wall_W_Low", new Vector3(-3.8f, 1.0f, 0f), new Vector3(0.4f, 1.8f, 6.2f), pbr.ConcreteWall);
            CreateLocalBox(bld, "Guardhouse_Wall_W_High", new Vector3(-3.8f, 3.25f, 0f), new Vector3(0.4f, 1.3f, 6.2f), pbr.ConcreteWall);
            CreateLocalBox(bld, "Guardhouse_Wall_E_Low", new Vector3(3.8f, 1.0f, 0f), new Vector3(0.4f, 1.8f, 6.2f), pbr.ConcreteWall);
            CreateLocalBox(bld, "Guardhouse_Wall_E_High", new Vector3(3.8f, 3.25f, 0f), new Vector3(0.4f, 1.3f, 6.2f), pbr.ConcreteWall);
            // Roof slab + parapet rim
            CreateLocalBox(bld, "Guardhouse_Roof", new Vector3(0f, 4.0f, 0f), new Vector3(8.8f, 0.35f, 7.8f), pbr.ConcreteClean);
            // Interior security console cover
            CreateLocalBox(bld, "Guardhouse_ConsoleCover", new Vector3(0f, 0.65f, 1.4f), new Vector3(3.2f, 1.1f, 0.9f), pbr.SteelGraphite);
            // Roof floodlight housing + emissive face
            CreateLocalBox(bld, "Guardhouse_FloodHousing", new Vector3(0f, 4.55f, -3.2f), new Vector3(1.6f, 0.5f, 0.6f), pbr.SteelTitanium);
            CreateLocalBox(bld, "Guardhouse_FloodLamp", new Vector3(0f, 4.55f, -3.55f), new Vector3(1.2f, 0.3f, 0.08f), floodMat, collidable: false);
            CreateLocalBox(bld, "Guardhouse_HazardTrim", new Vector3(0f, 0.28f, -3.55f), new Vector3(2.4f, 0.16f, 0.12f), pbr.HazardStripes, collidable: false);
        }

        private static void BuildMaintenanceShed(Transform parent, Vector3 worldPos, PbrZoneLibrary pbr)
        {
            var bld = new GameObject("L1_Bld_MaintenanceShed").transform;
            bld.SetParent(parent, false);
            bld.position = worldPos;

            // Floor slab (10m x 7m)
            CreateLocalBox(bld, "Shed_Floor", new Vector3(0f, 0.1f, 0f), new Vector3(10f, 0.2f, 7f), pbr.RubberFloor);
            // North, South, West walls (swap-in ready for tex_corrugated_metal_rusted / tex_wood_*)
            CreateLocalBox(bld, "Shed_Wall_N", new Vector3(0f, 1.85f, 3.35f), new Vector3(10f, 3.5f, 0.3f), pbr.SteelGraphite);
            CreateLocalBox(bld, "Shed_Wall_S", new Vector3(0f, 1.85f, -3.35f), new Vector3(10f, 3.5f, 0.3f), pbr.SteelGraphite);
            CreateLocalBox(bld, "Shed_Wall_W", new Vector3(-4.85f, 1.85f, 0f), new Vector3(0.3f, 3.5f, 6.4f), pbr.SteelTitanium);
            // East wide open bay doorway
            CreateLocalBox(bld, "Shed_Wall_E_L", new Vector3(4.85f, 1.85f, -2.35f), new Vector3(0.3f, 3.5f, 1.8f), pbr.SteelGraphite);
            CreateLocalBox(bld, "Shed_Wall_E_R", new Vector3(4.85f, 1.85f, 2.35f), new Vector3(0.3f, 3.5f, 1.8f), pbr.SteelGraphite);
            CreateLocalBox(bld, "Shed_BayLintel", new Vector3(4.85f, 3.25f, 0f), new Vector3(0.3f, 0.7f, 2.9f), pbr.HazardStripes);
            // Climbable flat roof deck
            CreateLocalBox(bld, "Shed_RoofDeck", new Vector3(0f, 3.65f, 0f), new Vector3(10.6f, 0.3f, 7.6f), pbr.Grating);
            // Exterior ramp leading up onto the flat roof (North side)
            CreateLocalRamp(bld, "Shed_RoofRamp", new Vector3(-5.0f, 0f, 5.2f), new Vector3(1.8f, 3.7f, 5.2f), 2.4f, pbr.Grating);
            CreateLocalBox(bld, "Shed_RoofCrateCover", new Vector3(-2.6f, 4.35f, -1.8f), new Vector3(1.8f, 1.1f, 1.2f), pbr.RubberFloor);
            // Interior workbench cover
            CreateLocalBox(bld, "Shed_WorkbenchCover", new Vector3(-2.2f, 0.7f, 1.2f), new Vector3(3.4f, 1.0f, 1.1f), pbr.SteelTitanium);
        }

        private static void BuildCommsRelayShack(Transform parent, Vector3 worldPos, PbrZoneLibrary pbr, Material beaconMat)
        {
            var bld = new GameObject("L1_Bld_CommsRelayShack").transform;
            bld.SetParent(parent, false);
            bld.position = worldPos;

            // Ground floor (9m x 8m)
            CreateLocalBox(bld, "Comms_Floor_G", new Vector3(0f, 0.1f, 0f), new Vector3(9f, 0.2f, 8f), pbr.ConcreteWorn);
            // 1st story walls (West side has doorway facing Conduit Bridge)
            CreateLocalBox(bld, "Comms_Wall_N_1", new Vector3(0f, 1.9f, 3.8f), new Vector3(9f, 3.6f, 0.4f), pbr.ConcreteWall);
            CreateLocalBox(bld, "Comms_Wall_S_1", new Vector3(0f, 1.9f, -3.8f), new Vector3(9f, 3.6f, 0.4f), pbr.ConcreteWall);
            CreateLocalBox(bld, "Comms_Wall_E_1", new Vector3(4.3f, 1.9f, 0f), new Vector3(0.4f, 3.6f, 7.2f), pbr.ConcreteWall);
            CreateLocalBox(bld, "Comms_Wall_W_1L", new Vector3(-4.3f, 1.9f, -2.5f), new Vector3(0.4f, 3.6f, 2.2f), pbr.ConcreteWall);
            CreateLocalBox(bld, "Comms_Wall_W_1R", new Vector3(-4.3f, 1.9f, 2.5f), new Vector3(0.4f, 3.6f, 2.2f), pbr.ConcreteWall);
            CreateLocalBox(bld, "Comms_DoorLintel_1", new Vector3(-4.3f, 3.2f, 0f), new Vector3(0.4f, 1.0f, 2.8f), pbr.SteelGraphite);
            // Interior server rack cover
            CreateLocalBox(bld, "Comms_ServerRack_1", new Vector3(1.8f, 1.2f, 1.6f), new Vector3(1.4f, 2.2f, 2.4f), pbr.SteelGraphite);
            CreateLocalBox(bld, "Comms_ServerRack_2", new Vector3(1.8f, 1.2f, -1.6f), new Vector3(1.4f, 2.2f, 2.4f), pbr.SteelGraphite);

            // 2nd story deck + blockhouse core
            CreateLocalBox(bld, "Comms_Deck_2", new Vector3(0f, 3.85f, 0f), new Vector3(9.4f, 0.35f, 8.4f), pbr.Grating);
            CreateLocalBox(bld, "Comms_UpperCore", new Vector3(1.5f, 5.6f, 0f), new Vector3(4.6f, 3.2f, 5.6f), pbr.SteelGraphite);
            CreateLocalBox(bld, "Comms_UpperParapet_W", new Vector3(-4.5f, 4.5f, 0f), new Vector3(0.35f, 1.0f, 7.6f), pbr.SteelTitanium);
            CreateLocalBox(bld, "Comms_UpperRoof", new Vector3(1.5f, 7.35f, 0f), new Vector3(5.2f, 0.3f, 6.2f), pbr.ConcreteClean);

            // Exterior stair/ramp up to 2nd story deck (South side)
            CreateLocalRamp(bld, "Comms_ExteriorStairs", new Vector3(-6.2f, 0f, -5.6f), new Vector3(0.5f, 3.9f, -5.6f), 2.4f, pbr.Grating);
            CreateLocalBox(bld, "Comms_StairLanding", new Vector3(1.8f, 3.85f, -5.6f), new Vector3(2.8f, 0.35f, 2.8f), pbr.Grating);

            // Roof antenna mast props + warning beacon
            CreateLocalBox(bld, "Comms_AntennaMast_A", new Vector3(2.6f, 10.2f, 1.6f), new Vector3(0.28f, 5.6f, 0.28f), pbr.SteelTitanium, collidable: false);
            CreateLocalBox(bld, "Comms_AntennaMast_B", new Vector3(0.4f, 9.6f, -1.8f), new Vector3(0.22f, 4.4f, 0.22f), pbr.SteelTitanium, collidable: false);
            CreateLocalBox(bld, "Comms_AntennaBeacon", new Vector3(2.6f, 13.15f, 1.6f), new Vector3(0.42f, 0.42f, 0.42f), beaconMat, collidable: false);
        }

        private static void BuildMedBayBunker(Transform parent, Vector3 worldPos, PbrZoneLibrary pbr, Material cyanAccentMat)
        {
            var bld = new GameObject("L1_Bld_MedBayBunker").transform;
            bld.SetParent(parent, false);
            bld.position = worldPos;

            // Clean composite floor slab (10m x 8m)
            CreateLocalBox(bld, "MedBay_Floor", new Vector3(0f, 0.1f, 0f), new Vector3(10f, 0.2f, 8f), pbr.ConcreteClean);
            // Perimeter composite pod walls
            CreateLocalBox(bld, "MedBay_Wall_N", new Vector3(0f, 2.0f, 3.8f), new Vector3(10f, 3.8f, 0.4f), pbr.ConcreteClean);
            CreateLocalBox(bld, "MedBay_Wall_W", new Vector3(-4.8f, 2.0f, 0f), new Vector3(0.4f, 3.8f, 7.2f), pbr.ConcreteClean);
            CreateLocalBox(bld, "MedBay_Wall_E", new Vector3(4.8f, 2.0f, 0f), new Vector3(0.4f, 3.8f, 7.2f), pbr.ConcreteClean);
            // Front (South) angled entrance alcove
            CreateLocalBox(bld, "MedBay_Wall_S_L", new Vector3(-3.1f, 2.0f, -3.8f), new Vector3(3.4f, 3.8f, 0.4f), pbr.ConcreteClean);
            CreateLocalBox(bld, "MedBay_Wall_S_R", new Vector3(3.1f, 2.0f, -3.8f), new Vector3(3.4f, 3.8f, 0.4f), pbr.ConcreteClean);
            GameObject baffleL = CreateLocalBox(bld, "MedBay_EntryAngle_L", new Vector3(-1.85f, 1.85f, -4.45f), new Vector3(0.35f, 3.5f, 1.8f), pbr.SteelTitanium);
            baffleL.transform.localRotation = Quaternion.Euler(0f, -26f, 0f);
            GameObject baffleR = CreateLocalBox(bld, "MedBay_EntryAngle_R", new Vector3(1.85f, 1.85f, -4.45f), new Vector3(0.35f, 3.5f, 1.8f), pbr.SteelTitanium);
            baffleR.transform.localRotation = Quaternion.Euler(0f, 26f, 0f);
            // Roof + cyan field-medic accent strip
            CreateLocalBox(bld, "MedBay_Roof", new Vector3(0f, 4.0f, 0f), new Vector3(10.6f, 0.35f, 8.6f), pbr.SteelTitanium);
            CreateLocalBox(bld, "MedBay_CyanStrip_S", new Vector3(0f, 3.72f, -4.08f), new Vector3(9.6f, 0.22f, 0.12f), cyanAccentMat, collidable: false);
            CreateLocalBox(bld, "MedBay_CyanStrip_E", new Vector3(5.08f, 3.72f, 0f), new Vector3(0.12f, 0.22f, 7.6f), cyanAccentMat, collidable: false);
            CreateLocalBox(bld, "MedBay_CyanStrip_W", new Vector3(-5.08f, 3.72f, 0f), new Vector3(0.12f, 0.22f, 7.6f), cyanAccentMat, collidable: false);
            // Interior medical cover crates
            CreateLocalBox(bld, "MedBay_Crate_A", new Vector3(-2.4f, 0.65f, 1.4f), new Vector3(2.2f, 1.1f, 1.2f), pbr.GripPanel);
            CreateLocalBox(bld, "MedBay_Crate_B", new Vector3(2.4f, 0.65f, 0.8f), new Vector3(2.0f, 1.1f, 1.2f), pbr.GripPanel);
        }

        private static GameObject CreateLocalBox(
            Transform parent,
            string name,
            Vector3 localPos,
            Vector3 scale,
            Material mat,
            bool collidable = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = scale;
            if (!collidable && go.TryGetComponent(out Collider col))
            {
                col.enabled = false;
            }
            if (go.TryGetComponent(out Renderer r) && mat != null)
            {
                r.sharedMaterial = mat;
            }
            return go;
        }

        private static GameObject CreateLocalRamp(
            Transform parent,
            string name,
            Vector3 localStart,
            Vector3 localEnd,
            float width,
            Material mat)
        {
            Vector3 delta = localEnd - localStart;
            float length = Mathf.Max(0.5f, delta.magnitude);
            Vector3 mid = (localStart + localEnd) * 0.5f;
            GameObject ramp = CreateLocalBox(parent, name, mid, new Vector3(width, 0.25f, length), mat, collidable: true);
            if (delta.sqrMagnitude > 0.001f)
            {
                ramp.transform.localRotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            }
            return ramp;
        }

        private static void BuildExteriorVista(Transform root, float halfSize, PbrZoneLibrary pbr, EnhancedLevelRefs refs)
        {
            var vistaRoot = new GameObject("L1_ExteriorVista").transform;
            vistaRoot.SetParent(root, false);

            Shader unlitShader = TacticalShaderIds.FindUrpUnlitShader();
            var beaconMat = new Material(unlitShader) { name = "L1_VistaBeaconMat" };
            Color amber = new Color(1f, 0.45f, 0.12f, 1f);
            beaconMat.color = amber;
            if (beaconMat.HasProperty(TacticalShaderIds.BaseColor))
            {
                beaconMat.SetColor(TacticalShaderIds.BaseColor, amber);
            }

            Material hullMat = pbr.SteelGraphite;
            Material towerMat = pbr.ConcreteWall;
            int tris = 0;

            float ring = halfSize + 44f;
            Vector3[] towerPositions =
            {
                new Vector3(-ring, 26f, -36f),
                new Vector3(-ring, 32f, 40f),
                new Vector3(ring, 28f, -24f),
                new Vector3(ring, 36f, 46f),
                new Vector3(-30f, 30f, ring),
                new Vector3(36f, 24f, -ring)
            };

            for (int i = 0; i < towerPositions.Length; i++)
            {
                CreateVisualBox(vistaRoot, $"Vista_CoolingTower_{i}", towerPositions[i], new Vector3(18f, towerPositions[i].y * 2f, 18f), towerMat);
                tris += 12;

                // Warning beacon atop each silhouette
                Vector3 tip = towerPositions[i] + new Vector3(0f, towerPositions[i].y + 1.4f, 0f);
                CreateVisualBox(vistaRoot, $"Vista_Beacon_{i}", tip, new Vector3(1.8f, 1.8f, 1.8f), beaconMat);
                tris += 12;
            }

            // 2 orbital gantry crane silhouettes crossing overhead outside skylights
            CreateVisualBox(vistaRoot, "Vista_OrbitalCrane_N", new Vector3(0f, 46f, ring - 14f), new Vector3(130f, 3.2f, 4f), hullMat);
            CreateVisualBox(vistaRoot, "Vista_OrbitalCrane_W", new Vector3(-ring + 14f, 42f, 0f), new Vector3(4f, 3.2f, 120f), hullMat);
            tris += 24;

            refs.ExteriorVistaTriangles = tris;
        }

        private static void BuildAmbientVfx(Transform root)
        {
            var vfxRoot = new GameObject("L1_AmbientVfx").transform;
            vfxRoot.SetParent(root, false);

            Material scorchMat = Resources.Load<Material>("VFX/M_vfx_scorch_decal");
            Material smokeMat = Resources.Load<Material>("VFX/M_vfx_smoke_puff");
            Material sparkMat = Resources.Load<Material>("VFX/M_vfx_spark");

            // Sector 1 breach scorch decals
            if (scorchMat != null)
            {
                CreateScorchDecal(vfxRoot, "L1_Scorch_Entry_1", new Vector3(-48f, 0.04f, -49f), 2.8f, scorchMat);
                CreateScorchDecal(vfxRoot, "L1_Scorch_Entry_2", new Vector3(-41f, 0.04f, -46f), 2.2f, scorchMat);
            }

            // Sector 2 coolant steam wisps over obs_cargo_hazard_01 (-12, 0, -48)
            if (smokeMat != null)
            {
                CreateParticleEmitter(vfxRoot, "L1_Vfx_CargoCoolantSteam", new Vector3(-12f, 0.4f, -48f), smokeMat,
                    maxParticles: 18, emissionRate: 4f, startSize: 2.2f, startSpeed: 1.4f, startColor: new Color(0.65f, 0.85f, 0.92f, 0.35f), lifetime: 3.2f);
                CreateParticleEmitter(vfxRoot, "L1_Vfx_ReactorSmoke", new Vector3(-6f, 6.2f, 36f), smokeMat,
                    maxParticles: 20, emissionRate: 5f, startSize: 2.4f, startSpeed: 1.6f, startColor: new Color(0.42f, 0.72f, 0.82f, 0.30f), lifetime: 2.8f);
            }

            // Sector 4 severed-bridge electric sparks + Sector 5 plasma core vent sparks
            if (sparkMat != null)
            {
                CreateParticleEmitter(vfxRoot, "L1_Vfx_ConduitArcSparks", new Vector3(36f, 8.2f, -2f), sparkMat,
                    maxParticles: 22, emissionRate: 7f, startSize: 0.45f, startSpeed: 4.5f, startColor: new Color(0.45f, 0.88f, 1f, 0.95f), lifetime: 0.85f);
                CreateParticleEmitter(vfxRoot, "L1_Vfx_ReactorVentSparks", new Vector3(-6f, 9.2f, 42f), sparkMat,
                    maxParticles: 24, emissionRate: 8f, startSize: 0.55f, startSpeed: 5.2f, startColor: new Color(1f, 0.58f, 0.18f, 0.95f), lifetime: 0.9f);
            }
        }

        private static void CreateScorchDecal(Transform parent, string name, Vector3 pos, float size, Material mat)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.position = pos;
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(size, size, 1f);
            if (quad.TryGetComponent(out Collider col)) col.enabled = false;
            if (quad.TryGetComponent(out Renderer r)) r.sharedMaterial = mat;
        }

        private static void CreateParticleEmitter(
            Transform parent,
            string name,
            Vector3 pos,
            Material mat,
            int maxParticles,
            float emissionRate,
            float startSize,
            float startSpeed,
            Color startColor,
            float lifetime)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

            ParticleSystem ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = Mathf.Min(24, maxParticles);
            main.startLifetime = lifetime;
            main.startSpeed = startSpeed;
            main.startSize = startSize;
            main.startColor = startColor;

            var emission = ps.emission;
            emission.rateOverTime = emissionRate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.6f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static GameObject CreateVisualBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (go.TryGetComponent(out Collider col))
            {
                col.enabled = false;
            }
            if (go.TryGetComponent(out Renderer r) && mat != null)
            {
                r.sharedMaterial = mat;
            }
            return go;
        }
    }
}
