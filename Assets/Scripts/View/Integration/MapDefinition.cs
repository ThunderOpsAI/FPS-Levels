using System;
using System.Collections.Generic;
using FPS.Core.Match;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Serializable box capture volume for Domination objectives (MAPS_SPEC B7).
    /// </summary>
    [Serializable]
    public struct DominationPointVolume
    {
        public string label;
        public Transform anchor;
        public Vector3 center;
        public Vector3 size;

        public Bounds GetWorldBounds()
        {
            Vector3 worldCenter = anchor != null ? anchor.position : center;
            Vector3 worldSize = new Vector3(
                Mathf.Max(0.5f, size.x > 0f ? size.x : 8f),
                Mathf.Max(0.5f, size.y > 0f ? size.y : 4f),
                Mathf.Max(0.5f, size.z > 0f ? size.z : 8f));
            return new Bounds(worldCenter, worldSize);
        }
    }

    /// <summary>
    /// Named zone metadata for HUD/minimap callouts and sightline validation (MAPS_SPEC Section 4 & 6).
    /// </summary>
    [Serializable]
    public struct MapZoneVolume
    {
        public string zoneName;
        public Vector3 center;
        public Vector3 size;
        public int minTier;
        public int maxTier;
        public bool isPowerPosition;

        public Bounds WorldBounds => new Bounds(center, size);

        public bool Contains(Vector3 worldPos) => WorldBounds.Contains(worldPos);
    }

    /// <summary>
    /// Per-layout spawn transform sets for Core, Full, and Warfront.
    /// </summary>
    [Serializable]
    public struct MapLayoutSpawnSet
    {
        public MapLayout layout;
        public Transform[] alphaHomeSpawns;
        public Transform[] bravoHomeSpawns;
        public Transform[] alphaFlipSpawns;
        public Transform[] bravoFlipSpawns;
        public Transform[] ffaSpawns;
    }

    /// <summary>
    /// Per-layout Domination objective volumes for Core, Full, and Warfront.
    /// </summary>
    [Serializable]
    public struct MapLayoutObjectiveSet
    {
        public MapLayout layout;
        public DominationPointVolume[] dominationPoints;
    }

    /// <summary>
    /// Map data contract (MAPS_SPEC B1, B3, B7, B11 & Phase 1).
    /// When present in a scene, ArenaRuntimeBootstrap reads geometry bounds, spawns, objectives,
    /// zones, boundaries, and grounding limits from this component and skips ArenaLevelBuilder.Build.
    /// </summary>
    public sealed class MapDefinition : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string mapId = "arena_foundry";
        [SerializeField] private string displayName = "Foundry Sector";
        [SerializeField] private MapLayout activeLayout = MapLayout.Core;

        [Header("Bounds & Grounding (B3)")]
        [SerializeField] private Vector3 boundsCenter = Vector3.zero;
        [SerializeField] private Vector3 boundsSize = new Vector3(72f, 20f, 72f);
        [SerializeField] private float minWalkableY = -5.5f;
        [SerializeField] private float maxWalkableY = 13.5f;
        [SerializeField] private float maxBotStepHeight = 2.0f;
        [SerializeField] private float cameraFarClip = 220.0f;

        [Header("Boundaries (Phase 1)")]
        [SerializeField] private float killVolumeY = -12f;
        [SerializeField] private bool hasSoftBoundary;
        [SerializeField] private Vector3 softBoundaryCenter = Vector3.zero;
        [SerializeField] private Vector3 softBoundarySize = new Vector3(84f, 24f, 84f);
        [SerializeField] private float softBoundaryReturnTimeoutSec = 5.0f;

        [Header("Core Layout Visibility Hooks (Phase 1)")]
        [SerializeField] private GameObject coreSectorBarriersRoot;
        [SerializeField] private GameObject coreDisabledRenderersRoot;

        [Header("Named Zones (Phase 1)")]
        [SerializeField] private MapZoneVolume[] zones = Array.Empty<MapZoneVolume>();

        [Header("Spawns — Flat Fallback (Phase 0)")]
        [SerializeField] private Transform[] alphaHomeSpawns = Array.Empty<Transform>();
        [SerializeField] private Transform[] bravoHomeSpawns = Array.Empty<Transform>();
        [SerializeField] private Transform[] alphaFlipSpawns = Array.Empty<Transform>();
        [SerializeField] private Transform[] bravoFlipSpawns = Array.Empty<Transform>();
        [SerializeField] private Transform[] ffaSpawns = Array.Empty<Transform>();
        [SerializeField] private Transform[] patrolWaypoints = Array.Empty<Transform>();

        [Header("Spawns — Per Layout (Phase 1)")]
        [SerializeField] private MapLayoutSpawnSet[] layoutSpawns = Array.Empty<MapLayoutSpawnSet>();

        [Header("Home Zones (B11 TDM Side Flip)")]
        [SerializeField] private bool hasExplicitHomeZones;
        [SerializeField] private Vector3 alphaHomeZoneMin = new Vector3(-36f, -5.5f, -36f);
        [SerializeField] private Vector3 alphaHomeZoneMax = new Vector3(36f, 13.5f, -18f);
        [SerializeField] private Vector3 bravoHomeZoneMin = new Vector3(-36f, -5.5f, 18f);
        [SerializeField] private Vector3 bravoHomeZoneMax = new Vector3(36f, 13.5f, 36f);

        [Header("Objectives — Flat Fallback (Phase 0)")]
        [SerializeField] private DominationPointVolume[] dominationPoints = Array.Empty<DominationPointVolume>();

        [Header("Objectives — Per Layout (Phase 1)")]
        [SerializeField] private MapLayoutObjectiveSet[] layoutObjectives = Array.Empty<MapLayoutObjectiveSet>();

        public string MapId => mapId;
        public string DisplayName => displayName;
        public MapLayout ActiveLayout => activeLayout;
        public Bounds WorldBounds => new Bounds(boundsCenter, boundsSize);
        public float MinWalkableY => minWalkableY;
        public float MaxWalkableY => maxWalkableY;
        public float MaxBotStepHeight => maxBotStepHeight;
        public float CameraFarClip => cameraFarClip;
        public float KillVolumeY => killVolumeY;

        public void SetCameraFarClip(float farClipMeters)
        {
            cameraFarClip = Mathf.Clamp(farClipMeters, 50f, 1000f);
        }
        public bool HasSoftBoundary => hasSoftBoundary;
        public Bounds SoftBoundaryBounds => new Bounds(softBoundaryCenter, softBoundarySize);
        public float SoftBoundaryReturnTimeoutSec => Mathf.Max(0.5f, softBoundaryReturnTimeoutSec);
        public GameObject CoreSectorBarriersRoot => coreSectorBarriersRoot;
        public GameObject CoreDisabledRenderersRoot => coreDisabledRenderersRoot;
        public IReadOnlyList<MapZoneVolume> Zones => zones ?? Array.Empty<MapZoneVolume>();
        public bool HasExplicitHomeZones => hasExplicitHomeZones;
        public Vector3 AlphaHomeZoneMin => alphaHomeZoneMin;
        public Vector3 AlphaHomeZoneMax => alphaHomeZoneMax;
        public Vector3 BravoHomeZoneMin => bravoHomeZoneMin;
        public Vector3 BravoHomeZoneMax => bravoHomeZoneMax;
        public int DominationPointCount => dominationPoints != null ? dominationPoints.Length : 0;

        public void ConfigureForTest(
            string id,
            string name,
            Vector3 center,
            Vector3 size,
            float minY,
            float maxY,
            Transform[] alphaSpawns = null,
            Transform[] bravoSpawns = null,
            DominationPointVolume[] objectives = null,
            Transform[] waypoints = null,
            Transform[] ffa = null,
            Transform[] alphaFlip = null,
            Transform[] bravoFlip = null,
            float stepHeight = 2.0f)
        {
            mapId = id ?? "test_map";
            displayName = name ?? "Test Map";
            boundsCenter = center;
            boundsSize = size;
            minWalkableY = minY;
            maxWalkableY = maxY;
            maxBotStepHeight = stepHeight;
            alphaHomeSpawns = alphaSpawns ?? Array.Empty<Transform>();
            bravoHomeSpawns = bravoSpawns ?? Array.Empty<Transform>();
            alphaFlipSpawns = alphaFlip ?? Array.Empty<Transform>();
            bravoFlipSpawns = bravoFlip ?? Array.Empty<Transform>();
            ffaSpawns = ffa ?? Array.Empty<Transform>();
            patrolWaypoints = waypoints ?? Array.Empty<Transform>();
            dominationPoints = objectives ?? Array.Empty<DominationPointVolume>();
        }

        public void ConfigurePhase1(
            string id,
            string name,
            MapLayout defaultLayout,
            Vector3 center,
            Vector3 size,
            float minY,
            float maxY,
            float killY,
            bool enableSoftBoundary,
            Vector3 softCenter,
            Vector3 softSize,
            float softTimeoutSec,
            bool explicitHomeZones,
            Vector3 aHomeMin,
            Vector3 aHomeMax,
            Vector3 bHomeMin,
            Vector3 bHomeMax,
            MapZoneVolume[] zoneVolumes,
            MapLayoutSpawnSet[] perLayoutSpawns,
            MapLayoutObjectiveSet[] perLayoutObjectives,
            Transform[] waypoints = null,
            GameObject coreBarriers = null,
            GameObject coreDisabledRenderers = null)
        {
            mapId = id ?? "map";
            displayName = name ?? "Map";
            activeLayout = defaultLayout;
            boundsCenter = center;
            boundsSize = size;
            minWalkableY = minY;
            maxWalkableY = maxY;
            killVolumeY = killY;
            hasSoftBoundary = enableSoftBoundary;
            softBoundaryCenter = softCenter;
            softBoundarySize = softSize;
            softBoundaryReturnTimeoutSec = Mathf.Max(0.5f, softTimeoutSec);
            hasExplicitHomeZones = explicitHomeZones;
            alphaHomeZoneMin = aHomeMin;
            alphaHomeZoneMax = aHomeMax;
            bravoHomeZoneMin = bHomeMin;
            bravoHomeZoneMax = bHomeMax;
            zones = zoneVolumes ?? Array.Empty<MapZoneVolume>();
            layoutSpawns = perLayoutSpawns ?? Array.Empty<MapLayoutSpawnSet>();
            layoutObjectives = perLayoutObjectives ?? Array.Empty<MapLayoutObjectiveSet>();
            patrolWaypoints = waypoints ?? Array.Empty<Transform>();
            coreSectorBarriersRoot = coreBarriers;
            coreDisabledRenderersRoot = coreDisabledRenderers;

            // Populate flat fallback arrays from the default layout (or first available).
            if (TryGetLayoutSpawnSet(defaultLayout, out MapLayoutSpawnSet fallbackSet))
            {
                alphaHomeSpawns = fallbackSet.alphaHomeSpawns ?? Array.Empty<Transform>();
                bravoHomeSpawns = fallbackSet.bravoHomeSpawns ?? Array.Empty<Transform>();
                alphaFlipSpawns = fallbackSet.alphaFlipSpawns ?? Array.Empty<Transform>();
                bravoFlipSpawns = fallbackSet.bravoFlipSpawns ?? Array.Empty<Transform>();
                ffaSpawns = fallbackSet.ffaSpawns ?? Array.Empty<Transform>();
            }

            if (TryGetLayoutObjectiveSet(defaultLayout, out MapLayoutObjectiveSet fallbackObj))
            {
                dominationPoints = fallbackObj.dominationPoints ?? Array.Empty<DominationPointVolume>();
            }
        }

        public void ApplyLayoutVisibility(MapLayout layout)
        {
            bool isCore = layout == MapLayout.Core;
            if (coreSectorBarriersRoot != null)
            {
                coreSectorBarriersRoot.SetActive(isCore);
            }

            if (coreDisabledRenderersRoot != null)
            {
                coreDisabledRenderersRoot.SetActive(!isCore);
            }
        }

        public bool IsBelowKillVolume(Vector3 worldPos) => worldPos.y < killVolumeY;

        public bool IsOutsideSoftBoundary(Vector3 worldPos)
        {
            return hasSoftBoundary && !SoftBoundaryBounds.Contains(worldPos);
        }

        public bool TryGetZoneAt(Vector3 worldPos, out MapZoneVolume zone)
        {
            if (zones != null)
            {
                for (int i = 0; i < zones.Length; i++)
                {
                    if (zones[i].Contains(worldPos))
                    {
                        zone = zones[i];
                        return true;
                    }
                }
            }

            zone = default;
            return false;
        }

        public bool IsPointInPowerPosition(Vector3 worldPos)
        {
            if (zones != null)
            {
                for (int i = 0; i < zones.Length; i++)
                {
                    if (zones[i].isPowerPosition && zones[i].Contains(worldPos))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Phase 0 flat-array overloads (preserved for compatibility).
        public void CopyAlphaHomeSpawns(List<Vector3> outPositions) => CopyTransformPositions(alphaHomeSpawns, outPositions);
        public void CopyBravoHomeSpawns(List<Vector3> outPositions) => CopyTransformPositions(bravoHomeSpawns, outPositions);
        public void CopyAlphaFlipSpawns(List<Vector3> outPositions) => CopyTransformPositions(alphaFlipSpawns, outPositions);
        public void CopyBravoFlipSpawns(List<Vector3> outPositions) => CopyTransformPositions(bravoFlipSpawns, outPositions);
        public void CopyFfaSpawns(List<Vector3> outPositions) => CopyTransformPositions(ffaSpawns, outPositions);
        public void CopyPatrolWaypoints(List<Vector3> outPositions) => CopyTransformPositions(patrolWaypoints, outPositions);

        // Phase 1 per-layout overloads (fall back to flat arrays if layout set absent).
        public void CopyAlphaHomeSpawns(MapLayout layout, List<Vector3> outPositions)
        {
            if (TryGetLayoutSpawnSet(layout, out MapLayoutSpawnSet set) && set.alphaHomeSpawns != null && set.alphaHomeSpawns.Length > 0)
            {
                CopyTransformPositions(set.alphaHomeSpawns, outPositions);
                return;
            }
            CopyAlphaHomeSpawns(outPositions);
        }

        public void CopyBravoHomeSpawns(MapLayout layout, List<Vector3> outPositions)
        {
            if (TryGetLayoutSpawnSet(layout, out MapLayoutSpawnSet set) && set.bravoHomeSpawns != null && set.bravoHomeSpawns.Length > 0)
            {
                CopyTransformPositions(set.bravoHomeSpawns, outPositions);
                return;
            }
            CopyBravoHomeSpawns(outPositions);
        }

        public void CopyAlphaFlipSpawns(MapLayout layout, List<Vector3> outPositions)
        {
            if (TryGetLayoutSpawnSet(layout, out MapLayoutSpawnSet set) && set.alphaFlipSpawns != null && set.alphaFlipSpawns.Length > 0)
            {
                CopyTransformPositions(set.alphaFlipSpawns, outPositions);
                return;
            }
            CopyAlphaFlipSpawns(outPositions);
        }

        public void CopyBravoFlipSpawns(MapLayout layout, List<Vector3> outPositions)
        {
            if (TryGetLayoutSpawnSet(layout, out MapLayoutSpawnSet set) && set.bravoFlipSpawns != null && set.bravoFlipSpawns.Length > 0)
            {
                CopyTransformPositions(set.bravoFlipSpawns, outPositions);
                return;
            }
            CopyBravoFlipSpawns(outPositions);
        }

        public void CopyFfaSpawns(MapLayout layout, List<Vector3> outPositions)
        {
            if (TryGetLayoutSpawnSet(layout, out MapLayoutSpawnSet set) && set.ffaSpawns != null && set.ffaSpawns.Length > 0)
            {
                CopyTransformPositions(set.ffaSpawns, outPositions);
                return;
            }
            CopyFfaSpawns(outPositions);
        }

        public void CopyCapturePoints(List<Vector3> outPositions) => CopyCapturePointsFromArray(dominationPoints, outPositions);

        public void CopyCapturePoints(MapLayout layout, List<Vector3> outPositions)
        {
            if (TryGetLayoutObjectiveSet(layout, out MapLayoutObjectiveSet set) && set.dominationPoints != null && set.dominationPoints.Length > 0)
            {
                CopyCapturePointsFromArray(set.dominationPoints, outPositions);
                return;
            }
            CopyCapturePoints(outPositions);
        }

        public bool TryGetCapturePointBounds(int index, out Bounds bounds)
        {
            if (dominationPoints != null && index >= 0 && index < dominationPoints.Length)
            {
                bounds = dominationPoints[index].GetWorldBounds();
                return true;
            }

            bounds = default;
            return false;
        }

        public bool TryGetCapturePointBounds(MapLayout layout, int index, out Bounds bounds)
        {
            if (TryGetLayoutObjectiveSet(layout, out MapLayoutObjectiveSet set) && set.dominationPoints != null && index >= 0 && index < set.dominationPoints.Length)
            {
                bounds = set.dominationPoints[index].GetWorldBounds();
                return true;
            }

            return TryGetCapturePointBounds(index, out bounds);
        }

        public bool TryGetLayoutSpawnSet(MapLayout layout, out MapLayoutSpawnSet set)
        {
            if (layoutSpawns != null)
            {
                for (int i = 0; i < layoutSpawns.Length; i++)
                {
                    if (layoutSpawns[i].layout == layout)
                    {
                        set = layoutSpawns[i];
                        return true;
                    }
                }
            }

            set = default;
            return false;
        }

        public bool TryGetLayoutObjectiveSet(MapLayout layout, out MapLayoutObjectiveSet set)
        {
            if (layoutObjectives != null)
            {
                for (int i = 0; i < layoutObjectives.Length; i++)
                {
                    if (layoutObjectives[i].layout == layout)
                    {
                        set = layoutObjectives[i];
                        return true;
                    }
                }
            }

            set = default;
            return false;
        }

        public bool IsPointInAlphaHome(Vector3 position)
        {
            if (!hasExplicitHomeZones)
            {
                return false;
            }

            return position.x >= alphaHomeZoneMin.x && position.x <= alphaHomeZoneMax.x
                && position.y >= alphaHomeZoneMin.y && position.y <= alphaHomeZoneMax.y
                && position.z >= alphaHomeZoneMin.z && position.z <= alphaHomeZoneMax.z;
        }

        public bool IsPointInBravoHome(Vector3 position)
        {
            if (!hasExplicitHomeZones)
            {
                return false;
            }

            return position.x >= bravoHomeZoneMin.x && position.x <= bravoHomeZoneMax.x
                && position.y >= bravoHomeZoneMin.y && position.y <= bravoHomeZoneMax.y
                && position.z >= bravoHomeZoneMin.z && position.z <= bravoHomeZoneMax.z;
        }

        private static void CopyCapturePointsFromArray(DominationPointVolume[] array, List<Vector3> outPositions)
        {
            if (outPositions == null || array == null)
            {
                return;
            }

            for (int i = 0; i < array.Length; i++)
            {
                outPositions.Add(array[i].GetWorldBounds().center);
            }
        }

        private static void CopyTransformPositions(Transform[] transforms, List<Vector3> outPositions)
        {
            if (transforms == null || outPositions == null)
            {
                return;
            }

            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i] != null)
                {
                    outPositions.Add(transforms[i].position);
                }
            }
        }
    }
}
