using System.Collections.Generic;
using System.IO;
using FPS.Core.Match;
using UnityEditor;
using UnityEngine;
using VanguardBreach.View.Integration;

namespace VanguardBreach.Editor
{
    /// <summary>
    /// Data-driven graybox blueprint builders for Phase 3 maps (MAPS_SPEC Sections 5.2, 5.3, 5.4):
    /// - Relay Array (MP_RelayArray / arena_relay, 304 x 240 m, -8 to +24 m)
    /// - Substation Core (MP_SubstationCore / arena_substation, 216 x 200 m, -8 to +16 m)
    /// - Citadel Command Nexus (MP_CitadelNexus / arena_citadel, 280 x 252 m, -8 to +20 m)
    /// </summary>
    public static class Phase3MapsBlueprintBuilder
    {
        public const string RelayBlueprintPath = "Assets/Data/Maps/MP_RelayArray_Blueprint.asset";
        public const string RelayScenePath = "Assets/Scenes/MP_RelayArray.unity";

        public const string SubstationBlueprintPath = "Assets/Data/Maps/MP_SubstationCore_Blueprint.asset";
        public const string SubstationScenePath = "Assets/Scenes/MP_SubstationCore.unity";

        public const string CitadelBlueprintPath = "Assets/Data/Maps/MP_CitadelNexus_Blueprint.asset";
        public const string CitadelScenePath = "Assets/Scenes/MP_CitadelNexus.unity";

        [MenuItem("Tools/Vanguard/Maps/Build Relay Array")]
        public static void BuildRelayArrayMenu() => BuildMap(CreateOrUpdateRelayArrayBlueprint(), RelayScenePath);

        [MenuItem("Tools/Vanguard/Maps/Build Substation Core")]
        public static void BuildSubstationCoreMenu() => BuildMap(CreateOrUpdateSubstationCoreBlueprint(), SubstationScenePath);

        [MenuItem("Tools/Vanguard/Maps/Build Citadel Nexus")]
        public static void BuildCitadelNexusMenu() => BuildMap(CreateOrUpdateCitadelNexusBlueprint(), CitadelScenePath);

        [MenuItem("Tools/Vanguard/Maps/Build All Phase 3 Maps")]
        public static void BuildAllPhase3MapsMenu()
        {
            BuildRelayArrayMenu();
            BuildSubstationCoreMenu();
            BuildCitadelNexusMenu();
        }

        private static void BuildMap(MapBlueprint blueprint, string scenePath)
        {
            MapSceneGenerator.BuildSceneFromBlueprint(blueprint, scenePath, saveScene: true);
            CityCentreBlueprintBuilder.EnsureSceneInBuildSettings(scenePath);
            Debug.Log($"[Phase3MapsBlueprintBuilder] Built '{scenePath}' from '{blueprint.mapId}'.");
        }

        // ==================== 1. RELAY ARRAY (304 x 240 m, -8 to +24 m, Alpha West / Bravo East) ====================
        public static MapBlueprint CreateOrUpdateRelayArrayBlueprint()
        {
            MapBlueprint bp = LoadOrCreate(RelayBlueprintPath);
            ResetLists(bp);

            bp.mapId = "arena_relay";
            bp.displayName = "Relay Array";
            bp.sceneName = "MP_RelayArray";
            bp.worldBoundsCenter = new Vector3(0f, 8f, 0f);
            bp.worldBoundsSize = new Vector3(304f, 40f, 240f);
            bp.minWalkableY = -9f;
            bp.maxWalkableY = 26f;
            bp.walkSpeed = 7.0f;
            bp.sprintSpeed = 9.5f;
            bp.cameraFarClip = 220.0f;
            bp.kitCatalog = LoadOrBuildKitCatalog();
            bp.killVolumeY = -10f;
            bp.hasSoftBoundary = true;
            bp.softBoundaryCenter = new Vector3(0f, 8f, 0f);
            bp.softBoundarySize = new Vector3(312f, 44f, 248f);
            bp.softBoundaryReturnTimeoutSec = 5.0f;

            bp.hasExplicitHomeZones = true;
            bp.alphaHomeZoneMin = new Vector3(-152f, -1f, -52f);
            bp.alphaHomeZoneMax = new Vector3(-88f, 10f, 52f);
            bp.bravoHomeZoneMin = new Vector3(88f, -1f, -52f);
            bp.bravoHomeZoneMax = new Vector3(152f, 10f, 52f);

            bp.zones = new List<MapZoneDef>
            {
                new MapZoneDef { zoneName = "AlphaCompound", center = new Vector3(-120f, 3f, 0f), size = new Vector3(64f, 10f, 104f), minTier = 0, maxTier = 1 },
                new MapZoneDef { zoneName = "BravoCompound", center = new Vector3(120f, 3f, 0f), size = new Vector3(64f, 10f, 104f), minTier = 0, maxTier = 2 },
                new MapZoneDef { zoneName = "WestApproach", center = new Vector3(-66f, 4f, 0f), size = new Vector3(44f, 12f, 104f), minTier = 0, maxTier = 2 },
                new MapZoneDef { zoneName = "EastApproach", center = new Vector3(66f, 4f, 0f), size = new Vector3(44f, 12f, 104f), minTier = 0, maxTier = 2 },
                new MapZoneDef { zoneName = "DishBasin", center = new Vector3(0f, 8f, 0f), size = new Vector3(88f, 12f, 88f), minTier = 2, maxTier = 3 },
                new MapZoneDef { zoneName = "NorthSlope", center = new Vector3(0f, 10f, 60f), size = new Vector3(176f, 10f, 16f), minTier = 2, maxTier = 3 },
                new MapZoneDef { zoneName = "NorthRidge", center = new Vector3(0f, 16f, 94f), size = new Vector3(176f, 16f, 52f), minTier = 3, maxTier = 4 },
                new MapZoneDef { zoneName = "SwitchbackRoad", center = new Vector3(0f, 2f, -70f), size = new Vector3(176f, 8f, 36f), minTier = 0, maxTier = 1 },
                new MapZoneDef { zoneName = "Ravine", center = new Vector3(0f, -4f, -104f), size = new Vector3(304f, 12f, 32f), minTier = -2, maxTier = 1 },
                new MapZoneDef { zoneName = "FibreVault", center = new Vector3(0f, -4f, 0f), size = new Vector3(200f, 6f, 40f), minTier = -1, maxTier = -1 },
                new MapZoneDef { zoneName = "WestDome", center = new Vector3(-126f, 8f, 94f), size = new Vector3(52f, 10f, 52f), minTier = 2, maxTier = 2 },
                new MapZoneDef { zoneName = "EastDome", center = new Vector3(126f, 8f, 94f), size = new Vector3(52f, 10f, 52f), minTier = 2, maxTier = 2 },
                new MapZoneDef { zoneName = "WatchTower", center = new Vector3(0f, 22f, 104f), size = new Vector3(22f, 8f, 22f), minTier = 4, maxTier = 4, isPowerPosition = true },
                new MapZoneDef { zoneName = "DishGantry", center = new Vector3(0f, 14f, 0f), size = new Vector3(24f, 6f, 24f), minTier = 3, maxTier = 3, isPowerPosition = true }
            };

            // Base L0 ground (304 x 240 m) + Fibre Vault L-1 + Ravine L-2
            AddFloor(bp, "L0_MainGround", "WestApproach", new Vector3(0f, -0.5f, 0f), new Vector3(304f, 1f, 240f));
            AddFloor(bp, "L_M1_FibreVault", "FibreVault", new Vector3(0f, -4.5f, 0f), new Vector3(200f, 1f, 40f));
            AddFloor(bp, "L_M2_RavineFloor", "Ravine", new Vector3(0f, -8.5f, -104f), new Vector3(280f, 1f, 28f), hiddenInCore: true);

            // Perimeter walls
            AddWall(bp, "Perimeter_N", "NorthRidge", new Vector3(0f, 8f, 120.5f), new Vector3(306f, 16f, 1f));
            AddWall(bp, "Perimeter_S", "Ravine", new Vector3(0f, 6f, -120.5f), new Vector3(306f, 14f, 1f));
            AddWall(bp, "Perimeter_W", "AlphaCompound", new Vector3(-152.5f, 6f, 0f), new Vector3(1f, 14f, 240f));
            AddWall(bp, "Perimeter_E", "BravoCompound", new Vector3(152.5f, 6f, 0f), new Vector3(1f, 14f, 240f));

            // Symmetric Alpha (West) & Bravo (East) compound walls with 3 exits each (blocks home-to-home LOS)
            AddWall(bp, "AlphaWall_FarN", "AlphaCompound", new Vector3(-88f, 2.5f, 36f), new Vector3(1.5f, 5f, 36f), hiddenInCore: true);
            AddWall(bp, "AlphaWall_Mid", "AlphaCompound", new Vector3(-88f, 2.5f, 0f), new Vector3(1.5f, 5f, 24f), hiddenInCore: true);
            AddWall(bp, "AlphaWall_FarS", "AlphaCompound", new Vector3(-88f, 2.5f, -36f), new Vector3(1.5f, 5f, 36f), hiddenInCore: true);

            AddWall(bp, "BravoWall_FarN", "BravoCompound", new Vector3(88f, 2.5f, 36f), new Vector3(1.5f, 5f, 36f), hiddenInCore: true);
            AddWall(bp, "BravoWall_Mid", "BravoCompound", new Vector3(88f, 2.5f, 0f), new Vector3(1.5f, 5f, 24f), hiddenInCore: true);
            AddWall(bp, "BravoWall_FarS", "BravoCompound", new Vector3(88f, 2.5f, -36f), new Vector3(1.5f, 5f, 36f), hiddenInCore: true);

            // Core home LOS screen walls
            AddWall(bp, "CoreScreen_W", "WestApproach", new Vector3(-36f, 2.2f, 0f), new Vector3(2.0f, 4.4f, 44f));
            AddWall(bp, "CoreScreen_E", "EastApproach", new Vector3(36f, 2.2f, 0f), new Vector3(2.0f, 4.4f, 44f));

            // Phase 4B: Strictly X-mirror-symmetric L0 sightline baffles (Alpha West / Bravo East fairness <= 8%)
            int[] relayBaffleXs = { -76, -56, -28, 28, 56, 76 };
            int[] relayBaffleZs = { -52, -32, 32, 52 };
            for (int ix = 0; ix < relayBaffleXs.Length; ix++)
            {
                int symIx = Mathf.Min(ix, relayBaffleXs.Length - 1 - ix);
                for (int iz = 0; iz < relayBaffleZs.Length; iz++)
                {
                    float bx = relayBaffleXs[ix];
                    float bz = relayBaffleZs[iz];
                    // Keep Core/Full spawn grids clear
                    if (Mathf.Abs(Mathf.Abs(bx) - 64f) < 10f && Mathf.Abs(bz) < 46f) continue;
                    // Keep L1 terrace ramp mouths (X ±48, Z ±24) & DishBasin/Slope ramp mouths clear
                    if (Mathf.Abs(Mathf.Abs(bx) - 48f) < 12f && Mathf.Abs(Mathf.Abs(bz) - 24f) < 10f) continue;
                    if (Mathf.Abs(Mathf.Abs(bx) - 20f) < 10f && Mathf.Abs(bz) > 20f && Mathf.Abs(bz) < 44f) continue;
                    bool outer = Mathf.Abs(bx) > 84f || Mathf.Abs(bz) > 54f;
                    Vector3 sz = ((symIx + iz) % 2 == 0) ? new Vector3(14f, 3.6f, 2.2f) : new Vector3(2.2f, 3.6f, 14f);
                    AddWall(bp, $"RelayBaffle_{ix}_{iz}", bx < 0 ? "WestApproach" : "EastApproach", new Vector3(bx, 1.8f, bz), sz, hiddenInCore: outer);
                }
            }
            AddWall(bp, "RelayDiag_SW", "SwitchbackRoad", new Vector3(-16f, 1.8f, -64f), new Vector3(14f, 3.6f, 2.0f), hiddenInCore: true);
            AddWall(bp, "RelayDiag_SE", "SwitchbackRoad", new Vector3(16f, 1.8f, -64f), new Vector3(14f, 3.6f, 2.0f), hiddenInCore: true);
            AddWall(bp, "RelayDiag_NW", "NorthSlope", new Vector3(-40f, 1.8f, 64f), new Vector3(16f, 3.6f, 2.0f), hiddenInCore: true);
            AddWall(bp, "RelayDiag_NE", "NorthSlope", new Vector3(40f, 1.8f, 64f), new Vector3(16f, 3.6f, 2.0f), hiddenInCore: true);

            // Symmetric upper decks to reach A(0,16,88), B(0,8,0), C(0,4,-80) with equal East/West walking ramps!
            // L1 (+4m): Bridge depot C(0,4,-80) + East/West approach terraces
            AddFloor(bp, "L1_BridgeDepot", "SwitchbackRoad", new Vector3(0f, 3.5f, -80f), new Vector3(34f, 1f, 20f));
            AddRamp(bp, "Ramp_C_West", "SwitchbackRoad", new Vector3(-27f, 0f, -80f), new Vector3(-16f, 4f, -80f), 5f);
            AddRamp(bp, "Ramp_C_East", "SwitchbackRoad", new Vector3(27f, 0f, -80f), new Vector3(16f, 4f, -80f), 5f);

            AddFloor(bp, "L1_WestTerrace", "WestApproach", new Vector3(-48f, 3.5f, 0f), new Vector3(24f, 1f, 28f));
            AddRamp(bp, "Ramp_WTerrace_S", "WestApproach", new Vector3(-48f, 0f, -24f), new Vector3(-48f, 4f, -13f), 5f);
            AddRamp(bp, "Ramp_WTerrace_N", "WestApproach", new Vector3(-48f, 0f, 24f), new Vector3(-48f, 4f, 13f), 5f);

            AddFloor(bp, "L1_EastTerrace", "EastApproach", new Vector3(48f, 3.5f, 0f), new Vector3(24f, 1f, 28f));
            AddRamp(bp, "Ramp_ETerrace_S", "EastApproach", new Vector3(48f, 0f, -24f), new Vector3(48f, 4f, -13f), 5f);
            AddRamp(bp, "Ramp_ETerrace_N", "EastApproach", new Vector3(48f, 0f, 24f), new Vector3(48f, 4f, 13f), 5f);

            // L2 (+8m): Dish Basin B(0,8,0) with symmetric East/West ramps from L1 terraces
            AddFloor(bp, "L2_DishBasin", "DishBasin", new Vector3(0f, 7.5f, 0f), new Vector3(56f, 1f, 48f));
            AddRamp(bp, "Ramp_Dish_W", "DishBasin", new Vector3(-39f, 4f, 0f), new Vector3(-27f, 8f, 0f), 6f);
            AddRamp(bp, "Ramp_Dish_E", "DishBasin", new Vector3(39f, 4f, 0f), new Vector3(27f, 8f, 0f), 6f);
            // West & East Domes (L2)
            AddFloor(bp, "L2_WestDome", "WestDome", new Vector3(-124f, 7.5f, 92f), new Vector3(28f, 1f, 24f), hiddenInCore: true);
            AddFloor(bp, "L2_EastDome", "EastDome", new Vector3(124f, 7.5f, 92f), new Vector3(28f, 1f, 24f), hiddenInCore: true);

            // L3 (+12m): North Slope leading to North Ridge
            AddFloor(bp, "L3_NorthSlope", "NorthSlope", new Vector3(0f, 11.5f, 52f), new Vector3(48f, 1f, 20f));
            AddRamp(bp, "Ramp_Slope_W", "NorthSlope", new Vector3(-20f, 8f, 23f), new Vector3(-20f, 12f, 43f), 5f);
            AddRamp(bp, "Ramp_Slope_E", "NorthSlope", new Vector3(20f, 8f, 23f), new Vector3(20f, 12f, 43f), 5f);

            // L4 (+16m): Radio Shack A(0,16,88) with symmetric East/West ramps from L3
            AddFloor(bp, "L4_RadioShack", "NorthRidge", new Vector3(0f, 15.5f, 88f), new Vector3(40f, 1f, 26f));
            AddRamp(bp, "Ramp_Ridge_W", "NorthRidge", new Vector3(-16f, 12f, 61f), new Vector3(-16f, 16f, 76f), 5f);
            AddRamp(bp, "Ramp_Ridge_E", "NorthRidge", new Vector3(16f, 12f, 61f), new Vector3(16f, 16f, 76f), 5f);

            // Watch Tower cap (+24m power position)
            AddFloor(bp, "L6_WatchTower", "WatchTower", new Vector3(0f, 23.5f, 108f), new Vector3(14f, 1f, 14f));
            AddRamp(bp, "Ramp_Tower_W", "WatchTower", new Vector3(-16f, 16f, 100f), new Vector3(-6f, 24f, 108f), 3.5f);
            AddRamp(bp, "Ramp_Tower_E", "WatchTower", new Vector3(16f, 16f, 100f), new Vector3(6f, 24f, 108f), 3.5f);

            // Core sector barriers (X ±88, Z ±56)
            bp.coreSectorBarriers = new List<MapBoxGeoDef>
            {
                new MapBoxGeoDef { name = "CoreBarrier_N", zoneName = "NorthSlope", position = new Vector3(0f, 4f, 56.5f), size = new Vector3(178f, 8f, 1f), isCoreOnly = true },
                new MapBoxGeoDef { name = "CoreBarrier_S", zoneName = "SwitchbackRoad", position = new Vector3(0f, 4f, -56.5f), size = new Vector3(178f, 8f, 1f), isCoreOnly = true },
                new MapBoxGeoDef { name = "CoreBarrier_W", zoneName = "AlphaCompound", position = new Vector3(-88.5f, 4f, 0f), size = new Vector3(1f, 8f, 114f), isCoreOnly = true },
                new MapBoxGeoDef { name = "CoreBarrier_E", zoneName = "BravoCompound", position = new Vector3(88.5f, 4f, 0f), size = new Vector3(1f, 8f, 114f), isCoreOnly = true }
            };

            // Traversal links
            bp.traversalLinks = new List<MapTraversalLinkDef>
            {
                new MapTraversalLinkDef { name = "Zipline_RidgeToDish_W", type = MapTraversalLinkType.Zipline, start = new Vector3(-12f, 16f, 78f), end = new Vector3(-12f, 8f, 20f), width = 2f, bidirectional = true, prefabId = "shared_zipline_pylon" },
                new MapTraversalLinkDef { name = "Zipline_RidgeToDish_E", type = MapTraversalLinkType.Zipline, start = new Vector3(12f, 16f, 78f), end = new Vector3(12f, 8f, 20f), width = 2f, bidirectional = true, prefabId = "shared_zipline_pylon" },
                new MapTraversalLinkDef { name = "JumpPad_Ravine_W", type = MapTraversalLinkType.JumpPad, start = new Vector3(-40f, -8f, -100f), end = new Vector3(-40f, 0f, -84f), width = 3f, liftVelocity = 9f, prefabId = "shared_jump_pad" },
                new MapTraversalLinkDef { name = "JumpPad_Ravine_E", type = MapTraversalLinkType.JumpPad, start = new Vector3(40f, -8f, -100f), end = new Vector3(40f, 0f, -84f), width = 3f, liftVelocity = 9f, prefabId = "shared_jump_pad" }
            };

            // Phase 4B art dressing (NavMesh-safe, colliders stripped)
            AddProp(bp, "Hero_Dish48m", "DishBasin", new Vector3(0f, 8f, 0f), Vector3.zero, "relay_dish_48m");
            AddProp(bp, "Hero_WatchTower", "WatchTower", new Vector3(0f, 0f, 108f), Vector3.zero, "relay_watch_tower", hiddenInCore: true);
            AddProp(bp, "Hero_CableCar", "NorthRidge", new Vector3(26f, 16f, 88f), Vector3.zero, "relay_cable_car", hiddenInCore: true);
            AddProp(bp, "Relay_Solar_W", "WestApproach", new Vector3(-56f, 0f, -18f), Vector3.zero, "relay_solar_canopy_8m");
            AddProp(bp, "Relay_Solar_E", "EastApproach", new Vector3(56f, 0f, 18f), Vector3.zero, "relay_solar_canopy_8m");
            AddProp(bp, "Relay_Server_W", "WestApproach", new Vector3(-44f, 4f, -8f), Vector3.zero, "relay_server_rack");
            AddProp(bp, "Relay_Server_E", "EastApproach", new Vector3(44f, 4f, 8f), Vector3.zero, "relay_server_rack");
            AddProp(bp, "Relay_Cliff_W", "WestDome", new Vector3(-118f, 0f, 78f), Vector3.zero, "relay_cliff_slab_8m", hiddenInCore: true);
            AddProp(bp, "Relay_Cliff_E", "EastDome", new Vector3(118f, 0f, 78f), Vector3.zero, "relay_cliff_slab_8m", hiddenInCore: true);
            AddProp(bp, "Relay_Catwalk_W", "DishBasin", new Vector3(-28f, 8f, 14f), Vector3.zero, "relay_catwalk_4m");
            AddProp(bp, "Relay_Catwalk_E", "DishBasin", new Vector3(28f, 8f, -14f), Vector3.zero, "relay_catwalk_4m");
            AddProp(bp, "Relay_Shack_A", "NorthRidge", new Vector3(-24f, 16f, 94f), Vector3.zero, "bld_comms_relay_shack", hiddenInCore: true);
            AddProp(bp, "Relay_Shack_Alpha", "AlphaCompound", new Vector3(-124f, 0f, -38f), new Vector3(0f, 90f, 0f), "bld_comms_relay_shack", hiddenInCore: true);

            // Spawns (Alpha West X -108 / -60, Bravo East X +108 / +60)
            var alphaFull = BuildSpawnGrid(new Vector3(-114f, 0f, -24f), new Vector3(-102f, 0f, 24f), 2, 6);
            var bravoFull = BuildSpawnGrid(new Vector3(102f, 0f, -24f), new Vector3(114f, 0f, 24f), 2, 6);
            var alphaFlipFull = BuildSpawnGrid(new Vector3(102f, 0f, -44f), new Vector3(114f, 0f, -30f), 2, 6);
            var bravoFlipFull = BuildSpawnGrid(new Vector3(-114f, 0f, 30f), new Vector3(-102f, 0f, 44f), 2, 6);
            var ffaFull = BuildFfaGrid(40, 128f, 46f, 0f);

            var alphaCore = BuildSpawnGrid(new Vector3(-68f, 0f, -22f), new Vector3(-60f, 0f, 22f), 2, 6);
            var bravoCore = BuildSpawnGrid(new Vector3(60f, 0f, -22f), new Vector3(68f, 0f, 22f), 2, 6);
            var alphaFlipCore = BuildSpawnGrid(new Vector3(60f, 0f, -44f), new Vector3(70f, 0f, -30f), 2, 6);
            var bravoFlipCore = BuildSpawnGrid(new Vector3(-70f, 0f, 30f), new Vector3(-60f, 0f, 44f), 2, 6);
            var ffaCore = BuildFfaGrid(40, 74f, 44f, 0f);

            bp.layoutSpawns = new List<MapBlueprintLayoutSpawns>
            {
                new MapBlueprintLayoutSpawns { layout = MapLayout.Core, alphaHome = alphaCore, bravoHome = bravoCore, alphaFlip = alphaFlipCore, bravoFlip = bravoFlipCore, ffa = ffaCore },
                new MapBlueprintLayoutSpawns { layout = MapLayout.Full, alphaHome = alphaFull, bravoHome = bravoFull, alphaFlip = alphaFlipFull, bravoFlip = bravoFlipFull, ffa = ffaFull },
                new MapBlueprintLayoutSpawns { layout = MapLayout.Warfront, alphaHome = new List<Vector3>(alphaFull), bravoHome = new List<Vector3>(bravoFull), alphaFlip = new List<Vector3>(alphaFlipFull), bravoFlip = new List<Vector3>(bravoFlipFull), ffa = new List<Vector3>(ffaFull) }
            };

            // Objectives (Section 5.2)
            var fullObjs = new List<MapBlueprintObjectiveDef>
            {
                new MapBlueprintObjectiveDef { label = "A", center = new Vector3(0f, 17.5f, 88f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "B", center = new Vector3(0f, 9.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "C", center = new Vector3(0f, 5.5f, -80f), size = new Vector3(10f, 4f, 10f) }
            };
            var coreObjs = new List<MapBlueprintObjectiveDef>
            {
                new MapBlueprintObjectiveDef { label = "A", center = new Vector3(-48f, 5.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "B", center = new Vector3(0f, 9.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "C", center = new Vector3(48f, 5.5f, 0f), size = new Vector3(10f, 4f, 10f) }
            };

            bp.layoutObjectives = new List<MapBlueprintLayoutObjectives>
            {
                new MapBlueprintLayoutObjectives { layout = MapLayout.Core, objectives = coreObjs },
                new MapBlueprintLayoutObjectives { layout = MapLayout.Full, objectives = fullObjs },
                new MapBlueprintLayoutObjectives { layout = MapLayout.Warfront, objectives = new List<MapBlueprintObjectiveDef>(fullObjs) }
            };

            SaveBlueprint(bp);
            return bp;
        }

        // ==================== 2. SUBSTATION CORE (216 x 200 m, -8 to +16 m, Alpha South / Bravo North) ====================
        public static MapBlueprint CreateOrUpdateSubstationCoreBlueprint()
        {
            MapBlueprint bp = LoadOrCreate(SubstationBlueprintPath);
            ResetLists(bp);

            bp.mapId = "arena_substation";
            bp.displayName = "Substation Core";
            bp.sceneName = "MP_SubstationCore";
            bp.worldBoundsCenter = new Vector3(0f, 4f, 0f);
            bp.worldBoundsSize = new Vector3(216f, 32f, 200f);
            bp.minWalkableY = -9f;
            bp.maxWalkableY = 20f;
            bp.walkSpeed = 7.0f;
            bp.sprintSpeed = 9.5f;
            bp.cameraFarClip = 220.0f;
            bp.kitCatalog = LoadOrBuildKitCatalog();
            bp.killVolumeY = -10f;
            bp.hasSoftBoundary = true;
            bp.softBoundaryCenter = new Vector3(0f, 6f, 0f);
            bp.softBoundarySize = new Vector3(224f, 36f, 208f);
            bp.softBoundaryReturnTimeoutSec = 5.0f;

            bp.hasExplicitHomeZones = true;
            bp.alphaHomeZoneMin = new Vector3(-52f, -1f, -100f);
            bp.alphaHomeZoneMax = new Vector3(52f, 6f, -76f);
            bp.bravoHomeZoneMin = new Vector3(-52f, -1f, 76f);
            bp.bravoHomeZoneMax = new Vector3(52f, 6f, 100f);

            bp.zones = new List<MapZoneDef>
            {
                new MapZoneDef { zoneName = "IntakeGatehouse", center = new Vector3(0f, 2f, -88f), size = new Vector3(104f, 8f, 24f), minTier = 0, maxTier = 0 },
                new MapZoneDef { zoneName = "SwitchgearWing", center = new Vector3(0f, 2f, -56f), size = new Vector3(112f, 10f, 40f), minTier = 0, maxTier = 1 },
                new MapZoneDef { zoneName = "TurbineHall", center = new Vector3(0f, 8f, 0f), size = new Vector3(88f, 20f, 72f), minTier = 0, maxTier = 4 },
                new MapZoneDef { zoneName = "FreightLoading", center = new Vector3(-76f, 2f, 0f), size = new Vector3(64f, 10f, 104f), minTier = 0, maxTier = 1 },
                new MapZoneDef { zoneName = "ControlAtrium", center = new Vector3(76f, 2f, 0f), size = new Vector3(64f, 14f, 104f), minTier = -1, maxTier = 2 },
                new MapZoneDef { zoneName = "CapacitorYard", center = new Vector3(0f, 2f, 56f), size = new Vector3(152f, 10f, 40f), minTier = -1, maxTier = 1 },
                new MapZoneDef { zoneName = "NorthGatehouse", center = new Vector3(0f, 2f, 88f), size = new Vector3(104f, 8f, 24f), minTier = 0, maxTier = 0 },
                new MapZoneDef { zoneName = "PumpHouseSouth", center = new Vector3(-82f, 2f, -76f), size = new Vector3(52f, 10f, 48f), minTier = -1, maxTier = 1 },
                new MapZoneDef { zoneName = "CoolingTowersNorth", center = new Vector3(82f, 6f, 76f), size = new Vector3(32f, 16f, 48f), minTier = 0, maxTier = 3 },
                new MapZoneDef { zoneName = "CoolingTunnels", center = new Vector3(0f, -6f, 0f), size = new Vector3(120f, 6f, 120f), minTier = -2, maxTier = -2 },
                new MapZoneDef { zoneName = "BridgeCrane", center = new Vector3(0f, 17f, 0f), size = new Vector3(24f, 6f, 16f), minTier = 4, maxTier = 4, isPowerPosition = true },
                new MapZoneDef { zoneName = "ControlRoom", center = new Vector3(76f, 9f, 0f), size = new Vector3(22f, 6f, 22f), minTier = 2, maxTier = 2, isPowerPosition = true }
            };

            // Ground L0 split cleanly around Battery Vault pit (X 68..96, Z -22..22) so ramps never intersect slabs
            AddFloor(bp, "L0_Main", "TurbineHall", new Vector3(-20f, -0.5f, 0f), new Vector3(176f, 1f, 200f));
            AddFloor(bp, "L0_East_S", "ControlAtrium", new Vector3(88f, -0.5f, -61f), new Vector3(40f, 1f, 78f));
            AddFloor(bp, "L0_East_N", "ControlAtrium", new Vector3(88f, -0.5f, 61f), new Vector3(40f, 1f, 78f));
            AddFloor(bp, "L0_East_Lip", "ControlAtrium", new Vector3(102f, -0.5f, 0f), new Vector3(12f, 1f, 44f));
            AddFloor(bp, "L_M1_BatteryVault", "ControlAtrium", new Vector3(82f, -4.5f, 0f), new Vector3(28f, 1f, 24f));
            AddRamp(bp, "Ramp_Vault_S", "ControlAtrium", new Vector3(76f, 0f, -22.5f), new Vector3(76f, -4f, -11.5f), 8f);
            AddRamp(bp, "Ramp_Vault_N", "ControlAtrium", new Vector3(76f, 0f, 22.5f), new Vector3(76f, -4f, 11.5f), 8f);
            AddFloor(bp, "L_M2_CoolingTunnels", "CoolingTunnels", new Vector3(0f, -8.5f, 0f), new Vector3(112f, 1f, 112f));

            // Perimeter walls
            AddWall(bp, "Perimeter_N", "NorthGatehouse", new Vector3(0f, 6f, 100.5f), new Vector3(218f, 12f, 1f));
            AddWall(bp, "Perimeter_S", "IntakeGatehouse", new Vector3(0f, 6f, -100.5f), new Vector3(218f, 12f, 1f));
            AddWall(bp, "Perimeter_W", "FreightLoading", new Vector3(-108.5f, 6f, 0f), new Vector3(1f, 12f, 200f));
            AddWall(bp, "Perimeter_E", "ControlAtrium", new Vector3(108.5f, 6f, 0f), new Vector3(1f, 12f, 200f));

            // Symmetric Alpha (South) & Bravo (North) gatehouse walls (3 blast door exits)
            AddWall(bp, "AlphaGate_W", "IntakeGatehouse", new Vector3(-68f, 2.5f, -76f), new Vector3(76f, 5f, 1.5f), hiddenInCore: true);
            AddWall(bp, "AlphaGate_MidW", "IntakeGatehouse", new Vector3(-16f, 2.5f, -76f), new Vector3(16f, 5f, 1.5f), hiddenInCore: true);
            AddWall(bp, "AlphaGate_MidE", "IntakeGatehouse", new Vector3(16f, 2.5f, -76f), new Vector3(16f, 5f, 1.5f), hiddenInCore: true);
            AddWall(bp, "AlphaGate_E", "IntakeGatehouse", new Vector3(68f, 2.5f, -76f), new Vector3(76f, 5f, 1.5f), hiddenInCore: true);

            AddWall(bp, "BravoGate_W", "NorthGatehouse", new Vector3(-68f, 2.5f, 76f), new Vector3(76f, 5f, 1.5f), hiddenInCore: true);
            AddWall(bp, "BravoGate_MidW", "NorthGatehouse", new Vector3(-16f, 2.5f, 76f), new Vector3(16f, 5f, 1.5f), hiddenInCore: true);
            AddWall(bp, "BravoGate_MidE", "NorthGatehouse", new Vector3(16f, 2.5f, 76f), new Vector3(16f, 5f, 76f > 0 ? 1.5f : 1.5f), hiddenInCore: true);
            AddWall(bp, "BravoGate_E", "NorthGatehouse", new Vector3(68f, 2.5f, 76f), new Vector3(76f, 5f, 1.5f), hiddenInCore: true);

            // Core home LOS blockers + twin reactor columns + gatehouse exit baffles
            AddWall(bp, "Screen_S", "SwitchgearWing", new Vector3(0f, 2f, -32f), new Vector3(44f, 4f, 2f));
            AddWall(bp, "Screen_N", "CapacitorYard", new Vector3(0f, 2f, 32f), new Vector3(44f, 4f, 2f));
            AddWall(bp, "GateBaffle_SW", "SwitchgearWing", new Vector3(-28f, 2.2f, -68f), new Vector3(12f, 4.4f, 2f));
            AddWall(bp, "GateBaffle_SE", "SwitchgearWing", new Vector3(28f, 2.2f, -68f), new Vector3(12f, 4.4f, 2f));
            AddWall(bp, "GateBaffle_NW", "CapacitorYard", new Vector3(-28f, 2.2f, 68f), new Vector3(12f, 4.4f, 2f));
            AddWall(bp, "GateBaffle_NE", "CapacitorYard", new Vector3(28f, 2.2f, 68f), new Vector3(12f, 4.4f, 2f));
            AddWall(bp, "Reactor_Col_W", "TurbineHall", new Vector3(-14f, 6f, 0f), new Vector3(4f, 12f, 4f));
            AddWall(bp, "Reactor_Col_E", "TurbineHall", new Vector3(14f, 6f, 0f), new Vector3(4f, 12f, 4f));

            // Phase 4B: Symmetric L0 sightline baffles (close-quarters substation dividers <40m)
            int[] subBaffleXs = { -52, -26, 26, 52 };
            int[] subBaffleZs = { -46, -20, 20, 46 };
            for (int ix = 0; ix < subBaffleXs.Length; ix++)
            {
                for (int iz = 0; iz < subBaffleZs.Length; iz++)
                {
                    float bx = subBaffleXs[ix];
                    float bz = subBaffleZs[iz];
                    // Keep Core home spawn pads clear
                    if (Mathf.Abs(bx) < 26f && Mathf.Abs(Mathf.Abs(bz) - 56f) < 9f) continue;
                    // Keep Vault pit ramps clear
                    if (bx > 62f && Mathf.Abs(bz) < 26f) continue;
                    Vector3 sz = ((ix + iz) % 2 == 0) ? new Vector3(12f, 3.6f, 2.0f) : new Vector3(2.0f, 3.6f, 12f);
                    string zn = bz < -32f ? "SwitchgearWing" : (bz > 32f ? "CapacitorYard" : (bx < 0f ? "FreightLoading" : "ControlAtrium"));
                    AddWall(bp, $"SubBaffle_{ix}_{iz}", zn, new Vector3(bx, 1.8f, bz), sz);
                }
            }
            AddWall(bp, "SubFlank_W", "FreightLoading", new Vector3(-84f, 1.8f, -32f), new Vector3(14f, 3.6f, 2.0f), hiddenInCore: true);
            AddWall(bp, "SubFlank_E", "ControlAtrium", new Vector3(84f, 1.8f, 32f), new Vector3(14f, 3.6f, 2.0f), hiddenInCore: true);

            // Turbine Hall tiered catwalks up to Bridge Crane (L4) + Control Room (L2)
            AddFloor(bp, "L1_Catwalk", "TurbineHall", new Vector3(0f, 3.5f, 0f), new Vector3(38f, 1f, 30f));
            AddRamp(bp, "Turbine_Ramp01_W", "TurbineHall", new Vector3(-29f, 0f, 0f), new Vector3(-18f, 4f, 0f), 4.5f);
            AddRamp(bp, "Turbine_Ramp01_E", "TurbineHall", new Vector3(29f, 0f, 0f), new Vector3(18f, 4f, 0f), 4.5f);

            AddFloor(bp, "L2_Catwalk", "TurbineHall", new Vector3(0f, 7.5f, 0f), new Vector3(32f, 1f, 24f));
            AddRamp(bp, "Turbine_Ramp12_S", "TurbineHall", new Vector3(-12f, 4f, -15f), new Vector3(-12f, 8f, -5f), 4f);
            AddRamp(bp, "Turbine_Ramp12_N", "TurbineHall", new Vector3(12f, 4f, 15f), new Vector3(12f, 8f, 5f), 4f);

            AddFloor(bp, "L3_Gallery", "TurbineHall", new Vector3(0f, 11.5f, 0f), new Vector3(26f, 1f, 18f));
            AddRamp(bp, "Turbine_Ramp23_W", "TurbineHall", new Vector3(-16f, 8f, 0f), new Vector3(-8f, 12f, 0f), 4f);
            AddRamp(bp, "Turbine_Ramp23_E", "TurbineHall", new Vector3(16f, 8f, 0f), new Vector3(8f, 12f, 0f), 4f);

            AddFloor(bp, "L4_BridgeCrane", "BridgeCrane", new Vector3(0f, 15.5f, 0f), new Vector3(20f, 1f, 12f));
            AddRamp(bp, "Turbine_Ramp34_S", "BridgeCrane", new Vector3(0f, 12f, -9f), new Vector3(0f, 16f, -2f), 3.5f);
            AddRamp(bp, "Turbine_Ramp34_N", "BridgeCrane", new Vector3(0f, 12f, 9f), new Vector3(0f, 16f, 2f), 3.5f);

            // Core sector barriers (X ±76, Z ±64)
            bp.coreSectorBarriers = new List<MapBoxGeoDef>
            {
                new MapBoxGeoDef { name = "CoreBarrier_N", zoneName = "CapacitorYard", position = new Vector3(0f, 4f, 64.5f), size = new Vector3(154f, 8f, 1f), isCoreOnly = true },
                new MapBoxGeoDef { name = "CoreBarrier_S", zoneName = "SwitchgearWing", position = new Vector3(0f, 4f, -64.5f), size = new Vector3(154f, 8f, 1f), isCoreOnly = true },
                new MapBoxGeoDef { name = "CoreBarrier_W", zoneName = "FreightLoading", position = new Vector3(-76.5f, 4f, 0f), size = new Vector3(1f, 8f, 130f), isCoreOnly = true },
                new MapBoxGeoDef { name = "CoreBarrier_E", zoneName = "ControlAtrium", position = new Vector3(76.5f, 4f, 0f), size = new Vector3(1f, 8f, 130f), isCoreOnly = true }
            };

            bp.traversalLinks = new List<MapTraversalLinkDef>
            {
                new MapTraversalLinkDef { name = "JumpPad_Tunnel_W", type = MapTraversalLinkType.JumpPad, start = new Vector3(-40f, -8f, 0f), end = new Vector3(-40f, 4f, 0f), width = 3f, liftVelocity = 9f, prefabId = "shared_jump_pad" },
                new MapTraversalLinkDef { name = "JumpPad_Tunnel_E", type = MapTraversalLinkType.JumpPad, start = new Vector3(40f, -8f, 0f), end = new Vector3(40f, 4f, 0f), width = 3f, liftVelocity = 9f, prefabId = "shared_jump_pad" },
                new MapTraversalLinkDef { name = "Tether_Reactor_W", type = MapTraversalLinkType.TetherAnchor, start = new Vector3(-16f, 0f, -8f), end = new Vector3(-14f, 12f, -4f), width = 1.5f, bidirectional = true, prefabId = "shared_tether_anchor" },
                new MapTraversalLinkDef { name = "Tether_Reactor_E", type = MapTraversalLinkType.TetherAnchor, start = new Vector3(16f, 0f, 8f), end = new Vector3(14f, 12f, 4f), width = 1.5f, bidirectional = true, prefabId = "shared_tether_anchor" }
            };

            // Phase 4B Substation art dressing (NavMesh-safe, colliders stripped)
            AddProp(bp, "Hero_ReactorCol_W", "TurbineHall", new Vector3(-14f, 0f, 0f), Vector3.zero, "sub_reactor_column");
            AddProp(bp, "Hero_ReactorCol_E", "TurbineHall", new Vector3(14f, 0f, 0f), Vector3.zero, "sub_reactor_column");
            AddProp(bp, "Hero_Turbine_S", "TurbineHall", new Vector3(0f, 0f, -18f), Vector3.zero, "sub_turbine_unit");
            AddProp(bp, "Hero_Turbine_N", "TurbineHall", new Vector3(0f, 0f, 18f), Vector3.zero, "sub_turbine_unit");
            AddProp(bp, "Hero_BridgeCrane", "BridgeCrane", new Vector3(0f, 16f, 0f), Vector3.zero, "sub_bridge_crane");
            AddProp(bp, "Sub_Pipe_W", "FreightLoading", new Vector3(-62f, 0f, -16f), new Vector3(0f, 90f, 0f), "sub_pipe_run_8m");
            AddProp(bp, "Sub_Pipe_E", "ControlAtrium", new Vector3(62f, 0f, 16f), new Vector3(0f, 90f, 0f), "sub_pipe_run_8m");
            AddProp(bp, "Sub_Switchgear_S", "SwitchgearWing", new Vector3(-16f, 0f, -44f), Vector3.zero, "sub_switchgear_cabinet");
            AddProp(bp, "Sub_Switchgear_N", "CapacitorYard", new Vector3(16f, 0f, 44f), Vector3.zero, "sub_switchgear_cabinet");
            AddProp(bp, "Sub_Grating_W", "TurbineHall", new Vector3(-12f, 4f, 8f), Vector3.zero, "sub_grating_4m");
            AddProp(bp, "Sub_Grating_E", "TurbineHall", new Vector3(12f, 4f, -8f), Vector3.zero, "sub_grating_4m");
            AddProp(bp, "Sub_Insulator_NW", "CapacitorYard", new Vector3(-28f, 0f, 44f), Vector3.zero, "sub_insulator_stack");
            AddProp(bp, "Sub_Insulator_NE", "CapacitorYard", new Vector3(28f, 0f, 44f), Vector3.zero, "sub_insulator_stack");
            AddProp(bp, "Sub_Container_1", "FreightLoading", new Vector3(-92f, 0f, 12f), Vector3.zero, "env_cargo_container", hiddenInCore: true);

            var alphaFull = BuildSpawnGrid(new Vector3(-28f, 0f, -94f), new Vector3(28f, 0f, -82f), 6, 2);
            var bravoFull = BuildSpawnGrid(new Vector3(-28f, 0f, 82f), new Vector3(28f, 0f, 94f), 6, 2);
            var alphaFlipFull = BuildSpawnGrid(new Vector3(-44f, 0f, 82f), new Vector3(-24f, 0f, 94f), 6, 2);
            var bravoFlipFull = BuildSpawnGrid(new Vector3(24f, 0f, -94f), new Vector3(44f, 0f, -82f), 6, 2);
            var ffaFull = BuildFfaGrid(40, 62f, 80f, 0f);

            var alphaCore = BuildSpawnGrid(new Vector3(-22f, 0f, -59f), new Vector3(22f, 0f, -53f), 6, 2);
            var bravoCore = BuildSpawnGrid(new Vector3(-22f, 0f, 53f), new Vector3(22f, 0f, 59f), 6, 2);
            var alphaFlipCore = BuildSpawnGrid(new Vector3(-54f, 0f, 52f), new Vector3(-32f, 0f, 58f), 6, 2);
            var bravoFlipCore = BuildSpawnGrid(new Vector3(32f, 0f, -58f), new Vector3(54f, 0f, -52f), 6, 2);
            var ffaCore = BuildFfaGrid(40, 56f, 50f, 0f);

            bp.layoutSpawns = new List<MapBlueprintLayoutSpawns>
            {
                new MapBlueprintLayoutSpawns { layout = MapLayout.Core, alphaHome = alphaCore, bravoHome = bravoCore, alphaFlip = alphaFlipCore, bravoFlip = bravoFlipCore, ffa = ffaCore },
                new MapBlueprintLayoutSpawns { layout = MapLayout.Full, alphaHome = alphaFull, bravoHome = bravoFull, alphaFlip = alphaFlipFull, bravoFlip = bravoFlipFull, ffa = ffaFull },
                new MapBlueprintLayoutSpawns { layout = MapLayout.Warfront, alphaHome = new List<Vector3>(alphaFull), bravoHome = new List<Vector3>(bravoFull), alphaFlip = new List<Vector3>(alphaFlipFull), bravoFlip = new List<Vector3>(bravoFlipFull), ffa = new List<Vector3>(ffaFull) }
            };

            var fullObjs = new List<MapBlueprintObjectiveDef>
            {
                new MapBlueprintObjectiveDef { label = "A", center = new Vector3(-76f, 1.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "B", center = new Vector3(0f, 1.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "C", center = new Vector3(76f, -2.5f, 0f), size = new Vector3(10f, 4f, 10f) }
            };
            var coreObjs = new List<MapBlueprintObjectiveDef>
            {
                new MapBlueprintObjectiveDef { label = "A", center = new Vector3(-60f, 1.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "B", center = new Vector3(0f, 1.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "C", center = new Vector3(60f, 1.5f, 0f), size = new Vector3(10f, 4f, 10f) }
            };

            bp.layoutObjectives = new List<MapBlueprintLayoutObjectives>
            {
                new MapBlueprintLayoutObjectives { layout = MapLayout.Core, objectives = coreObjs },
                new MapBlueprintLayoutObjectives { layout = MapLayout.Full, objectives = fullObjs },
                new MapBlueprintLayoutObjectives { layout = MapLayout.Warfront, objectives = new List<MapBlueprintObjectiveDef>(fullObjs) }
            };

            SaveBlueprint(bp);
            return bp;
        }

        // ==================== 3. CITADEL COMMAND NEXUS (280 x 252 m, -8 to +20 m, Alpha South / Bravo North) ====================
        public static MapBlueprint CreateOrUpdateCitadelNexusBlueprint()
        {
            MapBlueprint bp = LoadOrCreate(CitadelBlueprintPath);
            ResetLists(bp);

            bp.mapId = "arena_citadel";
            bp.displayName = "Citadel Command Nexus";
            bp.sceneName = "MP_CitadelNexus";
            bp.worldBoundsCenter = new Vector3(0f, 6f, 0f);
            bp.worldBoundsSize = new Vector3(280f, 36f, 252f);
            bp.minWalkableY = -9f;
            bp.maxWalkableY = 22f;
            bp.walkSpeed = 7.0f;
            bp.sprintSpeed = 9.5f;
            bp.cameraFarClip = 220.0f;
            bp.kitCatalog = LoadOrBuildKitCatalog();
            bp.killVolumeY = -10f;
            bp.hasSoftBoundary = true;
            bp.softBoundaryCenter = new Vector3(0f, 6f, 0f);
            bp.softBoundarySize = new Vector3(288f, 40f, 260f);
            bp.softBoundaryReturnTimeoutSec = 5.0f;

            bp.hasExplicitHomeZones = true;
            bp.alphaHomeZoneMin = new Vector3(-64f, -1f, -126f);
            bp.alphaHomeZoneMax = new Vector3(64f, 6f, -98f);
            bp.bravoHomeZoneMin = new Vector3(-64f, -1f, 98f);
            bp.bravoHomeZoneMax = new Vector3(64f, 6f, 126f);

            bp.zones = new List<MapZoneDef>
            {
                new MapZoneDef { zoneName = "SouthRearCourt", center = new Vector3(0f, 2f, -112f), size = new Vector3(128f, 8f, 28f), minTier = 0, maxTier = 0 },
                new MapZoneDef { zoneName = "ArrivalCourt", center = new Vector3(0f, 2f, -71f), size = new Vector3(128f, 10f, 54f), minTier = 0, maxTier = 1 },
                new MapZoneDef { zoneName = "GrandAtrium", center = new Vector3(0f, -1f, 0f), size = new Vector3(104f, 10f, 88f), minTier = -1, maxTier = 0 },
                new MapZoneDef { zoneName = "WestCommandWing", center = new Vector3(-84f, 6f, 0f), size = new Vector3(64f, 18f, 112f), minTier = 0, maxTier = 3 },
                new MapZoneDef { zoneName = "EastCommandWing", center = new Vector3(84f, 6f, 0f), size = new Vector3(64f, 18f, 112f), minTier = 0, maxTier = 3 },
                new MapZoneDef { zoneName = "SpireGatehouse", center = new Vector3(0f, 8f, 71f), size = new Vector3(128f, 24f, 54f), minTier = 0, maxTier = 4 },
                new MapZoneDef { zoneName = "NorthRearCourt", center = new Vector3(0f, 2f, 112f), size = new Vector3(128f, 8f, 28f), minTier = 0, maxTier = 0 },
                new MapZoneDef { zoneName = "Colonnades", center = new Vector3(128f, 2f, 0f), size = new Vector3(24f, 10f, 200f), minTier = 0, maxTier = 1 },
                new MapZoneDef { zoneName = "FourGardens", center = new Vector3(90f, 2f, 78f), size = new Vector3(52f, 10f, 44f), minTier = 0, maxTier = 1 },
                new MapZoneDef { zoneName = "Motorpool", center = new Vector3(0f, -6f, 0f), size = new Vector3(152f, 6f, 76f), minTier = -2, maxTier = -2 },
                new MapZoneDef { zoneName = "SpireOverlook", center = new Vector3(0f, 17f, 68f), size = new Vector3(32f, 8f, 24f), minTier = 4, maxTier = 4, isPowerPosition = true },
                new MapZoneDef { zoneName = "WarRoomBalcony", center = new Vector3(-84f, 13f, 0f), size = new Vector3(24f, 6f, 36f), minTier = 3, maxTier = 3, isPowerPosition = true }
            };

            // L0 split around sunken Grand Atrium (X -28..28, Z -24..24)
            AddFloor(bp, "L0_South", "ArrivalCourt", new Vector3(0f, -0.5f, -75f), new Vector3(280f, 1f, 102f));
            AddFloor(bp, "L0_North", "SpireGatehouse", new Vector3(0f, -0.5f, 75f), new Vector3(280f, 1f, 102f));
            AddFloor(bp, "L0_West", "WestCommandWing", new Vector3(-84f, -0.5f, 0f), new Vector3(112f, 1f, 48f));
            AddFloor(bp, "L0_East", "EastCommandWing", new Vector3(84f, -0.5f, 0f), new Vector3(112f, 1f, 48f));

            // L-1 Grand Atrium (B(0,-4,0)) + 4 symmetric ramps
            AddFloor(bp, "L_M1_GrandAtrium", "GrandAtrium", new Vector3(0f, -4.5f, 0f), new Vector3(56f, 1f, 48f));
            AddRamp(bp, "AtriumRamp_S", "GrandAtrium", new Vector3(0f, 0f, -24.5f), new Vector3(0f, -4f, -14.5f), 8f);
            AddRamp(bp, "AtriumRamp_N", "GrandAtrium", new Vector3(0f, 0f, 24.5f), new Vector3(0f, -4f, 14.5f), 8f);
            AddRamp(bp, "AtriumRamp_W", "GrandAtrium", new Vector3(-28.5f, 0f, 0f), new Vector3(-18.5f, -4f, 0f), 8f);
            AddRamp(bp, "AtriumRamp_E", "GrandAtrium", new Vector3(28.5f, 0f, 0f), new Vector3(18.5f, -4f, 0f), 8f);

            // L-2 Motorpool
            AddFloor(bp, "L_M2_Motorpool", "Motorpool", new Vector3(0f, -8.5f, 0f), new Vector3(152f, 1f, 76f));

            // Perimeter walls
            AddWall(bp, "Perimeter_N", "NorthRearCourt", new Vector3(0f, 6f, 126.5f), new Vector3(282f, 12f, 1f));
            AddWall(bp, "Perimeter_S", "SouthRearCourt", new Vector3(0f, 6f, -126.5f), new Vector3(282f, 12f, 1f));
            AddWall(bp, "Perimeter_W", "Colonnades", new Vector3(-140.5f, 6f, 0f), new Vector3(1f, 12f, 252f));
            AddWall(bp, "Perimeter_E", "Colonnades", new Vector3(140.5f, 6f, 0f), new Vector3(1f, 12f, 252f));

            // Symmetric Alpha (South) & Bravo (North) home walls with 3 exits
            AddWall(bp, "AlphaWall_W", "SouthRearCourt", new Vector3(-92f, 2.5f, -98f), new Vector3(96f, 5f, 1.5f), hiddenInCore: true);
            AddWall(bp, "AlphaWall_MidW", "SouthRearCourt", new Vector3(-20f, 2.5f, -98f), new Vector3(20f, 5f, 1.5f), hiddenInCore: true);
            AddWall(bp, "AlphaWall_MidE", "SouthRearCourt", new Vector3(20f, 2.5f, -98f), new Vector3(20f, 5f, 1.5f), hiddenInCore: true);
            AddWall(bp, "AlphaWall_E", "SouthRearCourt", new Vector3(92f, 2.5f, -98f), new Vector3(96f, 5f, 1.5f), hiddenInCore: true);

            AddWall(bp, "BravoWall_W", "NorthRearCourt", new Vector3(-92f, 2.5f, 98f), new Vector3(96f, 5f, 1.5f), hiddenInCore: true);
            AddWall(bp, "BravoWall_MidW", "NorthRearCourt", new Vector3(-20f, 2.5f, 98f), new Vector3(20f, 5f, 1.5f), hiddenInCore: true);
            AddWall(bp, "BravoWall_MidE", "NorthRearCourt", new Vector3(20f, 2.5f, 98f), new Vector3(20f, 5f, 1.5f), hiddenInCore: true);
            AddWall(bp, "BravoWall_E", "NorthRearCourt", new Vector3(92f, 2.5f, 98f), new Vector3(96f, 5f, 1.5f), hiddenInCore: true);

            // Core home LOS screens
            AddWall(bp, "Screen_S", "ArrivalCourt", new Vector3(0f, 2f, -34f), new Vector3(48f, 4f, 2f));
            AddWall(bp, "Screen_N", "SpireGatehouse", new Vector3(0f, 2f, 34f), new Vector3(48f, 4f, 2f));

            // Phase 4B: Symmetric L0 sightline baffles across ArrivalCourt, SpireGatehouse, wings & gardens
            int[] citBaffleXs = { -60, -34, 34, 60 };
            int[] citBaffleZs = { -52, -26, 26, 52 };
            for (int ix = 0; ix < citBaffleXs.Length; ix++)
            {
                for (int iz = 0; iz < citBaffleZs.Length; iz++)
                {
                    float bx = citBaffleXs[ix];
                    float bz = citBaffleZs[iz];
                    // Keep Core home spawn pads clear
                    if (Mathf.Abs(bx) < 26f && Mathf.Abs(Mathf.Abs(bz) - 59f) < 8f) continue;
                    // Keep sunken Grand Atrium opening clear
                    if (Mathf.Abs(bx) < 32f && Mathf.Abs(bz) < 28f) continue;
                    Vector3 sz = ((ix + iz) % 2 == 0) ? new Vector3(14f, 3.6f, 2.2f) : new Vector3(2.2f, 3.6f, 14f);
                    string zn = bz < -34f ? "ArrivalCourt" : (bz > 34f ? "SpireGatehouse" : (bx < 0f ? "WestCommandWing" : "EastCommandWing"));
                    AddWall(bp, $"CitBaffle_{ix}_{iz}", zn, new Vector3(bx, 1.8f, bz), sz);
                }
            }
            AddWall(bp, "CitGarden_SW", "ArrivalCourt", new Vector3(-96f, 2.0f, -68f), new Vector3(16f, 4.0f, 2.2f), hiddenInCore: true);
            AddWall(bp, "CitGarden_SE", "ArrivalCourt", new Vector3(96f, 2.0f, -68f), new Vector3(16f, 4.0f, 2.2f), hiddenInCore: true);
            AddWall(bp, "CitGarden_NW", "FourGardens", new Vector3(-96f, 2.0f, 68f), new Vector3(16f, 4.0f, 2.2f), hiddenInCore: true);
            AddWall(bp, "CitGarden_NE", "FourGardens", new Vector3(96f, 2.0f, 68f), new Vector3(16f, 4.0f, 2.2f), hiddenInCore: true);

            // Multi-tier Command Wings & Spire (L1, L2, L3, L4 — ≥2 walking routes each)
            AddFloor(bp, "WestWing_L1", "WestCommandWing", new Vector3(-84f, 3.5f, 0f), new Vector3(36f, 1f, 36f));
            AddRamp(bp, "WestWing_Ramp01_S", "WestCommandWing", new Vector3(-84f, 0f, -29f), new Vector3(-84f, 4f, -18f), 5f);
            AddRamp(bp, "WestWing_Ramp01_N", "WestCommandWing", new Vector3(-84f, 0f, 29f), new Vector3(-84f, 4f, 18f), 5f);

            AddFloor(bp, "EastWing_L1", "EastCommandWing", new Vector3(84f, 3.5f, 0f), new Vector3(36f, 1f, 36f));
            AddRamp(bp, "EastWing_Ramp01_S", "EastCommandWing", new Vector3(84f, 0f, -29f), new Vector3(84f, 4f, -18f), 5f);
            AddRamp(bp, "EastWing_Ramp01_N", "EastCommandWing", new Vector3(84f, 0f, 29f), new Vector3(84f, 4f, 18f), 5f);

            AddFloor(bp, "WestWing_L2", "WestCommandWing", new Vector3(-84f, 7.5f, 0f), new Vector3(28f, 1f, 28f));
            AddRamp(bp, "WestWing_Ramp12_S", "WestCommandWing", new Vector3(-92f, 4f, -17f), new Vector3(-92f, 8f, -6f), 4f);
            AddRamp(bp, "WestWing_Ramp12_N", "WestCommandWing", new Vector3(-76f, 4f, 17f), new Vector3(-76f, 8f, 6f), 4f);

            AddFloor(bp, "EastWing_L2", "EastCommandWing", new Vector3(84f, 7.5f, 0f), new Vector3(28f, 1f, 28f));
            AddRamp(bp, "EastWing_Ramp12_S", "EastCommandWing", new Vector3(92f, 4f, -17f), new Vector3(92f, 8f, -6f), 4f);
            AddRamp(bp, "EastWing_Ramp12_N", "EastCommandWing", new Vector3(76f, 4f, 17f), new Vector3(76f, 8f, 6f), 4f);

            AddFloor(bp, "WarRoom_Balcony_L3", "WarRoomBalcony", new Vector3(-84f, 11.5f, 0f), new Vector3(22f, 1f, 22f));
            AddRamp(bp, "WestWing_Ramp23_S", "WarRoomBalcony", new Vector3(-84f, 8f, -13f), new Vector3(-84f, 12f, -3f), 4f);
            AddRamp(bp, "WestWing_Ramp23_N", "WarRoomBalcony", new Vector3(-84f, 8f, 13f), new Vector3(-84f, 12f, 3f), 4f);

            AddFloor(bp, "Spire_L3", "SpireGatehouse", new Vector3(0f, 11.5f, 68f), new Vector3(32f, 1f, 24f));
            AddFloor(bp, "Spire_Overlook_L4", "SpireOverlook", new Vector3(0f, 15.5f, 68f), new Vector3(24f, 1f, 18f));
            AddRamp(bp, "Spire_Ramp34_W", "SpireOverlook", new Vector3(-15f, 12f, 68f), new Vector3(-8f, 16f, 68f), 4f);
            AddRamp(bp, "Spire_Ramp34_E", "SpireOverlook", new Vector3(15f, 12f, 68f), new Vector3(8f, 16f, 68f), 4f);

            // Core sector barriers (X ±88, Z ±64)
            bp.coreSectorBarriers = new List<MapBoxGeoDef>
            {
                new MapBoxGeoDef { name = "CoreBarrier_N", zoneName = "SpireGatehouse", position = new Vector3(0f, 4f, 64.5f), size = new Vector3(178f, 8f, 1f), isCoreOnly = true },
                new MapBoxGeoDef { name = "CoreBarrier_S", zoneName = "ArrivalCourt", position = new Vector3(0f, 4f, -64.5f), size = new Vector3(178f, 8f, 1f), isCoreOnly = true },
                new MapBoxGeoDef { name = "CoreBarrier_W", zoneName = "WestCommandWing", position = new Vector3(-88.5f, 4f, 0f), size = new Vector3(1f, 8f, 130f), isCoreOnly = true },
                new MapBoxGeoDef { name = "CoreBarrier_E", zoneName = "EastCommandWing", position = new Vector3(88.5f, 4f, 0f), size = new Vector3(1f, 8f, 130f), isCoreOnly = true }
            };

            bp.traversalLinks = new List<MapTraversalLinkDef>
            {
                new MapTraversalLinkDef { name = "JumpPad_Motorpool_W", type = MapTraversalLinkType.JumpPad, start = new Vector3(-40f, -8f, -12f), end = new Vector3(-40f, 0f, -24f), width = 3f, liftVelocity = 9f, prefabId = "shared_jump_pad" },
                new MapTraversalLinkDef { name = "JumpPad_Motorpool_E", type = MapTraversalLinkType.JumpPad, start = new Vector3(40f, -8f, 12f), end = new Vector3(40f, 0f, 24f), width = 3f, liftVelocity = 9f, prefabId = "shared_jump_pad" },
                new MapTraversalLinkDef { name = "Zipline_SpireToWestRoof", type = MapTraversalLinkType.Zipline, start = new Vector3(-12f, 16f, 68f), end = new Vector3(-78f, 8f, 12f), width = 2f, bidirectional = true, prefabId = "shared_zipline_pylon" },
                new MapTraversalLinkDef { name = "Zipline_SpireToEastRoof", type = MapTraversalLinkType.Zipline, start = new Vector3(12f, 16f, 68f), end = new Vector3(78f, 8f, 12f), width = 2f, bidirectional = true, prefabId = "shared_zipline_pylon" }
            };

            // Phase 4B Citadel art dressing (NavMesh-safe, colliders stripped)
            AddProp(bp, "Hero_Spire", "SpireGatehouse", new Vector3(0f, 0f, 68f), Vector3.zero, "cit_spire", hiddenInCore: true);
            AddProp(bp, "Hero_HoloPavilion", "GrandAtrium", new Vector3(0f, -4f, 0f), Vector3.zero, "cit_holo_pavilion");
            AddProp(bp, "Cit_Colonnade_W", "Colonnades", new Vector3(-116f, 0f, -24f), new Vector3(0f, 90f, 0f), "cit_colonnade_8m", hiddenInCore: true);
            AddProp(bp, "Cit_Colonnade_E", "Colonnades", new Vector3(116f, 0f, 24f), new Vector3(0f, 90f, 0f), "cit_colonnade_8m", hiddenInCore: true);
            AddProp(bp, "Cit_Stairs_S", "ArrivalCourt", new Vector3(0f, -4f, -24f), Vector3.zero, "cit_grand_stairs_8m");
            AddProp(bp, "Cit_Stairs_N", "SpireGatehouse", new Vector3(0f, -4f, 24f), new Vector3(0f, 180f, 0f), "cit_grand_stairs_8m");
            AddProp(bp, "Cit_Console_W", "WestCommandWing", new Vector3(-84f, 4f, -10f), Vector3.zero, "cit_command_console");
            AddProp(bp, "Cit_Console_E", "EastCommandWing", new Vector3(84f, 4f, 10f), new Vector3(0f, 180f, 0f), "cit_command_console");
            AddProp(bp, "Cit_Shutter_S", "GrandAtrium", new Vector3(0f, 0f, -32f), Vector3.zero, "cit_blast_shutter_8m");
            AddProp(bp, "Cit_Shutter_N", "GrandAtrium", new Vector3(0f, 0f, 32f), Vector3.zero, "cit_blast_shutter_8m");
            AddProp(bp, "Cit_Guardhouse_S", "SouthRearCourt", new Vector3(-44f, 0f, -108f), Vector3.zero, "bld_guardhouse_checkpoint", hiddenInCore: true);
            AddProp(bp, "Cit_Guardhouse_N", "NorthRearCourt", new Vector3(44f, 0f, 108f), new Vector3(0f, 180f, 0f), "bld_guardhouse_checkpoint", hiddenInCore: true);

            var alphaFull = BuildSpawnGrid(new Vector3(-30f, 0f, -114f), new Vector3(30f, 0f, -102f), 6, 2);
            var bravoFull = BuildSpawnGrid(new Vector3(-30f, 0f, 102f), new Vector3(30f, 0f, 114f), 6, 2);
            var alphaFlipFull = BuildSpawnGrid(new Vector3(-56f, 0f, 102f), new Vector3(-34f, 0f, 114f), 6, 2);
            var bravoFlipFull = BuildSpawnGrid(new Vector3(34f, 0f, -114f), new Vector3(56f, 0f, -102f), 6, 2);
            var ffaFull = BuildFfaGrid(40, 104f, 94f, 0f);
            for (int i = 0; i < ffaFull.Count; i++)
            {
                Vector3 p = ffaFull[i];
                if (Mathf.Abs(p.x) < 28f && Mathf.Abs(p.z) < 24f) p.y = -4f;
                ffaFull[i] = p;
            }
            var alphaCore = BuildSpawnGrid(new Vector3(-22f, 0f, -62f), new Vector3(22f, 0f, -56f), 6, 2);
            var bravoCore = BuildSpawnGrid(new Vector3(-22f, 0f, 56f), new Vector3(22f, 0f, 62f), 6, 2);
            var alphaFlipCore = BuildSpawnGrid(new Vector3(-60f, 0f, 54f), new Vector3(-32f, 0f, 60f), 6, 2);
            var bravoFlipCore = BuildSpawnGrid(new Vector3(32f, 0f, -60f), new Vector3(60f, 0f, -54f), 6, 2);
            var ffaCore = BuildFfaGrid(40, 68f, 52f, 0f);
            for (int i = 0; i < ffaCore.Count; i++)
            {
                Vector3 p = ffaCore[i];
                if (Mathf.Abs(p.x) < 28f && Mathf.Abs(p.z) < 24f) p.y = -4f;
                ffaCore[i] = p;
            }

            bp.layoutSpawns = new List<MapBlueprintLayoutSpawns>
            {
                new MapBlueprintLayoutSpawns { layout = MapLayout.Core, alphaHome = alphaCore, bravoHome = bravoCore, alphaFlip = alphaFlipCore, bravoFlip = bravoFlipCore, ffa = ffaCore },
                new MapBlueprintLayoutSpawns { layout = MapLayout.Full, alphaHome = alphaFull, bravoHome = bravoFull, alphaFlip = alphaFlipFull, bravoFlip = bravoFlipFull, ffa = ffaFull },
                new MapBlueprintLayoutSpawns { layout = MapLayout.Warfront, alphaHome = new List<Vector3>(alphaFull), bravoHome = new List<Vector3>(bravoFull), alphaFlip = new List<Vector3>(alphaFlipFull), bravoFlip = new List<Vector3>(bravoFlipFull), ffa = new List<Vector3>(ffaFull) }
            };

            var fullObjs = new List<MapBlueprintObjectiveDef>
            {
                new MapBlueprintObjectiveDef { label = "A", center = new Vector3(-84f, 5.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "B", center = new Vector3(0f, -2.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "C", center = new Vector3(84f, 5.5f, 0f), size = new Vector3(10f, 4f, 10f) }
            };
            var coreObjs = new List<MapBlueprintObjectiveDef>
            {
                new MapBlueprintObjectiveDef { label = "A", center = new Vector3(-72f, 5.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "B", center = new Vector3(0f, -2.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "C", center = new Vector3(72f, 5.5f, 0f), size = new Vector3(10f, 4f, 10f) }
            };

            bp.layoutObjectives = new List<MapBlueprintLayoutObjectives>
            {
                new MapBlueprintLayoutObjectives { layout = MapLayout.Core, objectives = coreObjs },
                new MapBlueprintLayoutObjectives { layout = MapLayout.Full, objectives = fullObjs },
                new MapBlueprintLayoutObjectives { layout = MapLayout.Warfront, objectives = new List<MapBlueprintObjectiveDef>(fullObjs) }
            };

            SaveBlueprint(bp);
            return bp;
        }

        // ==================== SHARED HELPERS ====================
        private static MapBlueprint LoadOrCreate(string path)
        {
            EnsureFolder("Assets/Data");
            EnsureFolder("Assets/Data/Maps");
            MapBlueprint bp = AssetDatabase.LoadAssetAtPath<MapBlueprint>(path);
            if (bp == null)
            {
                bp = ScriptableObject.CreateInstance<MapBlueprint>();
                AssetDatabase.CreateAsset(bp, path);
            }
            return bp;
        }

        private static void SaveBlueprint(MapBlueprint bp)
        {
            EditorUtility.SetDirty(bp);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void ResetLists(MapBlueprint bp)
        {
            bp.zones = new List<MapZoneDef>();
            bp.floors = new List<MapBoxGeoDef>();
            bp.walls = new List<MapBoxGeoDef>();
            bp.ramps = new List<MapRampDef>();
            bp.covers = new List<MapCoverDef>();
            bp.doorways = new List<MapDoorwayDef>();
            bp.coreSectorBarriers = new List<MapBoxGeoDef>();
            bp.traversalLinks = new List<MapTraversalLinkDef>();
            bp.props = new List<MapPropDef>();
        }

        private static MapKitCatalog LoadOrBuildKitCatalog()
        {
            MapKitCatalog catalog = AssetDatabase.LoadAssetAtPath<MapKitCatalog>(CityCentreKitBuilder.KitCatalogPath);
            if (catalog == null || catalog.Entries.Count < 57)
            {
                catalog = Phase4BKitBuilder.BuildAllPhase4BKits();
            }
            return catalog;
        }

        private static void AddProp(MapBlueprint bp, string name, string zone, Vector3 pos, Vector3 rotEuler, string prefabId, bool hiddenInCore = false)
            => bp.props.Add(new MapPropDef
            {
                name = name,
                zoneName = zone,
                position = pos,
                rotationEuler = rotEuler,
                scale = Vector3.one,
                prefabId = prefabId,
                isHiddenInCore = hiddenInCore,
                keepColliders = false
            });

        private static void AddFloor(MapBlueprint bp, string name, string zone, Vector3 pos, Vector3 size, bool hiddenInCore = false)
            => bp.floors.Add(new MapBoxGeoDef { name = name, zoneName = zone, position = pos, size = size, isHiddenInCore = hiddenInCore });

        private static void AddWall(MapBlueprint bp, string name, string zone, Vector3 pos, Vector3 size, bool hiddenInCore = false)
            => bp.walls.Add(new MapBoxGeoDef { name = name, zoneName = zone, position = pos, size = size, isHiddenInCore = hiddenInCore });

        private static void AddRamp(MapBlueprint bp, string name, string zone, Vector3 start, Vector3 end, float width)
            => bp.ramps.Add(new MapRampDef { name = name, zoneName = zone, start = start, end = end, width = width, thickness = 0.6f });

        private static List<Vector3> BuildSpawnGrid(Vector3 min, Vector3 max, int cols, int rows)
        {
            var result = new List<Vector3>(cols * rows);
            for (int r = 0; r < rows; r++)
            {
                float tz = rows > 1 ? r / (float)(rows - 1) : 0.5f;
                float z = Mathf.Lerp(min.z, max.z, tz);
                for (int c = 0; c < cols; c++)
                {
                    float tx = cols > 1 ? c / (float)(cols - 1) : 0.5f;
                    float x = Mathf.Lerp(min.x, max.x, tx);
                    result.Add(new Vector3(x, min.y, z));
                }
            }
            return result;
        }

        private static List<Vector3> BuildFfaGrid(int count, float halfX, float halfZ, float y)
        {
            var result = new List<Vector3>(count);
            int cols = 8;
            int rows = 5;
            for (int r = 0; r < rows; r++)
            {
                float z = Mathf.Lerp(-halfZ, halfZ, (r + 0.5f) / rows);
                for (int c = 0; c < cols; c++)
                {
                    if (result.Count >= count) return result;
                    float x = Mathf.Lerp(-halfX, halfX, (c + 0.5f) / cols);
                    result.Add(new Vector3(x, y, z));
                }
            }
            return result;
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
