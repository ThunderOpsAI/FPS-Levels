using System;
using System.Collections.Generic;
using System.IO;
using FPS.Core.Match;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using VanguardBreach.View.Integration;

namespace VanguardBreach.Editor
{
    /// <summary>
    /// Deterministic data-driven map scene generator (MAPS_SPEC Section 4 & Section 6).
    /// Builds exact hierarchy, bakes NavMesh via com.unity.ai.navigation, wires MapDefinition,
    /// and preserves _Props/Manual across scene regenerations.
    /// </summary>
    public static class MapSceneGenerator
    {
        public const string TestArenaBlueprintPath = "Assets/Data/Maps/MP_TestArena_Blueprint.asset";
        public const string TestArenaScenePath = "Assets/Scenes/MP_TestArena.unity";

        private static Material s_floorMat;
        private static Material s_wallMat;
        private static Material s_rampMat;
        private static Material s_coverMat;
        private static Material s_linkMat;
        private static Material s_barrierMat;
        private static Material s_objMat;

        [MenuItem("Tools/Vanguard/Maps/Build Test Map")]
        public static void BuildTestMapMenu()
        {
            MapBlueprint blueprint = CreateOrUpdateTestArenaBlueprint();
            BuildSceneFromBlueprint(blueprint);
        }

        public static MapBlueprint CreateOrUpdateTestArenaBlueprint()
        {
            EnsureFolder("Assets/Data");
            EnsureFolder("Assets/Data/Maps");

            MapBlueprint bp = AssetDatabase.LoadAssetAtPath<MapBlueprint>(TestArenaBlueprintPath);
            if (bp == null)
            {
                bp = ScriptableObject.CreateInstance<MapBlueprint>();
                AssetDatabase.CreateAsset(bp, TestArenaBlueprintPath);
            }

            PopulateTestArenaBlueprint(bp);
            EditorUtility.SetDirty(bp);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return bp;
        }

        public static void PopulateTestArenaBlueprint(MapBlueprint bp)
        {
            bp.mapId = "mp_test_arena";
            bp.displayName = "Test Arena";
            bp.sceneName = "MP_TestArena";

            bp.worldBoundsCenter = new Vector3(0f, 4f, 0f);
            bp.worldBoundsSize = new Vector3(80f, 16f, 72f);
            bp.minWalkableY = -2f;
            bp.maxWalkableY = 10f;
            bp.walkSpeed = 7.0f;
            bp.sprintSpeed = 9.5f;

            bp.killVolumeY = -10f;
            bp.hasSoftBoundary = true;
            bp.softBoundaryCenter = new Vector3(0f, 4f, 0f);
            bp.softBoundarySize = new Vector3(84f, 24f, 76f);
            bp.softBoundaryReturnTimeoutSec = 5.0f;

            bp.hasExplicitHomeZones = true;
            bp.alphaHomeZoneMin = new Vector3(-22f, -1f, -36f);
            bp.alphaHomeZoneMax = new Vector3(22f, 6f, -24f);
            bp.bravoHomeZoneMin = new Vector3(-22f, -1f, 24f);
            bp.bravoHomeZoneMax = new Vector3(22f, 6f, 36f);

            bp.zones = new List<MapZoneDef>
            {
                new MapZoneDef { zoneName = "AlphaHome", center = new Vector3(0f, 2f, -30f), size = new Vector3(80f, 8f, 12f), minTier = 0, maxTier = 0, isPowerPosition = false },
                new MapZoneDef { zoneName = "BravoHome", center = new Vector3(0f, 2f, 30f), size = new Vector3(80f, 8f, 12f), minTier = 0, maxTier = 0, isPowerPosition = false },
                new MapZoneDef { zoneName = "WestLane", center = new Vector3(-29f, 2f, 0f), size = new Vector3(22f, 8f, 48f), minTier = 0, maxTier = 0, isPowerPosition = false },
                new MapZoneDef { zoneName = "EastLane", center = new Vector3(29f, 2f, 0f), size = new Vector3(22f, 8f, 48f), minTier = 0, maxTier = 0, isPowerPosition = false },
                new MapZoneDef { zoneName = "MidGround", center = new Vector3(0f, 1.5f, 0f), size = new Vector3(36f, 5f, 48f), minTier = 0, maxTier = 0, isPowerPosition = false },
                new MapZoneDef { zoneName = "Overlook", center = new Vector3(0f, 5.5f, 0f), size = new Vector3(30f, 5f, 22f), minTier = 1, maxTier = 1, isPowerPosition = true }
            };

            bp.floors = new List<MapBoxGeoDef>
            {
                // L0 main floor (top surface at y = 0)
                new MapBoxGeoDef { name = "L0_MainFloor", zoneName = "MidGround", position = new Vector3(0f, -0.5f, 0f), size = new Vector3(80f, 1f, 72f), colorTint = new Color(0.24f, 0.27f, 0.31f) },
                // L1 mid deck (top surface at y = 4)
                new MapBoxGeoDef { name = "L1_MidDeck", zoneName = "Overlook", position = new Vector3(0f, 3.5f, 0f), size = new Vector3(26f, 1f, 20f), colorTint = new Color(0.32f, 0.36f, 0.42f) }
            };

            bp.walls = new List<MapBoxGeoDef>
            {
                // Perimeter walls
                new MapBoxGeoDef { name = "Wall_North", zoneName = "BravoHome", position = new Vector3(0f, 5f, 36.5f), size = new Vector3(82f, 10f, 1f), colorTint = new Color(0.18f, 0.21f, 0.25f) },
                new MapBoxGeoDef { name = "Wall_South", zoneName = "AlphaHome", position = new Vector3(0f, 5f, -36.5f), size = new Vector3(82f, 10f, 1f), colorTint = new Color(0.18f, 0.21f, 0.25f) },
                new MapBoxGeoDef { name = "Wall_West", zoneName = "WestLane", position = new Vector3(-40.5f, 5f, 0f), size = new Vector3(1f, 10f, 72f), colorTint = new Color(0.18f, 0.21f, 0.25f) },
                new MapBoxGeoDef { name = "Wall_East", zoneName = "EastLane", position = new Vector3(40.5f, 5f, 0f), size = new Vector3(1f, 10f, 72f), colorTint = new Color(0.18f, 0.21f, 0.25f) },

                // Alpha home front walls with 3 exits: West (-24..-20), Center (-2..+2), East (+20..+24)
                new MapBoxGeoDef { name = "AlphaWall_FarW", zoneName = "AlphaHome", position = new Vector3(-32f, 2.25f, -24f), size = new Vector3(16f, 4.5f, 1f) },
                new MapBoxGeoDef { name = "AlphaWall_MidW", zoneName = "AlphaHome", position = new Vector3(-11f, 2.25f, -24f), size = new Vector3(18f, 4.5f, 1f) },
                new MapBoxGeoDef { name = "AlphaWall_MidE", zoneName = "AlphaHome", position = new Vector3(11f, 2.25f, -24f), size = new Vector3(18f, 4.5f, 1f) },
                new MapBoxGeoDef { name = "AlphaWall_FarE", zoneName = "AlphaHome", position = new Vector3(32f, 2.25f, -24f), size = new Vector3(16f, 4.5f, 1f) },
                // Center exit LOS baffle
                new MapBoxGeoDef { name = "AlphaBaffle_Center", zoneName = "MidGround", position = new Vector3(0f, 1.8f, -20f), size = new Vector3(8f, 3.6f, 1.2f) },

                // Bravo home front walls (mirrored 3 exits)
                new MapBoxGeoDef { name = "BravoWall_FarW", zoneName = "BravoHome", position = new Vector3(-32f, 2.25f, 24f), size = new Vector3(16f, 4.5f, 1f) },
                new MapBoxGeoDef { name = "BravoWall_MidW", zoneName = "BravoHome", position = new Vector3(-11f, 2.25f, 24f), size = new Vector3(18f, 4.5f, 1f) },
                new MapBoxGeoDef { name = "BravoWall_MidE", zoneName = "BravoHome", position = new Vector3(11f, 2.25f, 24f), size = new Vector3(18f, 4.5f, 1f) },
                new MapBoxGeoDef { name = "BravoWall_FarE", zoneName = "BravoHome", position = new Vector3(32f, 2.25f, 24f), size = new Vector3(16f, 4.5f, 1f) },
                // Center exit LOS baffle
                new MapBoxGeoDef { name = "BravoBaffle_Center", zoneName = "MidGround", position = new Vector3(0f, 1.8f, 20f), size = new Vector3(8f, 3.6f, 1.2f) },

                // West & East lane sightline breakers (< 40m ground sightlines)
                new MapBoxGeoDef { name = "WestLane_ChicaneS", zoneName = "WestLane", position = new Vector3(-31f, 1.6f, -11f), size = new Vector3(10f, 3.2f, 1.2f) },
                new MapBoxGeoDef { name = "WestLane_ChicaneN", zoneName = "WestLane", position = new Vector3(-25f, 1.6f, 11f), size = new Vector3(10f, 3.2f, 1.2f) },
                new MapBoxGeoDef { name = "EastLane_ChicaneS", zoneName = "EastLane", position = new Vector3(31f, 1.6f, -11f), size = new Vector3(10f, 3.2f, 1.2f) },
                new MapBoxGeoDef { name = "EastLane_ChicaneN", zoneName = "EastLane", position = new Vector3(25f, 1.6f, 11f), size = new Vector3(10f, 3.2f, 1.2f) },

                // Central L1_MidDeck support pier (breaks diagonal >40m under-deck sightlines)
                new MapBoxGeoDef { name = "MidDeck_SupportPier", zoneName = "MidGround", position = new Vector3(0f, 1.5f, 0f), size = new Vector3(12f, 3.0f, 6f), colorTint = new Color(0.26f, 0.29f, 0.34f) },

                // Lane divider pillars with cross-links at Z = ±12 and Z = 0
                new MapBoxGeoDef { name = "Divider_WS", zoneName = "MidGround", position = new Vector3(-16f, 1.8f, -10f), size = new Vector3(1.2f, 3.6f, 12f) },
                new MapBoxGeoDef { name = "Divider_WN", zoneName = "MidGround", position = new Vector3(-16f, 1.8f, 10f), size = new Vector3(1.2f, 3.6f, 12f) },
                new MapBoxGeoDef { name = "Divider_ES", zoneName = "MidGround", position = new Vector3(16f, 1.8f, -10f), size = new Vector3(1.2f, 3.6f, 12f) },
                new MapBoxGeoDef { name = "Divider_EN", zoneName = "MidGround", position = new Vector3(16f, 1.8f, 10f), size = new Vector3(1.2f, 3.6f, 12f) }
            };

            // Two independent walking routes from L0 (0m) to L1 (+4m), slope = atan(4/12) = 18.4 deg <= 35 deg.
            bp.ramps = new List<MapRampDef>
            {
                new MapRampDef { name = "Ramp_West_L0_L1", zoneName = "WestLane", start = new Vector3(-25f, 0f, 0f), end = new Vector3(-12.5f, 4f, 0f), width = 5f, thickness = 0.6f, colorTint = new Color(0.38f, 0.43f, 0.48f) },
                new MapRampDef { name = "Ramp_East_L0_L1", zoneName = "EastLane", start = new Vector3(25f, 0f, 0f), end = new Vector3(12.5f, 4f, 0f), width = 5f, thickness = 0.6f, colorTint = new Color(0.38f, 0.43f, 0.48f) }
            };

            bp.covers = new List<MapCoverDef>
            {
                new MapCoverDef { name = "Cover_MidLow_S", zoneName = "MidGround", position = new Vector3(-6f, 0.5f, -14f), size = new Vector3(3.2f, MapBlueprint.LowCoverHeightMeters, 1.0f), isFullCover = false },
                new MapCoverDef { name = "Cover_MidLow_N", zoneName = "MidGround", position = new Vector3(6f, 0.5f, 14f), size = new Vector3(3.2f, MapBlueprint.LowCoverHeightMeters, 1.0f), isFullCover = false },
                new MapCoverDef { name = "Cover_L1_Full_W", zoneName = "Overlook", position = new Vector3(-6f, 5.1f, 0f), size = new Vector3(1.0f, MapBlueprint.FullCoverHeightMeters, 3.6f), isFullCover = true },
                new MapCoverDef { name = "Cover_L1_Full_E", zoneName = "Overlook", position = new Vector3(6f, 5.1f, 0f), size = new Vector3(1.0f, MapBlueprint.FullCoverHeightMeters, 3.6f), isFullCover = true }
            };

            bp.doorways = new List<MapDoorwayDef>();

            // Traversal links: symmetric jump pads (L0 -> L1) from both sides + drop links (L1 -> L0)
            bp.traversalLinks = new List<MapTraversalLinkDef>
            {
                new MapTraversalLinkDef
                {
                    name = "JumpPad_SouthToMidDeck",
                    type = MapTraversalLinkType.JumpPad,
                    start = new Vector3(0f, 0f, -13f),
                    end = new Vector3(0f, 4f, -8.5f),
                    width = 2.6f,
                    liftVelocity = MapBlueprint.DefaultJumpPadLiftMeters,
                    bidirectional = false
                },
                new MapTraversalLinkDef
                {
                    name = "JumpPad_NorthToMidDeck",
                    type = MapTraversalLinkType.JumpPad,
                    start = new Vector3(0f, 0f, 13f),
                    end = new Vector3(0f, 4f, 8.5f),
                    width = 2.6f,
                    liftVelocity = MapBlueprint.DefaultJumpPadLiftMeters,
                    bidirectional = false
                },
                new MapTraversalLinkDef
                {
                    name = "Drop_MidDeckToNorth",
                    type = MapTraversalLinkType.Drop,
                    start = new Vector3(4f, 4f, 8.5f),
                    end = new Vector3(4f, 0f, 13f),
                    width = 2.4f,
                    liftVelocity = 0f,
                    bidirectional = false
                },
                new MapTraversalLinkDef
                {
                    name = "Drop_MidDeckToSouth",
                    type = MapTraversalLinkType.Drop,
                    start = new Vector3(-4f, 4f, -8.5f),
                    end = new Vector3(-4f, 0f, -13f),
                    width = 2.4f,
                    liftVelocity = 0f,
                    bidirectional = false
                }
            };

            bp.coreSectorBarriers = new List<MapBoxGeoDef>();

            // Spawns per layout (Core & Full)
            var alphaHomeCore = BuildSpawnGrid(new Vector3(-16f, 0f, -33f), new Vector3(16f, 0f, -27.5f), 6, 2);
            var bravoHomeCore = BuildSpawnGrid(new Vector3(-16f, 0f, 27.5f), new Vector3(16f, 0f, 33f), 6, 2);
            var alphaFlip = new List<Vector3>
            {
                new Vector3(-28f, 0f, 28f), new Vector3(-28f, 0f, 32f),
                new Vector3(28f, 0f, 28f), new Vector3(28f, 0f, 32f)
            };
            var bravoFlip = new List<Vector3>
            {
                new Vector3(-28f, 0f, -28f), new Vector3(-28f, 0f, -32f),
                new Vector3(28f, 0f, -28f), new Vector3(28f, 0f, -32f)
            };
            var ffaCore = new List<Vector3>
            {
                new Vector3(-32f, 0f, -20f), new Vector3(-32f, 0f, 20f),
                new Vector3(32f, 0f, -20f), new Vector3(32f, 0f, 20f),
                new Vector3(-12f, 0f, -29f), new Vector3(12f, 0f, -29f),
                new Vector3(-12f, 0f, 29f), new Vector3(12f, 0f, 29f),
                new Vector3(-28f, 0f, -5f), new Vector3(28f, 0f, 5f),
                new Vector3(-6f, 4f, -6f), new Vector3(6f, 4f, 6f)
            };

            bp.layoutSpawns = new List<MapBlueprintLayoutSpawns>
            {
                new MapBlueprintLayoutSpawns
                {
                    layout = MapLayout.Core,
                    alphaHome = new List<Vector3>(alphaHomeCore),
                    bravoHome = new List<Vector3>(bravoHomeCore),
                    alphaFlip = new List<Vector3>(alphaFlip),
                    bravoFlip = new List<Vector3>(bravoFlip),
                    ffa = new List<Vector3>(ffaCore)
                },
                new MapBlueprintLayoutSpawns
                {
                    layout = MapLayout.Full,
                    alphaHome = new List<Vector3>(alphaHomeCore),
                    bravoHome = new List<Vector3>(bravoHomeCore),
                    alphaFlip = new List<Vector3>(alphaFlip),
                    bravoFlip = new List<Vector3>(bravoFlip),
                    ffa = new List<Vector3>(ffaCore)
                }
            };

            var objs = new List<MapBlueprintObjectiveDef>
            {
                new MapBlueprintObjectiveDef { label = "A", center = new Vector3(-29f, 1.5f, 0f), size = new Vector3(8f, 4f, 8f) },
                new MapBlueprintObjectiveDef { label = "B", center = new Vector3(0f, 5.5f, 0f), size = new Vector3(8f, 4f, 8f) },
                new MapBlueprintObjectiveDef { label = "C", center = new Vector3(29f, 1.5f, 0f), size = new Vector3(8f, 4f, 8f) }
            };

            bp.layoutObjectives = new List<MapBlueprintLayoutObjectives>
            {
                new MapBlueprintLayoutObjectives { layout = MapLayout.Core, objectives = new List<MapBlueprintObjectiveDef>(objs) },
                new MapBlueprintLayoutObjectives { layout = MapLayout.Full, objectives = new List<MapBlueprintObjectiveDef>(objs) }
            };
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

        /// <summary>
        /// Builds or regenerates the scene described by <paramref name="blueprint"/>,
        /// preserving any existing <c>_Props/Manual</c> subtree.
        /// </summary>
        public static Scene BuildSceneFromBlueprint(MapBlueprint blueprint, string explicitScenePath = null, bool saveScene = true)
        {
            if (blueprint == null)
            {
                throw new ArgumentNullException(nameof(blueprint));
            }

            List<string> metricIssues = blueprint.ValidateMetrics();
            for (int i = 0; i < metricIssues.Count; i++)
            {
                Debug.LogWarning($"[MapSceneGenerator] {blueprint.mapId}: {metricIssues[i]}");
            }

            string scenePath = !string.IsNullOrEmpty(explicitScenePath)
                ? explicitScenePath
                : $"Assets/Scenes/{blueprint.sceneName}.unity";

            Scene scene;
            Transform preservedManualProps = null;
            GameObject tempManualHolder = null;

            if (File.Exists(scenePath))
            {
                scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                GameObject existingProps = FindRootObject(scene, "_Props");
                if (existingProps != null)
                {
                    Transform manual = existingProps.transform.Find("Manual");
                    if (manual != null)
                    {
                        manual.SetParent(null, worldPositionStays: true);
                        preservedManualProps = manual;
                        tempManualHolder = manual.gameObject;
                    }
                }

                // Clear generated Section 4 roots only.
                DestroyRootIfPresent(scene, "_Map");
                DestroyRootIfPresent(scene, "_Geo");
                DestroyRootIfPresent(scene, "_Props");
                DestroyRootIfPresent(scene, "_Lighting");
                DestroyRootIfPresent(scene, "_Traversal");
                DestroyRootIfPresent(scene, "_Gameplay");
                DestroyRootIfPresent(scene, "_Nav");
                DestroyRootIfPresent(scene, "_Audio");
            }
            else
            {
                EnsureFolder("Assets/Scenes");
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            EnsureMaterials();

            // Exact Section 4 hierarchy
            var mapRoot = new GameObject("_Map");
            var geoRoot = new GameObject("_Geo");
            var propsRoot = new GameObject("_Props");
            var lightingRoot = new GameObject("_Lighting");
            var traversalRoot = new GameObject("_Traversal");
            var gameplayRoot = new GameObject("_Gameplay");
            var navRoot = new GameObject("_Nav");
            var audioRoot = new GameObject("_Audio");

            if (preservedManualProps != null)
            {
                preservedManualProps.SetParent(propsRoot.transform, worldPositionStays: true);
                preservedManualProps.name = "Manual";
            }
            else
            {
                var manual = new GameObject("Manual");
                manual.transform.SetParent(propsRoot.transform, false);
            }

            // Zone sub-roots under _Geo and _Props
            var geoZoneRoots = new Dictionary<string, Transform>(StringComparer.Ordinal);
            var propZoneRoots = new Dictionary<string, Transform>(StringComparer.Ordinal);
            for (int i = 0; i < blueprint.zones.Count; i++)
            {
                string zn = string.IsNullOrEmpty(blueprint.zones[i].zoneName) ? $"Zone_{i}" : blueprint.zones[i].zoneName;
                if (!geoZoneRoots.ContainsKey(zn))
                {
                    var g = new GameObject(zn);
                    g.transform.SetParent(geoRoot.transform, false);
                    geoZoneRoots[zn] = g.transform;

                    var p = new GameObject(zn);
                    p.transform.SetParent(propsRoot.transform, false);
                    propZoneRoots[zn] = p.transform;
                }
            }

            Transform GetGeoParent(string zoneName)
            {
                if (!string.IsNullOrEmpty(zoneName) && geoZoneRoots.TryGetValue(zoneName, out Transform t))
                {
                    return t;
                }
                return geoRoot.transform;
            }

            // Core disabled renderers hook
            var coreDisabledRoot = new GameObject("CoreDisabledRenderers");
            coreDisabledRoot.transform.SetParent(geoRoot.transform, false);

            // Floors
            for (int i = 0; i < blueprint.floors.Count; i++)
            {
                MapBoxGeoDef f = blueprint.floors[i];
                Transform parent = f.isHiddenInCore ? coreDisabledRoot.transform : GetGeoParent(f.zoneName);
                CreateBoxOrPrefab(blueprint.kitCatalog, parent, f.name, f.position, f.size, f.rotationEuler, f.prefabId, s_floorMat, f.colorTint, isStaticNav: true);
            }

            // Walls
            for (int i = 0; i < blueprint.walls.Count; i++)
            {
                MapBoxGeoDef w = blueprint.walls[i];
                Transform parent = w.isHiddenInCore ? coreDisabledRoot.transform : GetGeoParent(w.zoneName);
                CreateBoxOrPrefab(blueprint.kitCatalog, parent, w.name, w.position, w.size, w.rotationEuler, w.prefabId, s_wallMat, w.colorTint, isStaticNav: true);
            }

            // Ramps
            for (int i = 0; i < blueprint.ramps.Count; i++)
            {
                MapRampDef r = blueprint.ramps[i];
                Transform parent = r.isHiddenInCore ? coreDisabledRoot.transform : GetGeoParent(r.zoneName);
                CreateRamp(blueprint.kitCatalog, parent, r);
            }

            // Covers
            for (int i = 0; i < blueprint.covers.Count; i++)
            {
                MapCoverDef c = blueprint.covers[i];
                Transform parent = c.isHiddenInCore ? coreDisabledRoot.transform : GetGeoParent(c.zoneName);
                CreateBoxOrPrefab(blueprint.kitCatalog, parent, c.name, c.position, c.size, c.rotationEuler, c.prefabId, s_coverMat, c.colorTint, isStaticNav: true, alignPrefabBottom: true);
            }

            // Decorative / modular art props (Phase 4 — colliders stripped by default so NavMesh stays untouched)
            if (blueprint.props != null)
            {
                Transform GetPropParent(string zoneName, bool hiddenInCore)
                {
                    if (hiddenInCore) return coreDisabledRoot.transform;
                    if (!string.IsNullOrEmpty(zoneName) && propZoneRoots.TryGetValue(zoneName, out Transform pt))
                    {
                        return pt;
                    }
                    return propsRoot.transform;
                }

                for (int i = 0; i < blueprint.props.Count; i++)
                {
                    MapPropDef p = blueprint.props[i];
                    if (blueprint.kitCatalog == null || !blueprint.kitCatalog.TryGetPrefab(p.prefabId, out GameObject propPrefab))
                    {
                        continue;
                    }

                    Transform parent = GetPropParent(p.zoneName, p.isHiddenInCore);
                    var propGo = (GameObject)PrefabUtility.InstantiatePrefab(propPrefab, parent);
                    propGo.name = string.IsNullOrEmpty(p.name) ? p.prefabId : p.name;
                    propGo.transform.position = p.position;
                    propGo.transform.rotation = Quaternion.Euler(p.rotationEuler);
                    propGo.transform.localScale = p.scale == Vector3.zero ? Vector3.one : p.scale;
                    propGo.isStatic = true;

                    if (!p.keepColliders)
                    {
                        foreach (Collider col in propGo.GetComponentsInChildren<Collider>(true))
                        {
                            UnityEngine.Object.DestroyImmediate(col);
                        }
                    }
                }
            }

            // Doorways
            for (int i = 0; i < blueprint.doorways.Count; i++)
            {
                MapDoorwayDef d = blueprint.doorways[i];
                CreateDoorway(GetGeoParent(d.zoneName), d);
            }

            // Lighting
            var sunGo = new GameObject("SunLight", typeof(Light));
            sunGo.transform.SetParent(lightingRoot.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            Light sun = sunGo.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.color = new Color(0.92f, 0.95f, 1f);
            sun.shadows = LightShadows.Soft;

            // Traversal (NavMeshLink components under _Traversal)
            for (int i = 0; i < blueprint.traversalLinks.Count; i++)
            {
                CreateTraversalLink(blueprint.kitCatalog, traversalRoot.transform, blueprint.traversalLinks[i]);
            }

            // Gameplay sub-hierarchy
            var spawnsRoot = new GameObject("Spawns");
            spawnsRoot.transform.SetParent(gameplayRoot.transform, false);
            var objectivesRoot = new GameObject("Objectives");
            objectivesRoot.transform.SetParent(gameplayRoot.transform, false);
            var boundariesRoot = new GameObject("Boundaries");
            boundariesRoot.transform.SetParent(gameplayRoot.transform, false);

            var coreBarriersRoot = new GameObject("CoreSectorBarriers");
            coreBarriersRoot.transform.SetParent(boundariesRoot.transform, false);
            for (int i = 0; i < blueprint.coreSectorBarriers.Count; i++)
            {
                MapBoxGeoDef b = blueprint.coreSectorBarriers[i];
                CreateBoxOrPrefab(blueprint.kitCatalog, coreBarriersRoot.transform, b.name, b.position, b.size, b.rotationEuler, b.prefabId, s_barrierMat, b.colorTint, isStaticNav: false);
            }

            // Per-layout spawns
            var spawnSets = new List<MapLayoutSpawnSet>();
            var waypoints = new List<Transform>();
            for (int i = 0; i < blueprint.layoutSpawns.Count; i++)
            {
                MapBlueprintLayoutSpawns src = blueprint.layoutSpawns[i];
                var layoutGo = new GameObject(src.layout.ToString());
                layoutGo.transform.SetParent(spawnsRoot.transform, false);

                spawnSets.Add(new MapLayoutSpawnSet
                {
                    layout = src.layout,
                    alphaHomeSpawns = CreateSpawnGroup(layoutGo.transform, "AlphaHome", src.alphaHome),
                    bravoHomeSpawns = CreateSpawnGroup(layoutGo.transform, "BravoHome", src.bravoHome),
                    alphaFlipSpawns = CreateSpawnGroup(layoutGo.transform, "AlphaFlip", src.alphaFlip),
                    bravoFlipSpawns = CreateSpawnGroup(layoutGo.transform, "BravoFlip", src.bravoFlip),
                    ffaSpawns = CreateSpawnGroup(layoutGo.transform, "FFA", src.ffa)
                });
            }

            // Per-layout objectives
            var objectiveSets = new List<MapLayoutObjectiveSet>();
            for (int i = 0; i < blueprint.layoutObjectives.Count; i++)
            {
                MapBlueprintLayoutObjectives src = blueprint.layoutObjectives[i];
                var layoutGo = new GameObject(src.layout.ToString());
                layoutGo.transform.SetParent(objectivesRoot.transform, false);

                var vols = new DominationPointVolume[src.objectives.Count];
                for (int o = 0; o < src.objectives.Count; o++)
                {
                    MapBlueprintObjectiveDef def = src.objectives[o];
                    var objGo = new GameObject($"Point_{def.label}");
                    objGo.transform.SetParent(layoutGo.transform, false);
                    objGo.transform.position = def.center;

                    var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    marker.name = "Marker";
                    marker.transform.SetParent(objGo.transform, false);
                    marker.transform.localPosition = new Vector3(0f, -def.size.y * 0.5f + 0.08f, 0f);
                    marker.transform.localScale = new Vector3(def.size.x * 0.5f, 0.08f, def.size.z * 0.5f);
                    if (marker.TryGetComponent(out Collider mc)) UnityEngine.Object.DestroyImmediate(mc);
                    if (marker.TryGetComponent(out Renderer mr)) mr.sharedMaterial = s_objMat;

                    vols[o] = new DominationPointVolume
                    {
                        label = def.label,
                        anchor = objGo.transform,
                        center = def.center,
                        size = def.size
                    };

                    if (src.layout == MapLayout.Core)
                    {
                        waypoints.Add(objGo.transform);
                    }
                }

                objectiveSets.Add(new MapLayoutObjectiveSet
                {
                    layout = src.layout,
                    dominationPoints = vols
                });
            }

            // Convert zones
            var zoneVolumes = new MapZoneVolume[blueprint.zones.Count];
            for (int i = 0; i < blueprint.zones.Count; i++)
            {
                MapZoneDef z = blueprint.zones[i];
                zoneVolumes[i] = new MapZoneVolume
                {
                    zoneName = z.zoneName,
                    center = z.center,
                    size = z.size,
                    minTier = z.minTier,
                    maxTier = z.maxTier,
                    isPowerPosition = z.isPowerPosition
                };
            }

            // Wire MapDefinition on _Map
            MapDefinition mapDef = mapRoot.AddComponent<MapDefinition>();
            mapDef.ConfigurePhase1(
                blueprint.mapId,
                blueprint.displayName,
                MapLayout.Core,
                blueprint.worldBoundsCenter,
                blueprint.worldBoundsSize,
                blueprint.minWalkableY,
                blueprint.maxWalkableY,
                blueprint.killVolumeY,
                blueprint.hasSoftBoundary,
                blueprint.softBoundaryCenter,
                blueprint.softBoundarySize,
                blueprint.softBoundaryReturnTimeoutSec,
                blueprint.hasExplicitHomeZones,
                blueprint.alphaHomeZoneMin,
                blueprint.alphaHomeZoneMax,
                blueprint.bravoHomeZoneMin,
                blueprint.bravoHomeZoneMax,
                zoneVolumes,
                spawnSets.ToArray(),
                objectiveSets.ToArray(),
                waypoints.ToArray(),
                coreBarriersRoot,
                coreDisabledRoot);

            mapDef.SetCameraFarClip(blueprint.cameraFarClip);

            // Bake NavMesh with the full map open (CoreSectorBarriers disabled, CoreDisabledRenderers enabled)
            // so Full and Warfront layouts have complete uninterrupted NavMesh connectivity.
            bool prevBarriersActive = coreBarriersRoot.activeSelf;
            bool prevOuterActive = coreDisabledRoot.activeSelf;
            coreBarriersRoot.SetActive(false);
            coreDisabledRoot.SetActive(true);
            Physics.SyncTransforms();
            NavMeshSurface surface = navRoot.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            coreBarriersRoot.SetActive(prevBarriersActive);
            coreDisabledRoot.SetActive(prevOuterActive);
            mapDef.ApplyLayoutVisibility(MapLayout.Core);

            // Audio root placeholder (ambient anchor)
            var ambGo = new GameObject("AmbientAnchor");
            ambGo.transform.SetParent(audioRoot.transform, false);

            // Ignore temp variable warning cleanly
            if (tempManualHolder != null && tempManualHolder.transform.parent == null)
            {
                tempManualHolder.transform.SetParent(propsRoot.transform, true);
            }

            if (saveScene)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, scenePath);
            }

            return scene;
        }

        private static Transform[] CreateSpawnGroup(Transform parent, string groupName, List<Vector3> points)
        {
            var groupGo = new GameObject(groupName);
            groupGo.transform.SetParent(parent, false);
            if (points == null || points.Count == 0)
            {
                return Array.Empty<Transform>();
            }

            var result = new Transform[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                var sp = new GameObject($"{groupName}_{i:00}");
                sp.transform.SetParent(groupGo.transform, false);
                sp.transform.position = points[i];
                result[i] = sp.transform;
            }
            return result;
        }

        private static GameObject CreateBoxOrPrefab(
            MapKitCatalog catalog,
            Transform parent,
            string name,
            Vector3 position,
            Vector3 size,
            Vector3 rotationEuler,
            string prefabId,
            Material fallbackMat,
            Color tint,
            bool isStaticNav,
            bool alignPrefabBottom = false)
        {
            GameObject go;
            if (catalog != null && catalog.TryGetPrefab(prefabId, out GameObject prefab))
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                go.name = string.IsNullOrEmpty(name) ? prefabId : name;
                go.transform.position = alignPrefabBottom
                    ? new Vector3(position.x, position.y - size.y * 0.5f, position.z)
                    : position;
                go.transform.rotation = Quaternion.Euler(rotationEuler);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = string.IsNullOrEmpty(name) ? "Block" : name;
                go.transform.SetParent(parent, false);
                go.transform.position = position;
                go.transform.rotation = Quaternion.Euler(rotationEuler);
                go.transform.localScale = size;
                if (go.TryGetComponent(out Renderer rend))
                {
                    rend.sharedMaterial = fallbackMat;
                }
            }

            if (isStaticNav)
            {
                go.isStatic = true;
            }

            return go;
        }

        private static void CreateRamp(MapKitCatalog catalog, Transform parent, MapRampDef r)
        {
            Vector3 delta = r.end - r.start;
            float length = delta.magnitude;
            if (length <= 0.01f)
            {
                return;
            }

            Vector3 mid = (r.start + r.end) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);
            // Offset down by half thickness so top surface aligns with start->end line.
            Vector3 upNormal = rot * Vector3.up;
            Vector3 center = mid - upNormal * (r.thickness * 0.5f);

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = string.IsNullOrEmpty(r.name) ? "Ramp" : r.name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = rot;
            go.transform.localScale = new Vector3(Mathf.Max(1f, r.width), Mathf.Max(0.1f, r.thickness), length + 0.6f);
            go.isStatic = true;
            if (go.TryGetComponent(out Renderer rend))
            {
                rend.sharedMaterial = s_rampMat;
            }
        }

        private static void CreateDoorway(Transform parent, MapDoorwayDef d)
        {
            var root = new GameObject(string.IsNullOrEmpty(d.name) ? "Doorway" : d.name);
            root.transform.SetParent(parent, false);
            root.transform.position = d.position;
            root.transform.rotation = Quaternion.Euler(d.rotationEuler);

            float sideW = Mathf.Max(0.5f, (d.wallWidth - d.openingWidth) * 0.5f);
            float headerH = Mathf.Max(0.3f, d.wallHeight - d.openingHeight);

            CreateLocalChildBox(root.transform, "LeftPillar", new Vector3(-(d.openingWidth + sideW) * 0.5f, d.wallHeight * 0.5f, 0f), new Vector3(sideW, d.wallHeight, d.wallThickness));
            CreateLocalChildBox(root.transform, "RightPillar", new Vector3((d.openingWidth + sideW) * 0.5f, d.wallHeight * 0.5f, 0f), new Vector3(sideW, d.wallHeight, d.wallThickness));
            CreateLocalChildBox(root.transform, "Header", new Vector3(0f, d.openingHeight + headerH * 0.5f, 0f), new Vector3(d.openingWidth, headerH, d.wallThickness));
        }

        private static void CreateLocalChildBox(Transform parent, string name, Vector3 localPos, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = size;
            go.isStatic = true;
            if (go.TryGetComponent(out Renderer rend))
            {
                rend.sharedMaterial = s_wallMat;
            }
        }

        private static void CreateTraversalLink(MapKitCatalog catalog, Transform parent, MapTraversalLinkDef def)
        {
            var linkGo = new GameObject(string.IsNullOrEmpty(def.name) ? def.type.ToString() : def.name);
            linkGo.transform.SetParent(parent, false);
            linkGo.transform.position = Vector3.zero;

            NavMeshLink navLink = linkGo.AddComponent<NavMeshLink>();
            navLink.startPoint = def.start;
            navLink.endPoint = def.end;
            navLink.width = Mathf.Max(0.5f, def.width);
            navLink.bidirectional = def.bidirectional;
            navLink.autoUpdate = false;

            // Traversal visual marker (no collider so it never blocks NavMesh).
            if (catalog != null && catalog.TryGetPrefab(def.prefabId, out GameObject linkPrefab))
            {
                var marker = (GameObject)PrefabUtility.InstantiatePrefab(linkPrefab, linkGo.transform);
                marker.name = "Marker";
                marker.transform.position = def.start;
                marker.transform.rotation = Quaternion.identity;
                foreach (Collider c in marker.GetComponentsInChildren<Collider>(true))
                {
                    UnityEngine.Object.DestroyImmediate(c);
                }
            }
            else
            {
                var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = "Marker";
                marker.transform.SetParent(linkGo.transform, false);
                marker.transform.position = def.start + Vector3.up * 0.08f;
                marker.transform.localScale = new Vector3(1.8f, 0.16f, 1.8f);
                if (marker.TryGetComponent(out Collider c)) UnityEngine.Object.DestroyImmediate(c);
                if (marker.TryGetComponent(out Renderer r)) r.sharedMaterial = s_linkMat;
            }
        }

        private static void EnsureMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            s_floorMat = s_floorMat != null ? s_floorMat : CreateMat(lit, "MP_Graybox_Floor", new Color(0.24f, 0.27f, 0.31f));
            s_wallMat = s_wallMat != null ? s_wallMat : CreateMat(lit, "MP_Graybox_Wall", new Color(0.32f, 0.36f, 0.42f));
            s_rampMat = s_rampMat != null ? s_rampMat : CreateMat(lit, "MP_Graybox_Ramp", new Color(0.38f, 0.43f, 0.48f));
            s_coverMat = s_coverMat != null ? s_coverMat : CreateMat(lit, "MP_Graybox_Cover", new Color(0.45f, 0.42f, 0.36f));
            s_linkMat = s_linkMat != null ? s_linkMat : CreateMat(lit, "MP_Graybox_Link", new Color(0.18f, 0.85f, 0.96f));
            s_barrierMat = s_barrierMat != null ? s_barrierMat : CreateMat(lit, "MP_Graybox_Barrier", new Color(0.95f, 0.35f, 0.22f));
            s_objMat = s_objMat != null ? s_objMat : CreateMat(lit, "MP_Graybox_Objective", new Color(0.96f, 0.72f, 0.20f));
        }

        private static Material CreateMat(Shader shader, string name, Color color)
        {
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            return mat;
        }

        private static GameObject FindRootObject(Scene scene, string rootName)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null && string.Equals(roots[i].name, rootName, StringComparison.Ordinal))
                {
                    return roots[i];
                }
            }
            return null;
        }

        private static void DestroyRootIfPresent(Scene scene, string rootName)
        {
            GameObject root = FindRootObject(scene, rootName);
            if (root != null)
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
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
