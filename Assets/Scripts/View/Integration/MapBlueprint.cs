using System;
using System.Collections.Generic;
using FPS.Core.Match;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Lookup entry mapping a blueprint prefabId to a modular kit prefab for Phase 4 art swaps.
    /// </summary>
    [Serializable]
    public struct MapKitEntry
    {
        public string prefabId;
        public GameObject prefab;
    }

    /// <summary>
    /// Optional prefab lookup table referenced by <see cref="MapBlueprint"/>.
    /// Unmapped prefabIds fall back cleanly to graybox primitives in MapSceneGenerator.
    /// </summary>
    [CreateAssetMenu(fileName = "MapKitCatalog", menuName = "Vanguard/Maps/Map Kit Catalog")]
    public sealed class MapKitCatalog : ScriptableObject
    {
        [SerializeField] private List<MapKitEntry> entries = new List<MapKitEntry>();

        public IReadOnlyList<MapKitEntry> Entries => entries;

        public bool TryGetPrefab(string prefabId, out GameObject prefab)
        {
            if (!string.IsNullOrEmpty(prefabId) && entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (string.Equals(entries[i].prefabId, prefabId, StringComparison.Ordinal) && entries[i].prefab != null)
                    {
                        prefab = entries[i].prefab;
                        return true;
                    }
                }
            }

            prefab = null;
            return false;
        }
    }

    public enum MapTraversalLinkType
    {
        Drop = 0,
        JumpPad = 1,
        Ladder = 2,
        Zipline = 3,
        TetherAnchor = 4
    }

    [Serializable]
    public struct MapZoneDef
    {
        public string zoneName;
        public Vector3 center;
        public Vector3 size;
        public int minTier;
        public int maxTier;
        public bool isPowerPosition;

        public Bounds WorldBounds => new Bounds(center, size);
    }

    [Serializable]
    public struct MapBoxGeoDef
    {
        public string name;
        public string zoneName;
        public Vector3 position;
        public Vector3 size;
        public Vector3 rotationEuler;
        public string prefabId;
        public Color colorTint;
        public bool isHiddenInCore;
        public bool isCoreOnly;
    }

    [Serializable]
    public struct MapRampDef
    {
        public string name;
        public string zoneName;
        public Vector3 start;
        public Vector3 end;
        public float width;
        public float thickness;
        public string prefabId;
        public Color colorTint;
        public bool isHiddenInCore;

        public float SlopeDegrees
        {
            get
            {
                Vector3 delta = end - start;
                float horizontal = new Vector2(delta.x, delta.z).magnitude;
                if (horizontal <= 0.001f) return 90f;
                return Mathf.Atan2(Mathf.Abs(delta.y), horizontal) * Mathf.Rad2Deg;
            }
        }
    }

    [Serializable]
    public struct MapCoverDef
    {
        public string name;
        public string zoneName;
        public Vector3 position;
        public Vector3 size;
        public Vector3 rotationEuler;
        public bool isFullCover;
        public string prefabId;
        public Color colorTint;
        public bool isHiddenInCore;
    }

    [Serializable]
    public struct MapDoorwayDef
    {
        public string name;
        public string zoneName;
        public Vector3 position;
        public Vector3 rotationEuler;
        public float wallWidth;
        public float wallHeight;
        public float wallThickness;
        public float openingWidth;
        public float openingHeight;
        public string prefabId;
        public Color colorTint;
    }

    [Serializable]
    public struct MapTraversalLinkDef
    {
        public string name;
        public MapTraversalLinkType type;
        public Vector3 start;
        public Vector3 end;
        public float width;
        public float liftVelocity;
        public bool bidirectional;
        public string prefabId;
    }

    [Serializable]
    public struct MapPropDef
    {
        public string name;
        public string zoneName;
        public Vector3 position;
        public Vector3 rotationEuler;
        public Vector3 scale;
        public string prefabId;
        public bool isHiddenInCore;
        public bool keepColliders;
    }

    [Serializable]
    public struct MapBlueprintObjectiveDef
    {
        public string label;
        public Vector3 center;
        public Vector3 size;
    }

    [Serializable]
    public class MapBlueprintLayoutSpawns
    {
        public MapLayout layout = MapLayout.Core;
        public List<Vector3> alphaHome = new List<Vector3>();
        public List<Vector3> bravoHome = new List<Vector3>();
        public List<Vector3> alphaFlip = new List<Vector3>();
        public List<Vector3> bravoFlip = new List<Vector3>();
        public List<Vector3> ffa = new List<Vector3>();
    }

    [Serializable]
    public class MapBlueprintLayoutObjectives
    {
        public MapLayout layout = MapLayout.Core;
        public List<MapBlueprintObjectiveDef> objectives = new List<MapBlueprintObjectiveDef>();
    }

    /// <summary>
    /// Data-driven blueprint describing an entire multiplayer map (MAPS_SPEC Sections 3, 4, and 6).
    /// Consumed by MapSceneGenerator to build a scene and bake NavMesh deterministically.
    /// </summary>
    [CreateAssetMenu(fileName = "NewMapBlueprint", menuName = "Vanguard/Maps/Map Blueprint")]
    public sealed class MapBlueprint : ScriptableObject
    {
        public const float MaxRampSlopeDegrees = 35.0f;
        public const float MinDoorwayWidthMeters = 2.4f;
        public const float MinDoorwayHeightMeters = 2.8f;
        public const float LowCoverHeightMeters = 1.0f;
        public const float FullCoverHeightMeters = 2.2f;
        public const float MaxTetherAnchorReachMeters = 22.0f;
        public const float DefaultJumpPadLiftMeters = 9.0f;

        [Header("Identity")]
        public string mapId = "mp_test_arena";
        public string displayName = "Test Arena";
        public string sceneName = "MP_TestArena";

        [Header("World Bounds & Grounding")]
        public Vector3 worldBoundsCenter = Vector3.zero;
        public Vector3 worldBoundsSize = new Vector3(80f, 20f, 72f);
        public float minWalkableY = -4f;
        public float maxWalkableY = 12f;
        public float walkSpeed = 7.0f;
        public float sprintSpeed = 9.5f;
        public float cameraFarClip = 220.0f;

        [Header("Boundaries")]
        public float killVolumeY = -10f;
        public bool hasSoftBoundary = true;
        public Vector3 softBoundaryCenter = new Vector3(0f, 4f, 0f);
        public Vector3 softBoundarySize = new Vector3(84f, 24f, 76f);
        public float softBoundaryReturnTimeoutSec = 5.0f;

        [Header("Home Zones (TDM Side Flip)")]
        public bool hasExplicitHomeZones = true;
        public Vector3 alphaHomeZoneMin = new Vector3(-20f, -2f, -36f);
        public Vector3 alphaHomeZoneMax = new Vector3(20f, 8f, -24f);
        public Vector3 bravoHomeZoneMin = new Vector3(-20f, -2f, 24f);
        public Vector3 bravoHomeZoneMax = new Vector3(20f, 8f, 36f);

        [Header("Art Swap Catalog (Optional)")]
        public MapKitCatalog kitCatalog;

        [Header("Zones & Geometry")]
        public List<MapZoneDef> zones = new List<MapZoneDef>();
        public List<MapBoxGeoDef> floors = new List<MapBoxGeoDef>();
        public List<MapBoxGeoDef> walls = new List<MapBoxGeoDef>();
        public List<MapRampDef> ramps = new List<MapRampDef>();
        public List<MapCoverDef> covers = new List<MapCoverDef>();
        public List<MapDoorwayDef> doorways = new List<MapDoorwayDef>();
        public List<MapBoxGeoDef> coreSectorBarriers = new List<MapBoxGeoDef>();
        public List<MapPropDef> props = new List<MapPropDef>();

        [Header("Traversal")]
        public List<MapTraversalLinkDef> traversalLinks = new List<MapTraversalLinkDef>();

        [Header("Spawns & Objectives Per Layout")]
        public List<MapBlueprintLayoutSpawns> layoutSpawns = new List<MapBlueprintLayoutSpawns>();
        public List<MapBlueprintLayoutObjectives> layoutObjectives = new List<MapBlueprintLayoutObjectives>();

        public List<string> ValidateMetrics()
        {
            var issues = new List<string>();

            for (int i = 0; i < ramps.Count; i++)
            {
                float slope = ramps[i].SlopeDegrees;
                if (slope > MaxRampSlopeDegrees + 0.01f)
                {
                    issues.Add($"Ramp '{ramps[i].name}' slope {slope:F1} deg exceeds {MaxRampSlopeDegrees:F1} deg limit.");
                }
            }

            for (int i = 0; i < doorways.Count; i++)
            {
                MapDoorwayDef d = doorways[i];
                if (d.openingWidth < MinDoorwayWidthMeters || d.openingHeight < MinDoorwayHeightMeters)
                {
                    issues.Add($"Doorway '{d.name}' ({d.openingWidth:F2}x{d.openingHeight:F2}m) is below {MinDoorwayWidthMeters:F1}x{MinDoorwayHeightMeters:F1}m minimum.");
                }
            }

            for (int i = 0; i < traversalLinks.Count; i++)
            {
                MapTraversalLinkDef link = traversalLinks[i];
                if (link.type == MapTraversalLinkType.TetherAnchor)
                {
                    float reach = Vector3.Distance(link.start, link.end);
                    if (reach > MaxTetherAnchorReachMeters + 0.01f)
                    {
                        issues.Add($"TetherAnchor '{link.name}' reach {reach:F1}m exceeds {MaxTetherAnchorReachMeters:F1}m limit.");
                    }
                }
            }

            return issues;
        }
    }
}
