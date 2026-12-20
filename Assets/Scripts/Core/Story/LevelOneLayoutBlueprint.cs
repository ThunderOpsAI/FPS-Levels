using System;
using System.Collections.Generic;
using FPS.Core.Match;

namespace FPS.Core.Story
{
    public enum LevelObstacleType
    {
        LadderClimb = 0,
        MantleLedge = 1,
        VaultBarricade = 2,
        JumpGap = 3,
        HazardZone = 4,
        MovingPlatform = 5,
        Zipline = 6,
        JumpPad = 7
    }

    public readonly struct LevelObstacleSpec
    {
        public string Id { get; }
        public LevelObstacleType Type { get; }
        public string SectorId { get; }
        public CoreVector3 Position { get; }
        public CoreVector3 Size { get; }
        public CoreVector3 TargetPosition { get; }
        public float TraversalHeightMeters { get; }
        public float DamagePerSecond { get; }
        public float LaunchImpulse { get; }
        public bool IsRequiredForProgression { get; }

        public LevelObstacleSpec(
            string id,
            LevelObstacleType type,
            string sectorId,
            CoreVector3 position,
            CoreVector3 size,
            CoreVector3 targetPosition,
            float traversalHeightMeters = 0f,
            float damagePerSecond = 0f,
            float launchImpulse = 0f,
            bool isRequiredForProgression = true)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Type = type;
            SectorId = sectorId ?? string.Empty;
            Position = position;
            Size = size;
            TargetPosition = targetPosition;
            TraversalHeightMeters = traversalHeightMeters;
            DamagePerSecond = damagePerSecond;
            LaunchImpulse = launchImpulse;
            IsRequiredForProgression = isRequiredForProgression;
        }
    }

    public readonly struct LevelSectorSpec
    {
        public int Index { get; }
        public string CheckpointId { get; }
        public string DisplayName { get; }
        public CoreVector3 Center { get; }
        public CoreVector3 HalfExtents { get; }
        public CoreVector3 AmbushSpawnPosition { get; }
        public int AmbushSquadSize { get; }

        public LevelSectorSpec(
            int index,
            string checkpointId,
            string displayName,
            CoreVector3 center,
            CoreVector3 halfExtents,
            CoreVector3 ambushSpawnPosition,
            int ambushSquadSize)
        {
            Index = index;
            CheckpointId = checkpointId ?? throw new ArgumentNullException(nameof(checkpointId));
            DisplayName = displayName ?? string.Empty;
            Center = center;
            HalfExtents = halfExtents;
            AmbushSpawnPosition = ambushSpawnPosition;
            AmbushSquadSize = Math.Max(0, ambushSquadSize);
        }
    }

    /// <summary>
    /// Deterministic pure-C# spatial blueprint for Level 1 (4x scale: 144m x 144m, halfSize = 72m)
    /// across 6 sectors with traversal obstacles, checkpoints, and ambush coordinates.
    /// </summary>
    public static class LevelOneLayoutBlueprint
    {
        public const float FacilitySizeMeters = 144f;
        public const float HalfSizeMeters = 72f;
        public const int SectorCount = 6;

        private static readonly LevelSectorSpec[] Sectors =
        {
            new LevelSectorSpec(
                0, "cp_entry_trench", "Entry Trench",
                new CoreVector3(-54f, 0f, -54f),
                new CoreVector3(16f, 6f, 16f),
                new CoreVector3(-42f, 0f, -46f),
                3),
            new LevelSectorSpec(
                1, "cp_cargo_yard", "Cargo Yard",
                new CoreVector3(-18f, 0f, -44f),
                new CoreVector3(20f, 8f, 18f),
                new CoreVector3(-10f, 0f, -34f),
                4),
            new LevelSectorSpec(
                2, "cp_climb_tower", "Climb Tower",
                new CoreVector3(26f, 4f, -32f),
                new CoreVector3(16f, 14f, 16f),
                new CoreVector3(30f, 8f, -24f),
                4),
            new LevelSectorSpec(
                3, "cp_conduit_bridge", "Conduit Bridge",
                new CoreVector3(36f, 8f, 10f),
                new CoreVector3(18f, 10f, 20f),
                new CoreVector3(42f, 8f, 18f),
                5),
            new LevelSectorSpec(
                4, "cp_reactor_catwalk", "Reactor Catwalk",
                new CoreVector3(-6f, 6f, 42f),
                new CoreVector3(22f, 12f, 18f),
                new CoreVector3(-14f, 6f, 48f),
                5),
            new LevelSectorSpec(
                5, "cp_extraction_dock", "Extraction Dock",
                new CoreVector3(-50f, 2f, 52f),
                new CoreVector3(18f, 10f, 18f),
                new CoreVector3(-44f, 2f, 44f),
                6)
        };

        private static readonly LevelObstacleSpec[] Obstacles =
        {
            new LevelObstacleSpec(
                "obs_entry_vault_01", LevelObstacleType.VaultBarricade, "cp_entry_trench",
                new CoreVector3(-46f, 0.5f, -52f),
                new CoreVector3(4f, 1.1f, 0.8f),
                new CoreVector3(-44f, 0f, -50f),
                traversalHeightMeters: 1.1f),

            new LevelObstacleSpec(
                "obs_cargo_mantle_01", LevelObstacleType.MantleLedge, "cp_cargo_yard",
                new CoreVector3(-22f, 1.2f, -40f),
                new CoreVector3(5f, 2.2f, 3f),
                new CoreVector3(-20f, 2.2f, -38f),
                traversalHeightMeters: 2.2f),

            new LevelObstacleSpec(
                "obs_cargo_hazard_01", LevelObstacleType.HazardZone, "cp_cargo_yard",
                new CoreVector3(-12f, 0f, -48f),
                new CoreVector3(8f, 0.4f, 6f),
                new CoreVector3(-12f, 0f, -48f),
                damagePerSecond: 18f,
                isRequiredForProgression: false),

            new LevelObstacleSpec(
                "obs_tower_ladder_01", LevelObstacleType.LadderClimb, "cp_climb_tower",
                new CoreVector3(22f, 0f, -36f),
                new CoreVector3(1.2f, 8f, 0.6f),
                new CoreVector3(22f, 8f, -34f),
                traversalHeightMeters: 8f),

            new LevelObstacleSpec(
                "obs_tower_jumppad_01", LevelObstacleType.JumpPad, "cp_climb_tower",
                new CoreVector3(32f, 4f, -26f),
                new CoreVector3(2.5f, 0.4f, 2.5f),
                new CoreVector3(34f, 10f, -14f),
                traversalHeightMeters: 6f,
                launchImpulse: 14.5f,
                isRequiredForProgression: false),

            new LevelObstacleSpec(
                "obs_conduit_gap_01", LevelObstacleType.JumpGap, "cp_conduit_bridge",
                new CoreVector3(36f, 8f, -2f),
                new CoreVector3(6f, 1f, 5.5f),
                new CoreVector3(36f, 8f, 5f),
                traversalHeightMeters: 0f),

            new LevelObstacleSpec(
                "obs_conduit_platform_01", LevelObstacleType.MovingPlatform, "cp_conduit_bridge",
                new CoreVector3(42f, 8f, 12f),
                new CoreVector3(4.5f, 0.6f, 4.5f),
                new CoreVector3(28f, 8f, 22f),
                traversalHeightMeters: 0f),

            new LevelObstacleSpec(
                "obs_reactor_zipline_01", LevelObstacleType.Zipline, "cp_reactor_catwalk",
                new CoreVector3(14f, 10f, 34f),
                new CoreVector3(1.5f, 1.5f, 1.5f),
                new CoreVector3(-12f, 6f, 42f),
                traversalHeightMeters: -4f),

            new LevelObstacleSpec(
                "obs_reactor_hazard_02", LevelObstacleType.HazardZone, "cp_reactor_catwalk",
                new CoreVector3(-6f, 5.5f, 36f),
                new CoreVector3(10f, 0.5f, 6f),
                new CoreVector3(-6f, 5.5f, 36f),
                damagePerSecond: 24f,
                isRequiredForProgression: false),

            new LevelObstacleSpec(
                "obs_extract_vault_02", LevelObstacleType.VaultBarricade, "cp_extraction_dock",
                new CoreVector3(-38f, 2.5f, 48f),
                new CoreVector3(5f, 1.1f, 0.9f),
                new CoreVector3(-42f, 2f, 50f),
                traversalHeightMeters: 1.1f)
        };

        public static IReadOnlyList<LevelSectorSpec> GetSectors() => Sectors;

        public static IReadOnlyList<LevelObstacleSpec> GetObstacles() => Obstacles;

        public static IReadOnlyList<CoreVector3> GetCheckpointPositions()
        {
            var result = new CoreVector3[Sectors.Length];
            for (int i = 0; i < Sectors.Length; i++)
            {
                result[i] = Sectors[i].Center;
            }

            return result;
        }

        public static IReadOnlyList<CoreVector3> GetAmbushPositions()
        {
            var result = new CoreVector3[Sectors.Length];
            for (int i = 0; i < Sectors.Length; i++)
            {
                result[i] = Sectors[i].AmbushSpawnPosition;
            }

            return result;
        }

        public static bool IsWithinBounds(in CoreVector3 point)
        {
            return Math.Abs(point.X) <= HalfSizeMeters && Math.Abs(point.Z) <= HalfSizeMeters;
        }

        public static bool ValidateTraversalReachability(out string failingObstacleId)
        {
            for (int i = 0; i < Obstacles.Length; i++)
            {
                LevelObstacleSpec obs = Obstacles[i];
                if (obs.Type == LevelObstacleType.JumpPad &&
                    obs.TraversalHeightMeters > FPS.Core.Models.TraversalGadgetEnvelope.JumpPadVerticalLiftMeters)
                {
                    failingObstacleId = obs.Id;
                    return false;
                }

                if ((obs.Type == LevelObstacleType.MantleLedge || obs.Type == LevelObstacleType.VaultBarricade) &&
                    obs.TraversalHeightMeters > FPS.Core.Models.TraversalGadgetEnvelope.JetpackMaxVerticalLiftMeters)
                {
                    failingObstacleId = obs.Id;
                    return false;
                }

                if (obs.Type == LevelObstacleType.Zipline)
                {
                    float dx = obs.TargetPosition.X - obs.Position.X;
                    float dy = obs.TargetPosition.Y - obs.Position.Y;
                    float dz = obs.TargetPosition.Z - obs.Position.Z;
                    float distSq = dx * dx + dy * dy + dz * dz;
                    float maxR = FPS.Core.Models.TraversalGadgetEnvelope.GrappleMaxRangeMeters;
                    if (distSq > maxR * maxR)
                    {
                        failingObstacleId = obs.Id;
                        return false;
                    }
                }
            }

            failingObstacleId = null;
            return true;
        }
    }
}
