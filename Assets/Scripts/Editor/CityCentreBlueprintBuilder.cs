using System.Collections.Generic;
using System.IO;
using FPS.Core.Match;
using UnityEditor;
using UnityEngine;
using VanguardBreach.View.Integration;

namespace VanguardBreach.Editor
{
    /// <summary>
    /// Data-driven graybox blueprint builder for City Centre (MP_CityCentre / arena_city_centre)
    /// strictly following MAPS_SPEC.md Sections 1, 3, 4, and 5.1.
    /// Footprint: 280 x 228 m (X: -140..140, Z: -114..114), Heights: -8 m (L-2) to +16 m (L4).
    /// </summary>
    public static class CityCentreBlueprintBuilder
    {
        public const string BlueprintAssetPath = "Assets/Data/Maps/MP_CityCentre_Blueprint.asset";
        public const string SceneAssetPath = "Assets/Scenes/MP_CityCentre.unity";

        [MenuItem("Tools/Vanguard/Maps/Build City Centre")]
        public static void BuildCityCentreMenu()
        {
            MapBlueprint blueprint = CreateOrUpdateBlueprint();
            MapSceneGenerator.BuildSceneFromBlueprint(blueprint, SceneAssetPath, saveScene: true);
            EnsureSceneInBuildSettings(SceneAssetPath);
            Debug.Log($"[CityCentreBlueprintBuilder] Built '{SceneAssetPath}' from '{BlueprintAssetPath}'.");
        }

        public static void EnsureSceneInBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (string.Equals(scenes[i].path, scenePath, System.StringComparison.OrdinalIgnoreCase))
                {
                    if (!scenes[i].enabled)
                    {
                        scenes[i].enabled = true;
                        EditorBuildSettings.scenes = scenes.ToArray();
                    }
                    return;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }

        public static MapBlueprint CreateOrUpdateBlueprint()
        {
            EnsureFolder("Assets/Data");
            EnsureFolder("Assets/Data/Maps");

            MapBlueprint bp = AssetDatabase.LoadAssetAtPath<MapBlueprint>(BlueprintAssetPath);
            if (bp == null)
            {
                bp = ScriptableObject.CreateInstance<MapBlueprint>();
                AssetDatabase.CreateAsset(bp, BlueprintAssetPath);
            }

            PopulateBlueprint(bp);
            EditorUtility.SetDirty(bp);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return bp;
        }

        public static void PopulateBlueprint(MapBlueprint bp)
        {
            bp.mapId = "arena_city_centre";
            bp.displayName = "City Centre";
            bp.sceneName = "MP_CityCentre";

            bp.worldBoundsCenter = new Vector3(0f, 4f, 0f);
            bp.worldBoundsSize = new Vector3(280f, 32f, 228f);
            bp.minWalkableY = -9f;
            bp.maxWalkableY = 20f;
            bp.walkSpeed = 7.0f;
            bp.sprintSpeed = 9.5f;
            bp.cameraFarClip = 220.0f;

            // Phase 4A: attach Shared + City Centre + reused env_*/bld_*/trv_* catalog.
            MapKitCatalog catalog = AssetDatabase.LoadAssetAtPath<MapKitCatalog>(CityCentreKitBuilder.KitCatalogPath);
            if (catalog == null)
            {
                catalog = CityCentreKitBuilder.BuildAllKitsAndCatalog();
            }
            bp.kitCatalog = catalog;

            bp.killVolumeY = -10f;
            bp.hasSoftBoundary = true;
            bp.softBoundaryCenter = new Vector3(0f, 6f, 0f);
            bp.softBoundarySize = new Vector3(288f, 36f, 236f);
            bp.softBoundaryReturnTimeoutSec = 5.0f;

            bp.hasExplicitHomeZones = true;
            bp.alphaHomeZoneMin = new Vector3(-76f, -1f, -114f);
            bp.alphaHomeZoneMax = new Vector3(76f, 6f, -86f);
            bp.bravoHomeZoneMin = new Vector3(-76f, -1f, 86f);
            bp.bravoHomeZoneMax = new Vector3(76f, 6f, 114f);

            // Exact 12 Zones + 2 Named Power Positions (MAPS_SPEC Section 5.1)
            bp.zones = new List<MapZoneDef>
            {
                new MapZoneDef { zoneName = "SouthBoulevard", center = new Vector3(0f, 2f, -100f), size = new Vector3(152f, 8f, 28f), minTier = 0, maxTier = 0 },
                new MapZoneDef { zoneName = "MedHub", center = new Vector3(-94f, 4f, -62f), size = new Vector3(92f, 14f, 48f), minTier = 0, maxTier = 2 },
                new MapZoneDef { zoneName = "MarketStreet", center = new Vector3(0f, 2f, -62f), size = new Vector3(96f, 10f, 48f), minTier = 0, maxTier = 1 },
                new MapZoneDef { zoneName = "FreightYard", center = new Vector3(94f, 2f, -62f), size = new Vector3(92f, 10f, 48f), minTier = 0, maxTier = 1 },
                new MapZoneDef { zoneName = "WestArcade", center = new Vector3(-94f, 4f, 0f), size = new Vector3(92f, 14f, 76f), minTier = 0, maxTier = 2 },
                new MapZoneDef { zoneName = "TransitPlaza", center = new Vector3(0f, -1f, 0f), size = new Vector3(96f, 10f, 76f), minTier = -1, maxTier = 0 },
                new MapZoneDef { zoneName = "ConstructionAtrium", center = new Vector3(94f, 8f, 0f), size = new Vector3(92f, 22f, 76f), minTier = 0, maxTier = 4 },
                new MapZoneDef { zoneName = "CivicTower", center = new Vector3(-94f, 8f, 62f), size = new Vector3(92f, 22f, 48f), minTier = 0, maxTier = 4 },
                new MapZoneDef { zoneName = "CivicAvenue", center = new Vector3(0f, 2f, 62f), size = new Vector3(96f, 10f, 48f), minTier = 0, maxTier = 1 },
                new MapZoneDef { zoneName = "ParkingDeck", center = new Vector3(94f, 4f, 62f), size = new Vector3(92f, 14f, 48f), minTier = 0, maxTier = 2 },
                new MapZoneDef { zoneName = "TramDepot", center = new Vector3(0f, 2f, 100f), size = new Vector3(152f, 8f, 28f), minTier = 0, maxTier = 0 },
                new MapZoneDef { zoneName = "MetroConcourse", center = new Vector3(0f, -6f, 0f), size = new Vector3(192f, 6f, 52f), minTier = -2, maxTier = -2 },
                // ONLY two named power positions allowed >40m sightlines (up to 75m):
                new MapZoneDef { zoneName = "CivicTowerRoof", center = new Vector3(-88f, 17f, 60f), size = new Vector3(44f, 6f, 28f), minTier = 4, maxTier = 4, isPowerPosition = true },
                new MapZoneDef { zoneName = "CranePlatform", center = new Vector3(88f, 17f, 0f), size = new Vector3(38f, 6f, 38f), minTier = 4, maxTier = 4, isPowerPosition = true }
            };

            bp.floors = new List<MapBoxGeoDef>();
            bp.walls = new List<MapBoxGeoDef>();
            bp.ramps = new List<MapRampDef>();
            bp.covers = new List<MapCoverDef>();
            bp.doorways = new List<MapDoorwayDef>();
            bp.coreSectorBarriers = new List<MapBoxGeoDef>();
            bp.traversalLinks = new List<MapTraversalLinkDef>();
            bp.props = new List<MapPropDef>();

            // ==================== FLOORS (L0, L-1, L-2) ====================
            // L0 split around sunken Transit Plaza opening (X: -24..24, Z: -20..20)
            AddFloor(bp, "L0_South", "MarketStreet", new Vector3(0f, -0.5f, -67f), new Vector3(280f, 1f, 94f));
            AddFloor(bp, "L0_North", "CivicAvenue", new Vector3(0f, -0.5f, 67f), new Vector3(280f, 1f, 94f));
            AddFloor(bp, "L0_West", "WestArcade", new Vector3(-82f, -0.5f, 0f), new Vector3(116f, 1f, 40f));
            AddFloor(bp, "L0_East", "ConstructionAtrium", new Vector3(82f, -0.5f, 0f), new Vector3(116f, 1f, 40f));

            // L-1 Sunken Transit Plaza (top at y = -4)
            AddFloor(bp, "L_M1_TransitPlaza", "TransitPlaza", new Vector3(0f, -4.5f, 0f), new Vector3(48f, 1f, 40f));
            // 4 symmetric ramps L0 <-> L-1 (rise 4m, run 10m -> 21.8 deg <= 35 deg)
            AddRamp(bp, "PlazaRamp_S", "TransitPlaza", new Vector3(0f, 0f, -20.5f), new Vector3(0f, -4f, -10.5f), 8f);
            AddRamp(bp, "PlazaRamp_N", "TransitPlaza", new Vector3(0f, 0f, 20.5f), new Vector3(0f, -4f, 10.5f), 8f);
            AddRamp(bp, "PlazaRamp_W", "TransitPlaza", new Vector3(-24.5f, 0f, 0f), new Vector3(-14.5f, -4f, 0f), 8f);
            AddRamp(bp, "PlazaRamp_E", "TransitPlaza", new Vector3(24.5f, 0f, 0f), new Vector3(14.5f, -4f, 0f), 8f);

            // L-2 Metro Concourse (top at y = -8)
            AddFloor(bp, "L_M2_MetroConcourse", "MetroConcourse", new Vector3(0f, -8.5f, 0f), new Vector3(192f, 1f, 52f));
            // 2 broad walking stairs/ramps L-1 <-> L-2 (run 10m, rise 4m -> 21.8 deg)
            AddRamp(bp, "MetroRamp_W", "MetroConcourse", new Vector3(-18f, -4f, -8f), new Vector3(-18f, -8f, -18f), 5f);
            AddRamp(bp, "MetroRamp_E", "MetroConcourse", new Vector3(18f, -4f, 8f), new Vector3(18f, -8f, 18f), 5f);
            // Dead train corridor cover in Metro
            AddCover(bp, "Metro_DeadTrain_W", "MetroConcourse", new Vector3(-48f, -6.9f, 0f), new Vector3(22f, 2.2f, 3.2f), true);
            AddCover(bp, "Metro_DeadTrain_E", "MetroConcourse", new Vector3(48f, -6.9f, 0f), new Vector3(22f, 2.2f, 3.2f), true);

            // ==================== PERIMETER WALLS (280 x 228 m) ====================
            AddWall(bp, "Perimeter_North", "TramDepot", new Vector3(0f, 5f, 114.5f), new Vector3(282f, 10f, 1f));
            AddWall(bp, "Perimeter_South", "SouthBoulevard", new Vector3(0f, 5f, -114.5f), new Vector3(282f, 10f, 1f));
            AddWall(bp, "Perimeter_West", "WestArcade", new Vector3(-140.5f, 5f, 0f), new Vector3(1f, 10f, 228f));
            AddWall(bp, "Perimeter_East", "ConstructionAtrium", new Vector3(140.5f, 5f, 0f), new Vector3(1f, 10f, 228f));

            // ==================== HOMES: South Boulevard & Tram Depot (3 exits each, no LOS across) ====================
            // Alpha front wall at Z = -86 (3 wide exits: West X -42..-28, Mid X -8..8, East X 28..42)
            AddWall(bp, "AlphaWall_FarW", "SouthBoulevard", new Vector3(-91f, 2.4f, -86f), new Vector3(98f, 4.8f, 1.5f), hiddenInCore: true);
            AddWall(bp, "AlphaWall_MidW", "SouthBoulevard", new Vector3(-18f, 2.4f, -86f), new Vector3(20f, 4.8f, 1.5f), hiddenInCore: true);
            AddWall(bp, "AlphaWall_MidE", "SouthBoulevard", new Vector3(18f, 2.4f, -86f), new Vector3(20f, 4.8f, 1.5f), hiddenInCore: true);
            AddWall(bp, "AlphaWall_FarE", "SouthBoulevard", new Vector3(91f, 2.4f, -86f), new Vector3(98f, 4.8f, 1.5f), hiddenInCore: true);
            // Stalled bus cover (Phase 4A hero swap: cc_stalled_bus)
            AddCover(bp, "Alpha_Bus_W", "SouthBoulevard", new Vector3(-20f, 1.1f, -96f), new Vector3(12f, 2.2f, 3.0f), true, hiddenInCore: true, prefabId: "cc_stalled_bus");
            AddCover(bp, "Alpha_Bus_E", "SouthBoulevard", new Vector3(20f, 1.1f, -96f), new Vector3(12f, 2.2f, 3.0f), true, hiddenInCore: true, prefabId: "cc_stalled_bus");
            AddCover(bp, "Alpha_Bus_MidBaffle", "SouthBoulevard", new Vector3(0f, 1.6f, -79f), new Vector3(10f, 3.2f, 2.4f), true, hiddenInCore: true);

            // Bravo front wall at Z = +86 (mirrored 3 exits)
            AddWall(bp, "BravoWall_FarW", "TramDepot", new Vector3(-91f, 2.4f, 86f), new Vector3(98f, 4.8f, 1.5f), hiddenInCore: true);
            AddWall(bp, "BravoWall_MidW", "TramDepot", new Vector3(-18f, 2.4f, 86f), new Vector3(20f, 4.8f, 1.5f), hiddenInCore: true);
            AddWall(bp, "BravoWall_MidE", "TramDepot", new Vector3(18f, 2.4f, 86f), new Vector3(20f, 4.8f, 1.5f), hiddenInCore: true);
            AddWall(bp, "BravoWall_FarE", "TramDepot", new Vector3(91f, 2.4f, 86f), new Vector3(98f, 4.8f, 1.5f), hiddenInCore: true);
            // Parked tram cover (Phase 4A hero swap: cc_tram)
            AddCover(bp, "Bravo_Tram_W", "TramDepot", new Vector3(-20f, 1.1f, 96f), new Vector3(12f, 2.2f, 3.0f), true, hiddenInCore: true, prefabId: "cc_tram");
            AddCover(bp, "Bravo_Tram_E", "TramDepot", new Vector3(20f, 1.1f, 96f), new Vector3(12f, 2.2f, 3.0f), true, hiddenInCore: true, prefabId: "cc_tram");
            AddCover(bp, "Bravo_Tram_MidBaffle", "TramDepot", new Vector3(0f, 1.6f, 79f), new Vector3(10f, 3.2f, 2.4f), true, hiddenInCore: true);

            // ==================== TRANSIT PLAZA CENTRAL OBELISK & SIGHTLINE BREAKERS ====================
            // Split twin obelisk plinths framing Point B (0, -4, 0) so Point B stays 100% open & reachable on NavMesh.
            AddWall(bp, "Plaza_Obelisk_W", "TransitPlaza", new Vector3(-9f, -1f, 0f), new Vector3(3.2f, 6f, 4f));
            AddWall(bp, "Plaza_Obelisk_E", "TransitPlaza", new Vector3(9f, -1f, 0f), new Vector3(3.2f, 6f, 4f));
            // North/South plaza screen walls breaking Core home-to-home LOS (Z = -56 <-> +56) while leaving wide side flanks.
            AddWall(bp, "Plaza_Screen_S", "TransitPlaza", new Vector3(0f, 1.8f, -29f), new Vector3(48f, 3.6f, 2.0f));
            AddWall(bp, "Plaza_Screen_N", "TransitPlaza", new Vector3(0f, 1.8f, 29f), new Vector3(48f, 3.6f, 2.0f));
            AddCover(bp, "Plaza_Planter_SW", "TransitPlaza", new Vector3(-12f, -3.5f, -10f), new Vector3(4f, 1.0f, 2.5f), false, prefabId: "cc_planter");
            AddCover(bp, "Plaza_Planter_NE", "TransitPlaza", new Vector3(12f, -3.5f, 10f), new Vector3(4f, 1.0f, 2.5f), false, prefabId: "cc_planter");
            AddCover(bp, "Plaza_Planter_SE", "TransitPlaza", new Vector3(12f, -3.5f, -10f), new Vector3(4f, 1.0f, 2.5f), false, prefabId: "cc_planter");
            AddCover(bp, "Plaza_Planter_NW", "TransitPlaza", new Vector3(-12f, -3.5f, 10f), new Vector3(4f, 1.0f, 2.5f), false, prefabId: "cc_planter");

            // Dense urban sightline-breaker grid on L0 so NO non-power-position sightline exceeds 40 m.
            // Symmetric across X and Z so team fairness stays within 8%.
            int[] baffleXs = { -112, -80, -48, -16, 16, 48, 80, 112 };
            int[] baffleZs = { -64, -36, 0, 36, 64 };
            for (int ix = 0; ix < baffleXs.Length; ix++)
            {
                for (int iz = 0; iz < baffleZs.Length; iz++)
                {
                    float bx = baffleXs[ix];
                    float bz = baffleZs[iz];
                    // Skip central sunken plaza opening (handled by Obelisk + planters)
                    if (Mathf.Abs(bx) <= 26f && Mathf.Abs(bz) <= 22f) continue;
                    // Skip exact objective clear pads A(-92,0), A_core(-76,0), C(92,0), C_core(76,0)
                    if (Mathf.Abs(bz) < 4f && (Mathf.Abs(Mathf.Abs(bx) - 92f) < 9f || Mathf.Abs(Mathf.Abs(bx) - 76f) < 9f)) continue;

                    string zn = ResolveZoneName(bx, bz);
                    bool outer = Mathf.Abs(bx) > 96f || Mathf.Abs(bz) > 60f;
                    // Alternate orientation for rich urban streets + complete diagonal occlusion under 40m
                    Vector3 size = ((ix + iz) % 2 == 0)
                        ? new Vector3(14f, 3.6f, 2.2f)
                        : new Vector3(2.2f, 3.6f, 14f);
                    AddWall(bp, $"UrbanBlock_{ix}_{iz}", zn, new Vector3(bx, 1.8f, bz), size, hiddenInCore: outer);
                }
            }

            // Secondary offset chicanes along Z = ±20 and Z = ±50 (keeps every L0 corridor < 35 m)
            float[] chicanesX = { -96f, -64f, -32f, 0f, 32f, 64f, 96f };
            float[] chicanesZ = { -50f, -24f, 24f, 50f };
            for (int ix = 0; ix < chicanesX.Length; ix++)
            {
                for (int iz = 0; iz < chicanesZ.Length; iz++)
                {
                    float cx = chicanesX[ix];
                    float cz = chicanesZ[iz];
                    // Leave center Z = ±24 plaza ramp approaches clear
                    if (Mathf.Abs(cx) < 8f && Mathf.Abs(Mathf.Abs(cz) - 24f) < 2f) continue;
                    // Keep Core home spawn pads (X -22..22, Z ±56) clear
                    if (Mathf.Abs(cx) <= 24f && Mathf.Abs(Mathf.Abs(cz) - 56f) < 8f) continue;

                    string zn = ResolveZoneName(cx, cz);
                    AddWall(bp, $"Chicane_{ix}_{iz}", zn, new Vector3(cx, 1.6f, cz), new Vector3(10f, 3.2f, 2.0f));
                }
            }

            // Low tactical cover scattered inside Mid lanes (1.0m height) — Phase 4A swaps
            AddCover(bp, "Market_Stall_W", "MarketStreet", new Vector3(-18f, 0.5f, -44f), new Vector3(5f, 1.0f, 1.5f), false, prefabId: "cc_kiosk");
            AddCover(bp, "Market_Stall_E", "MarketStreet", new Vector3(18f, 0.5f, -44f), new Vector3(5f, 1.0f, 1.5f), false, prefabId: "cc_kiosk");
            AddCover(bp, "CivicAve_Kiosk_W", "CivicAvenue", new Vector3(-18f, 0.5f, 44f), new Vector3(5f, 1.0f, 1.5f), false, prefabId: "cc_kiosk");
            AddCover(bp, "CivicAve_Kiosk_E", "CivicAvenue", new Vector3(18f, 0.5f, 44f), new Vector3(5f, 1.0f, 1.5f), false, prefabId: "cc_kiosk");

            // ==================== MULTI-TIER STRUCTURES (L1, L2, L3, L4 — ≥2 walking routes EACH!) ====================
            // 1. Med-Hub (L0 -> L1 -> L2)
            AddFloor(bp, "MedHub_L1", "MedHub", new Vector3(-104f, 3.5f, -64f), new Vector3(24f, 1f, 20f), hiddenInCore: true);
            AddRamp(bp, "MedHub_Ramp01_A", "MedHub", new Vector3(-104f, 0f, -44f), new Vector3(-104f, 4f, -54f), 4f);
            AddRamp(bp, "MedHub_Ramp01_B", "MedHub", new Vector3(-82f, 0f, -64f), new Vector3(-92f, 4f, -64f), 4f);
            AddFloor(bp, "MedHub_L2", "MedHub", new Vector3(-104f, 7.5f, -64f), new Vector3(14f, 1f, 14f), hiddenInCore: true);
            AddRamp(bp, "MedHub_Ramp12_A", "MedHub", new Vector3(-115f, 4f, -54f), new Vector3(-110f, 8f, -64f), 3.5f);
            AddRamp(bp, "MedHub_Ramp12_B", "MedHub", new Vector3(-93f, 4f, -74f), new Vector3(-98f, 8f, -64f), 3.5f);

            // 2. Monorail Track (L2 = +8m along Z = 10) + 2 Skybridges
            AddFloor(bp, "Monorail_Track_L2", "WestArcade", new Vector3(0f, 7.5f, 10f), new Vector3(204f, 1f, 7f));
            AddFloor(bp, "Skybridge_South_L2", "TransitPlaza", new Vector3(0f, 7.5f, -16f), new Vector3(156f, 1f, 5f));
            AddFloor(bp, "Skybridge_North_L2", "CivicAvenue", new Vector3(0f, 7.5f, 28f), new Vector3(156f, 1f, 5f));

            // 3. Civic Tower (L0 -> L1 -> L2 -> L3 -> L4 Roof Power Position)
            AddFloor(bp, "CivicTower_L1", "CivicTower", new Vector3(-88f, 3.5f, 60f), new Vector3(36f, 1f, 26f));
            AddRamp(bp, "CivicTower_Ramp01_W", "CivicTower", new Vector3(-116f, 0f, 60f), new Vector3(-106f, 4f, 60f), 4.5f);
            AddRamp(bp, "CivicTower_Ramp01_E", "CivicTower", new Vector3(-60f, 0f, 60f), new Vector3(-70f, 4f, 60f), 4.5f);

            AddFloor(bp, "CivicTower_L2", "CivicTower", new Vector3(-88f, 7.5f, 60f), new Vector3(30f, 1f, 22f));
            AddRamp(bp, "CivicTower_Ramp12_W", "CivicTower", new Vector3(-104f, 4f, 48f), new Vector3(-100f, 8f, 58f), 4f);
            AddRamp(bp, "CivicTower_Ramp12_E", "CivicTower", new Vector3(-72f, 4f, 72f), new Vector3(-76f, 8f, 62f), 4f);

            AddFloor(bp, "CivicTower_L3", "CivicTower", new Vector3(-88f, 11.5f, 60f), new Vector3(24f, 1f, 18f));
            AddRamp(bp, "CivicTower_Ramp23_W", "CivicTower", new Vector3(-102f, 8f, 60f), new Vector3(-92f, 12f, 60f), 4f);
            AddRamp(bp, "CivicTower_Ramp23_E", "CivicTower", new Vector3(-74f, 8f, 60f), new Vector3(-84f, 12f, 60f), 4f);

            AddFloor(bp, "CivicTower_Roof_L4", "CivicTowerRoof", new Vector3(-88f, 15.5f, 60f), new Vector3(20f, 1f, 14f));
            AddRamp(bp, "CivicTower_Ramp34_W", "CivicTowerRoof", new Vector3(-99f, 12f, 54f), new Vector3(-90f, 16f, 60f), 3.5f);
            AddRamp(bp, "CivicTower_Ramp34_E", "CivicTowerRoof", new Vector3(-77f, 12f, 66f), new Vector3(-86f, 16f, 60f), 3.5f);

            // 4. Construction Atrium (L0 -> L1 -> L2 -> L3 -> L4 Crane Platform Power Position)
            AddFloor(bp, "Atrium_L1", "ConstructionAtrium", new Vector3(88f, 3.5f, 0f), new Vector3(34f, 1f, 34f));
            AddRamp(bp, "Atrium_Ramp01_S", "ConstructionAtrium", new Vector3(88f, 0f, -27f), new Vector3(88f, 4f, -17f), 4.5f);
            AddRamp(bp, "Atrium_Ramp01_N", "ConstructionAtrium", new Vector3(88f, 0f, 27f), new Vector3(88f, 4f, 17f), 4.5f);

            AddFloor(bp, "Atrium_L2", "ConstructionAtrium", new Vector3(88f, 7.5f, 0f), new Vector3(28f, 1f, 28f));
            AddRamp(bp, "Atrium_Ramp12_S", "ConstructionAtrium", new Vector3(74f, 4f, -15f), new Vector3(82f, 8f, -5f), 4f);
            AddRamp(bp, "Atrium_Ramp12_N", "ConstructionAtrium", new Vector3(102f, 4f, 15f), new Vector3(94f, 8f, 5f), 4f);

            AddFloor(bp, "Atrium_L3", "ConstructionAtrium", new Vector3(88f, 11.5f, 0f), new Vector3(22f, 1f, 22f));
            AddRamp(bp, "Atrium_Ramp23_W", "ConstructionAtrium", new Vector3(75f, 8f, 0f), new Vector3(85f, 12f, 0f), 4f);
            AddRamp(bp, "Atrium_Ramp23_E", "ConstructionAtrium", new Vector3(101f, 8f, 0f), new Vector3(91f, 12f, 0f), 4f);

            AddFloor(bp, "Crane_Platform_L4", "CranePlatform", new Vector3(88f, 15.5f, 0f), new Vector3(18f, 1f, 18f));
            AddRamp(bp, "Atrium_Ramp34_S", "CranePlatform", new Vector3(88f, 12f, -10f), new Vector3(88f, 16f, -2f), 3.5f);
            AddRamp(bp, "Atrium_Ramp34_N", "CranePlatform", new Vector3(88f, 12f, 10f), new Vector3(88f, 16f, 2f), 3.5f);

            // 5. Parking Deck (L0 -> L1 -> L2)
            AddFloor(bp, "Parking_L1", "ParkingDeck", new Vector3(88f, 3.5f, 60f), new Vector3(36f, 1f, 26f));
            AddRamp(bp, "Parking_Ramp01_W", "ParkingDeck", new Vector3(60f, 0f, 60f), new Vector3(70f, 4f, 60f), 4.5f);
            AddRamp(bp, "Parking_Ramp01_E", "ParkingDeck", new Vector3(116f, 0f, 60f), new Vector3(106f, 4f, 60f), 4.5f);
            AddFloor(bp, "Parking_L2", "ParkingDeck", new Vector3(88f, 7.5f, 60f), new Vector3(28f, 1f, 20f));
            AddRamp(bp, "Parking_Ramp12_W", "ParkingDeck", new Vector3(72f, 4f, 52f), new Vector3(80f, 8f, 60f), 4f);
            AddRamp(bp, "Parking_Ramp12_E", "ParkingDeck", new Vector3(104f, 4f, 68f), new Vector3(96f, 8f, 60f), 4f);

            // ==================== CORE SECTOR BARRIERS (X ±96, Z ±60 — active ONLY in Core layout) ====================
            bp.coreSectorBarriers = new List<MapBoxGeoDef>
            {
                new MapBoxGeoDef { name = "CoreBarrier_North", zoneName = "CivicAvenue", position = new Vector3(0f, 3f, 60.5f), size = new Vector3(194f, 6f, 1f), isCoreOnly = true },
                new MapBoxGeoDef { name = "CoreBarrier_South", zoneName = "MarketStreet", position = new Vector3(0f, 3f, -60.5f), size = new Vector3(194f, 6f, 1f), isCoreOnly = true },
                new MapBoxGeoDef { name = "CoreBarrier_West", zoneName = "WestArcade", position = new Vector3(-96.5f, 3f, 0f), size = new Vector3(1f, 6f, 122f), isCoreOnly = true },
                new MapBoxGeoDef { name = "CoreBarrier_East", zoneName = "ConstructionAtrium", position = new Vector3(96.5f, 3f, 0f), size = new Vector3(1f, 6f, 122f), isCoreOnly = true }
            };

            // ==================== TRAVERSAL LINKS (NavMeshLinks + Phase 4A prefab markers) ====================
            bp.traversalLinks = new List<MapTraversalLinkDef>
            {
                // Metro light well jump pads (L-2 -> L0, 9m lift)
                new MapTraversalLinkDef { name = "JumpPad_MetroWell_W", type = MapTraversalLinkType.JumpPad, start = new Vector3(-36f, -8f, 0f), end = new Vector3(-36f, 0f, 0f), width = 3f, liftVelocity = 9f, bidirectional = false, prefabId = "shared_jump_pad" },
                new MapTraversalLinkDef { name = "JumpPad_MetroWell_E", type = MapTraversalLinkType.JumpPad, start = new Vector3(36f, -8f, 0f), end = new Vector3(36f, 0f, 0f), width = 3f, liftVelocity = 9f, bidirectional = false, prefabId = "shared_jump_pad" },
                // Fast route jump pads from homes toward front
                new MapTraversalLinkDef { name = "JumpPad_AlphaFast", type = MapTraversalLinkType.JumpPad, start = new Vector3(0f, 0f, -92f), end = new Vector3(0f, 0f, -72f), width = 3f, liftVelocity = 9f, bidirectional = false, prefabId = "shared_jump_pad" },
                new MapTraversalLinkDef { name = "JumpPad_BravoFast", type = MapTraversalLinkType.JumpPad, start = new Vector3(0f, 0f, 92f), end = new Vector3(0f, 0f, 72f), width = 3f, liftVelocity = 9f, bidirectional = false, prefabId = "shared_jump_pad" },
                // Ziplines: Parking L2 -> Civic Tower Roof -> Monorail
                new MapTraversalLinkDef { name = "Zipline_ParkingToTower", type = MapTraversalLinkType.Zipline, start = new Vector3(74f, 8f, 60f), end = new Vector3(-78f, 16f, 60f), width = 2f, bidirectional = true, prefabId = "shared_zipline_pylon" },
                new MapTraversalLinkDef { name = "Zipline_TowerToMonorail", type = MapTraversalLinkType.Zipline, start = new Vector3(-88f, 16f, 53f), end = new Vector3(-88f, 8f, 10f), width = 2f, bidirectional = true, prefabId = "shared_zipline_pylon" },
                // Tether Drone anchors (<= 22 m reach)
                new MapTraversalLinkDef { name = "Tether_AtriumPier_S", type = MapTraversalLinkType.TetherAnchor, start = new Vector3(74f, 0f, -18f), end = new Vector3(74f, 12f, -10f), width = 1.5f, bidirectional = true, prefabId = "shared_tether_anchor" },
                new MapTraversalLinkDef { name = "Tether_TowerPier_N", type = MapTraversalLinkType.TetherAnchor, start = new Vector3(-74f, 0f, 44f), end = new Vector3(-74f, 12f, 52f), width = 1.5f, bidirectional = true, prefabId = "shared_tether_anchor" }
            };

            // ==================== PHASE 4A ART DRESSING (NavMesh-safe modular props & reused env_*/bld_*/trv_*) ====================
            // 1. Transit Plaza hero obelisks (framing Plaza_Obelisk_W/E plinths)
            AddProp(bp, "Hero_PlazaObelisk_W", "TransitPlaza", new Vector3(-9f, -4f, 0f), Vector3.zero, "cc_plaza_obelisk");
            AddProp(bp, "Hero_PlazaObelisk_E", "TransitPlaza", new Vector3(9f, -4f, 0f), Vector3.zero, "cc_plaza_obelisk");

            // 2. Elevated Monorail Track (L2 = +8m along Z = 10) + Hero Monorail Car + Structural Piers
            for (int x = -80; x <= 80; x += 16)
            {
                AddProp(bp, $"MonorailTrack_Seg_{x}", "TransitPlaza", new Vector3(x, 8f, 10f), Vector3.zero, "cc_monorail_track_8m", scale: new Vector3(2f, 1f, 1f));
                if (x % 32 == 0)
                {
                    AddProp(bp, $"MonorailPier_{x}", "TransitPlaza", new Vector3(x, 0f, 10f), Vector3.zero, "env_pillar_structural");
                }
            }
            AddProp(bp, "Hero_MonorailCar", "TransitPlaza", new Vector3(-18f, 8.15f, 10f), Vector3.zero, "cc_monorail_car");

            // 3. Metro stairs gantries framing L-1 <-> L-2 descents
            AddProp(bp, "MetroStairs_W", "MetroConcourse", new Vector3(-18f, -4f, -8f), Vector3.zero, "cc_metro_stairs_4m");
            AddProp(bp, "MetroStairs_E", "MetroConcourse", new Vector3(18f, -4f, 8f), new Vector3(0f, 180f, 0f), "cc_metro_stairs_4m");

            // 4. Market Street & Civic Avenue storefronts, shelters, benches, safety rails
            for (int i = -2; i <= 2; i++)
            {
                float sx = i * 8f;
                if (i == 0) continue;
                AddProp(bp, $"Market_Storefront_{i}", "MarketStreet", new Vector3(sx, 0f, -30.5f), new Vector3(0f, 180f, 0f), "cc_storefront_4m");
                AddProp(bp, $"Civic_Storefront_{i}", "CivicAvenue", new Vector3(sx, 0f, 30.5f), Vector3.zero, "cc_storefront_4m");
            }
            AddProp(bp, "Plaza_TramShelter_S", "MarketStreet", new Vector3(-28f, 0f, -38f), Vector3.zero, "cc_tram_shelter");
            AddProp(bp, "Plaza_TramShelter_N", "CivicAvenue", new Vector3(28f, 0f, 38f), new Vector3(0f, 180f, 0f), "cc_tram_shelter");
            AddProp(bp, "Plaza_Bench_SW", "TransitPlaza", new Vector3(-14f, -4f, -15f), Vector3.zero, "cc_bench");
            AddProp(bp, "Plaza_Bench_SE", "TransitPlaza", new Vector3(14f, -4f, -15f), Vector3.zero, "cc_bench");
            AddProp(bp, "Plaza_Bench_NW", "TransitPlaza", new Vector3(-14f, -4f, 15f), new Vector3(0f, 180f, 0f), "cc_bench");
            AddProp(bp, "Plaza_Bench_NE", "TransitPlaza", new Vector3(14f, -4f, 15f), new Vector3(0f, 180f, 0f), "cc_bench");
            AddProp(bp, "Plaza_Rail_W", "TransitPlaza", new Vector3(-24.2f, 0f, -10f), new Vector3(0f, 90f, 0f), "shared_safety_rail_4m");
            AddProp(bp, "Plaza_Rail_E", "TransitPlaza", new Vector3(24.2f, 0f, 10f), new Vector3(0f, 90f, 0f), "shared_safety_rail_4m");

            // 5. Reused existing env_* / bld_* / trv_* structures in outer & mid zones
            AddProp(bp, "Freight_Container_1", "FreightYard", new Vector3(106f, 0f, -64f), Vector3.zero, "env_cargo_container", hiddenInCore: true);
            AddProp(bp, "Freight_Container_2", "FreightYard", new Vector3(114f, 0f, -54f), new Vector3(0f, 90f, 0f), "env_cargo_container", hiddenInCore: true);
            AddProp(bp, "MedHub_Bunker", "MedHub", new Vector3(-118f, 0f, -68f), new Vector3(0f, 90f, 0f), "bld_med_bay_bunker", hiddenInCore: true);
            AddProp(bp, "Alpha_Guardhouse", "SouthBoulevard", new Vector3(-48f, 0f, -96f), Vector3.zero, "bld_guardhouse_checkpoint", hiddenInCore: true);
            AddProp(bp, "Bravo_Guardhouse", "TramDepot", new Vector3(48f, 0f, 96f), new Vector3(0f, 180f, 0f), "bld_guardhouse_checkpoint", hiddenInCore: true);
            AddProp(bp, "Atrium_MaintShed", "ConstructionAtrium", new Vector3(118f, 0f, 0f), new Vector3(0f, -90f, 0f), "bld_maintenance_shed", hiddenInCore: true);
            AddProp(bp, "Atrium_Catwalk_1", "ConstructionAtrium", new Vector3(76f, 4f, -12f), Vector3.zero, "env_catwalk_4m");
            AddProp(bp, "Parking_Parapet_1", "ParkingDeck", new Vector3(88f, 8f, 70f), Vector3.zero, "env_railing_parapet", hiddenInCore: true);
            AddProp(bp, "Tower_RoofEdge_1", "CivicTowerRoof", new Vector3(-88f, 16f, 53f), Vector3.zero, "shared_roof_edge_4m", hiddenInCore: true);
            AddProp(bp, "Atrium_CoverBarrier_1", "ConstructionAtrium", new Vector3(68f, 0f, -14f), Vector3.zero, "env_cover_barrier");
            AddProp(bp, "Arcade_Window_1", "WestArcade", new Vector3(-68f, 0f, -20f), new Vector3(0f, 90f, 0f), "shared_window_4m");
            AddProp(bp, "Arcade_DoorFrame_1", "WestArcade", new Vector3(-68f, 0f, 20f), new Vector3(0f, 90f, 0f), "shared_door_frame");
            AddProp(bp, "Atrium_Ladder_1", "ConstructionAtrium", new Vector3(71f, 0f, 6f), new Vector3(0f, 90f, 0f), "shared_ladder_4m");
            AddProp(bp, "Parking_RampVisual_1", "ParkingDeck", new Vector3(65f, 2f, 60f), new Vector3(0f, 90f, 0f), "cc_parking_ramp_4m", hiddenInCore: true);
            AddProp(bp, "CoreBarrier_Trim_S", "MarketStreet", new Vector3(0f, 0f, -60.5f), Vector3.zero, "shared_core_barrier_4m");
            AddProp(bp, "CoreBarrier_Trim_N", "CivicAvenue", new Vector3(0f, 0f, 60.5f), Vector3.zero, "shared_core_barrier_4m");

            // ==================== SPAWNS PER LAYOUT (12 home, 12 flip, 40 FFA) ====================
            var alphaHomeFull = BuildSpawnGrid(new Vector3(-30f, 0f, -106f), new Vector3(30f, 0f, -94f), 6, 2);
            var bravoHomeFull = BuildSpawnGrid(new Vector3(-30f, 0f, 94f), new Vector3(30f, 0f, 106f), 6, 2);
            var alphaFlipFull = BuildSpawnGrid(new Vector3(-68f, 0f, 94f), new Vector3(-42f, 0f, 106f), 6, 2);
            var bravoFlipFull = BuildSpawnGrid(new Vector3(42f, 0f, -106f), new Vector3(68f, 0f, -94f), 6, 2);
            var ffaFull = BuildDistributedFfaSpawns(40, maxHalfX: 124f, maxHalfZ: 100f);

            var alphaHomeCore = BuildSpawnGrid(new Vector3(-22f, 0f, -57.5f), new Vector3(22f, 0f, -53.5f), 6, 2);
            var bravoHomeCore = BuildSpawnGrid(new Vector3(-22f, 0f, 53.5f), new Vector3(22f, 0f, 57.5f), 6, 2);
            var alphaFlipCore = BuildSpawnGrid(new Vector3(-68f, 0f, 52f), new Vector3(-36f, 0f, 57f), 6, 2);
            var bravoFlipCore = BuildSpawnGrid(new Vector3(36f, 0f, -57f), new Vector3(68f, 0f, -52f), 6, 2);
            var ffaCore = BuildDistributedFfaSpawns(40, maxHalfX: 88f, maxHalfZ: 54f);

            bp.layoutSpawns = new List<MapBlueprintLayoutSpawns>
            {
                new MapBlueprintLayoutSpawns
                {
                    layout = MapLayout.Core,
                    alphaHome = alphaHomeCore,
                    bravoHome = bravoHomeCore,
                    alphaFlip = alphaFlipCore,
                    bravoFlip = bravoFlipCore,
                    ffa = ffaCore
                },
                new MapBlueprintLayoutSpawns
                {
                    layout = MapLayout.Full,
                    alphaHome = alphaHomeFull,
                    bravoHome = bravoHomeFull,
                    alphaFlip = alphaFlipFull,
                    bravoFlip = bravoFlipFull,
                    ffa = ffaFull
                },
                new MapBlueprintLayoutSpawns
                {
                    layout = MapLayout.Warfront,
                    alphaHome = new List<Vector3>(alphaHomeFull),
                    bravoHome = new List<Vector3>(bravoHomeFull),
                    alphaFlip = new List<Vector3>(alphaFlipFull),
                    bravoFlip = new List<Vector3>(bravoFlipFull),
                    ffa = new List<Vector3>(ffaFull)
                }
            };

            // ==================== OBJECTIVES PER LAYOUT (MAPS_SPEC Section 5.1) ====================
            var fullObjectives = new List<MapBlueprintObjectiveDef>
            {
                new MapBlueprintObjectiveDef { label = "A", center = new Vector3(-92f, 1.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "B", center = new Vector3(0f, -2.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "C", center = new Vector3(92f, 1.5f, 0f), size = new Vector3(10f, 4f, 10f) }
            };

            var coreObjectives = new List<MapBlueprintObjectiveDef>
            {
                new MapBlueprintObjectiveDef { label = "A", center = new Vector3(-76f, 1.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "B", center = new Vector3(0f, -2.5f, 0f), size = new Vector3(10f, 4f, 10f) },
                new MapBlueprintObjectiveDef { label = "C", center = new Vector3(76f, 1.5f, 0f), size = new Vector3(10f, 4f, 10f) }
            };

            bp.layoutObjectives = new List<MapBlueprintLayoutObjectives>
            {
                new MapBlueprintLayoutObjectives { layout = MapLayout.Core, objectives = coreObjectives },
                new MapBlueprintLayoutObjectives { layout = MapLayout.Full, objectives = fullObjectives },
                new MapBlueprintLayoutObjectives { layout = MapLayout.Warfront, objectives = new List<MapBlueprintObjectiveDef>(fullObjectives) }
            };
        }

        private static string ResolveZoneName(float x, float z)
        {
            if (z <= -86f) return "SouthBoulevard";
            if (z >= 86f) return "TramDepot";
            if (z < -38f)
            {
                if (x < -48f) return "MedHub";
                if (x > 48f) return "FreightYard";
                return "MarketStreet";
            }
            if (z > 38f)
            {
                if (x < -48f) return "CivicTower";
                if (x > 48f) return "ParkingDeck";
                return "CivicAvenue";
            }
            if (x < -48f) return "WestArcade";
            if (x > 48f) return "ConstructionAtrium";
            return "TransitPlaza";
        }

        private static void AddFloor(MapBlueprint bp, string name, string zone, Vector3 pos, Vector3 size, bool hiddenInCore = false)
        {
            bp.floors.Add(new MapBoxGeoDef { name = name, zoneName = zone, position = pos, size = size, isHiddenInCore = hiddenInCore });
        }

        private static void AddWall(MapBlueprint bp, string name, string zone, Vector3 pos, Vector3 size, bool hiddenInCore = false)
        {
            bp.walls.Add(new MapBoxGeoDef { name = name, zoneName = zone, position = pos, size = size, isHiddenInCore = hiddenInCore });
        }

        private static void AddCover(MapBlueprint bp, string name, string zone, Vector3 pos, Vector3 size, bool full, bool hiddenInCore = false, string prefabId = null)
        {
            bp.covers.Add(new MapCoverDef { name = name, zoneName = zone, position = pos, size = size, isFullCover = full, isHiddenInCore = hiddenInCore, prefabId = prefabId });
        }

        private static void AddProp(MapBlueprint bp, string name, string zone, Vector3 pos, Vector3 rotEuler, string prefabId, bool hiddenInCore = false, Vector3 scale = default)
        {
            bp.props.Add(new MapPropDef
            {
                name = name,
                zoneName = zone,
                position = pos,
                rotationEuler = rotEuler,
                scale = scale == Vector3.zero ? Vector3.one : scale,
                prefabId = prefabId,
                isHiddenInCore = hiddenInCore,
                keepColliders = false
            });
        }

        private static void AddRamp(MapBlueprint bp, string name, string zone, Vector3 start, Vector3 end, float width)
        {
            bp.ramps.Add(new MapRampDef { name = name, zoneName = zone, start = start, end = end, width = width, thickness = 0.6f });
        }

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

        private static List<Vector3> BuildDistributedFfaSpawns(int count, float maxHalfX, float maxHalfZ)
        {
            var result = new List<Vector3>(count);
            int cols = 8;
            int rows = 5;
            for (int r = 0; r < rows; r++)
            {
                float tz = (r + 0.5f) / rows;
                float z = Mathf.Lerp(-maxHalfZ, maxHalfZ, tz);
                for (int c = 0; c < cols; c++)
                {
                    if (result.Count >= count) return result;
                    float tx = (c + 0.5f) / cols;
                    float x = Mathf.Lerp(-maxHalfX, maxHalfX, tx);
                    // Nudge out of sunken plaza edge / obelisk
                    float y = (Mathf.Abs(x) < 22f && Mathf.Abs(z) < 18f) ? -4f : 0f;
                    if (Mathf.Abs(x) < 6f && Mathf.Abs(z) < 6f) x += 9f;
                    result.Add(new Vector3(x, y, z));
                }
            }
            return result;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }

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
