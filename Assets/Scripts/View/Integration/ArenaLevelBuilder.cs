using System.Collections.Generic;
using System.Linq;
using FPS.Core.Match;
using FPS.Core.Story;
using UnityEngine;
using VanguardBreach.View.Art;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Procedural 72m x 72m multi-tier arena builder for Vanguard Breach.
    /// Builds Alpha/Bravo bunkers with sliding blast doors, Central Core & Sniper Bridge,
    /// West Cargo Bay interiors with skylight, East Foundry multi-tier catwalks,
    /// ziplines, jump pads, and grapple anchors.
    /// </summary>
    public static class ArenaLevelBuilder
    {
        public sealed class BuildOutput
        {
            public readonly List<Vector3> AlphaSpawns = new List<Vector3>();
            public readonly List<Vector3> BravoSpawns = new List<Vector3>();
            public readonly List<Vector3> CapturePoints = new List<Vector3>();
            public readonly List<Vector3> StoryCheckpoints = new List<Vector3>();
            public readonly List<Renderer> StoryCheckpointRenderers = new List<Renderer>();
            public readonly List<Vector3> StoryAmbushPositions = new List<Vector3>();
            public readonly List<Vector3> PatrolWaypoints = new List<Vector3>();
            public readonly List<Material> CheckpointArchMaterials = new List<Material>();
            public readonly List<ArenaDoor> ArmouryDoors = new List<ArenaDoor>();
            public readonly List<Level2DestructibleCoreActor> Level2PowerCores = new List<Level2DestructibleCoreActor>();
            public readonly List<Level2InteractableObjectiveActor> Level2Interactables = new List<Level2InteractableObjectiveActor>();
            public readonly List<Level2ResupplyTerminalActor> Level2ResupplyTerminals = new List<Level2ResupplyTerminalActor>();
            public Level2InteractableObjectiveActor Level2ExtractionLift;
            public ArenaDoor Level2Act2BulkheadDoor;
            public ArenaDoor Level2OuterGateDoor;
            public readonly List<ArenaDoor> Level2SecurityDoors = new List<ArenaDoor>();
            public readonly List<Level2InteractableObjectiveActor> Level2LaunchClamps = new List<Level2InteractableObjectiveActor>();
            public Level2ResupplyTerminalActor Level2Act2ResupplyTerminal;
            public readonly List<Level2DestructiblePropActor> Level2DestructibleProps = new List<Level2DestructiblePropActor>();
            public GameObject Level2ResistanceTransportShip;
            public readonly List<Level3GeneratorActor> Level3Generators = new List<Level3GeneratorActor>();
            public Level3BeaconTerminalActor Level3BeaconTerminal;
            public Level3ResupplyTerminalActor Level3ArmouryTerminal;
            public Level3ConvoyGateActor Level3ConvoyGate;
            public readonly List<GameObject> Level3ZoneRoots = new List<GameObject>();
            public Vector3 ArmouryCenter = new Vector3(54f, 0f, 58f);
            public Level1ExtractionDropshipProp DropshipProp;
            public int SharedMaterialCount;
            public int ExteriorVistaTriangles;
        }

        private sealed class Palette
        {
            public Material FloorTrim;
            public Material AlphaTrim;
            public Material BravoTrim;
            public Material WallMat;
            public Material DeckMat;
            public Material CoverMat;
            public Material DoorLeafMat;
            public Material JumpPadMat;
            public Material ZiplineMat;
            public Material AnchorMat;
            public Material LadderMat;
            public Material VaultMat;
            public Material HazardMat;
            public Material LaserTrimMat;
        }

        public static BuildOutput Build(float arenaHalfSize, GameMode mode, int storyMissionIndex = 0)
        {
            GameObject bakedArena = GameObject.Find("BakedArenaGeometry");
            if (bakedArena != null)
            {
                bakedArena.SetActive(mode == GameMode.Story && storyMissionIndex == 0);
            }
            if (mode == GameMode.Story && storyMissionIndex == 0)
            {
                return BuildLevelOne4x(Mathf.Max(LevelOneLayoutBlueprint.HalfSizeMeters, arenaHalfSize));
            }
            if (mode == GameMode.Story && storyMissionIndex == 1)
            {
                return Level2WorldBuilder.BuildOrbitalTransitDock();
            }
            if (mode == GameMode.Story && storyMissionIndex == 2)
            {
                return Level3WorldBuilder.BuildIronSpireBasin();
            }

            var output = new BuildOutput();
            float half = Mathf.Max(28f, arenaHalfSize);
            var root = new GameObject("Arena_Geometry").transform;

            SetupLighting(mode == GameMode.Story && storyMissionIndex == 1);
            Palette palette = CreatePalette();

            // 1. Floor & 11m Fortress Perimeter Walls (72m x 72m)
            palette.FloorTrim.SetFloat(TacticalShaderIds.GridScale, 24f);
            palette.FloorTrim.SetColor(TacticalShaderIds.GridColor, new Color(0.28f, 0.34f, 0.44f));
            CreateBox(root, "Arena_Floor", new Vector3(0f, -0.1f, 0f), new Vector3(half * 2f, 0.2f, half * 2f), palette.FloorTrim);
            CreateBox(root, "Arena_Wall_North", new Vector3(0f, 5.5f, half), new Vector3(half * 2f + 0.6f, 11f, 0.6f), palette.WallMat);
            CreateBox(root, "Arena_Wall_South", new Vector3(0f, 5.5f, -half), new Vector3(half * 2f + 0.6f, 11f, 0.6f), palette.WallMat);
            CreateBox(root, "Arena_Wall_West", new Vector3(-half, 5.5f, 0f), new Vector3(0.6f, 11f, half * 2f), palette.WallMat);
            CreateBox(root, "Arena_Wall_East", new Vector3(half, 5.5f, 0f), new Vector3(0.6f, 11f, half * 2f), palette.WallMat);

            // 2. Alpha Spawn Base (South-West Quadrant)
            BuildBaseBunker(
                root,
                prefix: "AlphaBase",
                centerX: -24f,
                centerZ: -24f,
                sign: 1f,
                deckMat: palette.AlphaTrim,
                wallMat: palette.WallMat,
                doorMat: palette.DoorLeafMat);

            // Ramp up to Alpha Overlook (y = 0 -> 4.5)
            CreateRamp(root, "Alpha_OverlookRamp", new Vector3(-33f, 0f, -6f), new Vector3(-33f, 4.5f, -17f), 3.6f, palette.DeckMat);

            // 3. Bravo Spawn Base (North-East Quadrant)
            BuildBaseBunker(
                root,
                prefix: "BravoBase",
                centerX: 24f,
                centerZ: 24f,
                sign: -1f,
                deckMat: palette.BravoTrim,
                wallMat: palette.WallMat,
                doorMat: palette.DoorLeafMat);

            // Ramp up to Bravo Overlook (y = 0 -> 4.5)
            CreateRamp(root, "Bravo_OverlookRamp", new Vector3(33f, 0f, 6f), new Vector3(33f, 4.5f, 17f), 3.6f, palette.DeckMat);

            // 4. Central Core Atrium + Mid Platform (y=4.5) + Sniper Bridge (y=8.5)
            BuildCentralCore(root, palette);

            // 5. West Wing: Cargo Bay Interior Rooms + Skylight Roof (y=5.0)
            BuildCargoBayWest(root, palette);

            // 6. East Wing: Foundry Security Room + High Catwalks (y=4.5 & y=8.5)
            BuildFoundryEast(root, palette);

            // 7. Ground-Level Tactical Cover Clusters
            BuildGroundCover(root, palette);

            // 8. Ziplines (4 bidirectional elevated cables)
            CreateZipline(root, "Zipline_AlphaToCargo", new Vector3(-24f, 4.7f, -17.5f), new Vector3(-24f, 5.2f, 2.5f), palette.ZiplineMat, palette.AnchorMat);
            CreateZipline(root, "Zipline_BravoToFoundry", new Vector3(24f, 4.7f, 17.5f), new Vector3(24f, 4.7f, -8.5f), palette.ZiplineMat, palette.AnchorMat);
            CreateZipline(root, "Zipline_CargoToBridge", new Vector3(-17.5f, 5.2f, 12f), new Vector3(-2.8f, 8.7f, 8f), palette.ZiplineMat, palette.AnchorMat);
            CreateZipline(root, "Zipline_FoundryToBridge", new Vector3(23f, 8.7f, -2f), new Vector3(2.8f, 8.7f, -2f), palette.ZiplineMat, palette.AnchorMat);

            // 9. Jump Pads (6 pads launching onto 4.5m and 8.5m tiers)
            CreateJumpPad(root, "JumpPad_AlphaMid", new Vector3(-11f, 0.08f, -11f), new Vector3(4.5f, 13.8f, 4.5f), palette.JumpPadMat);
            CreateJumpPad(root, "JumpPad_BravoMid", new Vector3(11f, 0.08f, 11f), new Vector3(-4.5f, 13.8f, -4.5f), palette.JumpPadMat);
            CreateJumpPad(root, "JumpPad_AtriumWest", new Vector3(-8f, 0.08f, 0f), new Vector3(3.4f, 16.5f, 0f), palette.JumpPadMat);
            CreateJumpPad(root, "JumpPad_AtriumEast", new Vector3(8f, 0.08f, 0f), new Vector3(-3.4f, 16.5f, 0f), palette.JumpPadMat);
            CreateJumpPad(root, "JumpPad_CargoSkylight", new Vector3(-25f, 0.08f, 12f), new Vector3(0f, 15.0f, 2.5f), palette.JumpPadMat);
            CreateJumpPad(root, "JumpPad_FoundryCatwalk", new Vector3(20f, 0.08f, 2f), new Vector3(2.6f, 16.5f, -2.5f), palette.JumpPadMat);

            // 10. Grapple Anchors (12 glowing nodes for crisp mouse & touch grapple lock-on)
            Vector3[] anchorCoords =
            {
                new Vector3(0f, 9.8f, 11f),
                new Vector3(0f, 9.8f, -11f),
                new Vector3(-17.5f, 5.6f, -17.5f),
                new Vector3(-30.5f, 5.6f, -17.5f),
                new Vector3(17.5f, 5.6f, 17.5f),
                new Vector3(30.5f, 5.6f, 17.5f),
                new Vector3(-25f, 6.2f, 8f),
                new Vector3(-25f, 6.2f, 16f),
                new Vector3(25f, 9.8f, -10.5f),
                new Vector3(25f, 9.8f, 6.5f),
                new Vector3(-14f, 7.6f, -14f),
                new Vector3(14f, 7.6f, 14f)
            };
            for (int i = 0; i < anchorCoords.Length; i++)
            {
                CreateGrappleAnchor(root, "GrappleAnchor_" + (i + 1), anchorCoords[i], palette.AnchorMat);
            }

            // 11. Spawns, Mode Objectives, and Bot Patrol Waypoints
            PopulateSpawnsAndObjectives(root, output, mode, storyMissionIndex);

            return output;
        }

        private static void BuildBaseBunker(
            Transform root,
            string prefix,
            float centerX,
            float centerZ,
            float sign,
            Material deckMat,
            Material wallMat,
            Material doorMat)
        {
            // Upper overlook deck (y = 4.5m)
            CreateBox(root, prefix + "_OverlookDeck", new Vector3(centerX, 4.3f, centerZ), new Vector3(14f, 0.4f, 14f), deckMat);

            // Front wall facing center with sliding blast door
            float frontZ = centerZ + sign * 7f;
            CreateDoorwayWall(root, prefix + "_FrontDoor", new Vector3(centerX, 0f, frontZ), wallLength: 14f, wallHeight: 4.3f, alignAlongX: true, wallMat, doorMat);

            // Flank wall facing side lane with sliding blast door
            float flankX = centerX + sign * 7f;
            CreateDoorwayWall(root, prefix + "_FlankDoor", new Vector3(flankX, 0f, centerZ), wallLength: 14f, wallHeight: 4.3f, alignAlongX: false, wallMat, doorMat);

            // Back and outer walls to completely seal the bunker
            float backZ = centerZ - sign * 7f;
            float outerX = centerX - sign * 7f;
            CreateBox(root, prefix + "_BackWall", new Vector3(centerX, 2.15f, backZ), new Vector3(14f, 4.3f, 0.5f), wallMat);
            CreateBox(root, prefix + "_OuterWall", new Vector3(outerX, 2.15f, centerZ), new Vector3(0.5f, 4.3f, 14f), wallMat);

            // Parapet half-walls on the overlook deck
            CreateBox(root, prefix + "_ParapetFront", new Vector3(centerX, 5.0f, frontZ - sign * 0.25f), new Vector3(10f, 1.0f, 0.35f), wallMat);
            CreateBox(root, prefix + "_ParapetFlank", new Vector3(flankX - sign * 0.25f, 5.0f, centerZ), new Vector3(0.35f, 1.0f, 10f), wallMat);
        }

        private static void BuildCentralCore(Transform root, Palette palette)
        {
            // Mid elevated platform (y = 4.5m)
            CreateBox(root, "Core_MidPlatform", new Vector3(0f, 4.3f, 0f), new Vector3(12f, 0.4f, 12f), palette.DeckMat);
            CreateRamp(root, "Core_SouthRamp", new Vector3(0f, 0f, -15f), new Vector3(0f, 4.5f, -6f), 3.6f, palette.DeckMat);
            CreateRamp(root, "Core_NorthRamp", new Vector3(0f, 0f, 15f), new Vector3(0f, 4.5f, 6f), 3.6f, palette.DeckMat);

            // Support columns for Upper Sniper Bridge
            CreateBox(root, "Core_Pillar_SW", new Vector3(-2.6f, 4.15f, -10.4f), new Vector3(0.8f, 8.3f, 0.8f), palette.WallMat);
            CreateBox(root, "Core_Pillar_SE", new Vector3(2.6f, 4.15f, -10.4f), new Vector3(0.8f, 8.3f, 0.8f), palette.WallMat);
            CreateBox(root, "Core_Pillar_NW", new Vector3(-2.6f, 4.15f, 10.4f), new Vector3(0.8f, 8.3f, 0.8f), palette.WallMat);
            CreateBox(root, "Core_Pillar_NE", new Vector3(2.6f, 4.15f, 10.4f), new Vector3(0.8f, 8.3f, 0.8f), palette.WallMat);

            // Upper Sniper Bridge (y = 8.5m)
            CreateBox(root, "Core_SniperBridge", new Vector3(0f, 8.3f, 0f), new Vector3(6f, 0.4f, 22f), palette.DeckMat);
            CreateBox(root, "Core_BridgeParapet_W", new Vector3(-2.8f, 8.95f, 0f), new Vector3(0.35f, 0.9f, 16f), palette.CoverMat);
            CreateBox(root, "Core_BridgeParapet_E", new Vector3(2.8f, 8.95f, 0f), new Vector3(0.35f, 0.9f, 16f), palette.CoverMat);

            // Ground-level underpass cover beneath the Mid Platform
            CreateBox(root, "Core_UnderCover_W", new Vector3(-4.2f, 0.9f, 0f), new Vector3(1.2f, 1.8f, 4.2f), palette.CoverMat);
            CreateBox(root, "Core_UnderCover_E", new Vector3(4.2f, 0.9f, 0f), new Vector3(1.2f, 1.8f, 4.2f), palette.CoverMat);
        }

        private static void BuildCargoBayWest(Transform root, Palette palette)
        {
            // Enclosed Cargo Bay (x in [-33, -17], z in [2, 22]) with skylight opening in roof
            CreateDoorwayWall(root, "Cargo_SouthDoor", new Vector3(-25f, 0f, 2f), wallLength: 16f, wallHeight: 4.8f, alignAlongX: true, palette.WallMat, palette.DoorLeafMat);
            CreateDoorwayWall(root, "Cargo_EastDoor", new Vector3(-17f, 0f, 12f), wallLength: 20f, wallHeight: 4.8f, alignAlongX: false, palette.WallMat, palette.DoorLeafMat);
            CreateBox(root, "Cargo_WestWall", new Vector3(-33f, 2.4f, 12f), new Vector3(0.6f, 4.8f, 20f), palette.WallMat);
            CreateBox(root, "Cargo_NorthWall", new Vector3(-25f, 2.4f, 22f), new Vector3(16f, 4.8f, 0.6f), palette.WallMat);

            // Split roof leaving a 6m x 8m skylight at (-25, 12)
            CreateBox(root, "Cargo_Roof_S", new Vector3(-25f, 4.8f, 5f), new Vector3(16f, 0.4f, 6f), palette.DeckMat);
            CreateBox(root, "Cargo_Roof_N", new Vector3(-25f, 4.8f, 19f), new Vector3(16f, 0.4f, 6f), palette.DeckMat);
            CreateBox(root, "Cargo_Roof_W", new Vector3(-30.5f, 4.8f, 12f), new Vector3(5f, 0.4f, 8f), palette.DeckMat);
            CreateBox(root, "Cargo_Roof_E", new Vector3(-19.5f, 4.8f, 12f), new Vector3(5f, 0.4f, 8f), palette.DeckMat);

            // North ramp onto Cargo Bay roof (y = 0 -> 5.0)
            CreateRamp(root, "Cargo_NorthRamp", new Vector3(-25f, 0f, 29f), new Vector3(-25f, 5.0f, 22f), 3.6f, palette.DeckMat);

            // Interior cargo crates
            CreateBox(root, "Cargo_Crate_1", new Vector3(-28.5f, 0.9f, 7.5f), new Vector3(2.2f, 1.8f, 2.2f), palette.CoverMat);
            CreateBox(root, "Cargo_Crate_2", new Vector3(-21.5f, 0.9f, 16.5f), new Vector3(2.2f, 1.8f, 2.2f), palette.CoverMat);
        }

        private static void BuildFoundryEast(Transform root, Palette palette)
        {
            // Enclosed Security Room (x in [17, 31], z in [-22, -8])
            CreateDoorwayWall(root, "Foundry_WestDoor", new Vector3(17f, 0f, -15f), wallLength: 14f, wallHeight: 4.3f, alignAlongX: false, palette.WallMat, palette.DoorLeafMat);
            CreateDoorwayWall(root, "Foundry_NorthDoor", new Vector3(24f, 0f, -8f), wallLength: 14f, wallHeight: 4.3f, alignAlongX: true, palette.WallMat, palette.DoorLeafMat);
            CreateBox(root, "Foundry_EastWall", new Vector3(31f, 2.15f, -15f), new Vector3(0.6f, 4.3f, 14f), palette.WallMat);
            CreateBox(root, "Foundry_SouthWall", new Vector3(24f, 2.15f, -22f), new Vector3(14f, 4.3f, 0.6f), palette.WallMat);
            CreateBox(root, "Foundry_Roof", new Vector3(24f, 4.3f, -15f), new Vector3(14f, 0.4f, 14f), palette.DeckMat);

            // Ramp up to Foundry Roof
            CreateRamp(root, "Foundry_RoofRamp", new Vector3(15.2f, 0f, -1f), new Vector3(15.2f, 4.5f, -11f), 3.2f, palette.DeckMat);

            // High Foundry Catwalk (y = 8.5m)
            CreateBox(root, "Foundry_CatwalkPillar_S", new Vector3(25f, 4.15f, -10f), new Vector3(0.9f, 8.3f, 0.9f), palette.WallMat);
            CreateBox(root, "Foundry_CatwalkPillar_N", new Vector3(25f, 4.15f, 6f), new Vector3(0.9f, 8.3f, 0.9f), palette.WallMat);
            CreateBox(root, "Foundry_HighCatwalk", new Vector3(25f, 8.3f, -2f), new Vector3(5f, 0.4f, 18f), palette.DeckMat);
            CreateBox(root, "Foundry_CatwalkParapet", new Vector3(22.7f, 8.95f, -2f), new Vector3(0.35f, 0.9f, 14f), palette.CoverMat);
        }

        private static void BuildGroundCover(Transform root, Palette palette)
        {
            Vector3[] coverPositions =
            {
                new Vector3(-13f, 0.9f, -9f),
                new Vector3(13f, 0.9f, 9f),
                new Vector3(-11f, 0.9f, 14f),
                new Vector3(11f, 0.9f, -14f),
                new Vector3(-15f, 1.1f, -25f),
                new Vector3(15f, 1.1f, 25f),
                new Vector3(-28f, 1.1f, -6f),
                new Vector3(28f, 1.1f, 6f),
                new Vector3(0f, 0.9f, -24f),
                new Vector3(0f, 0.9f, 24f)
            };

            for (int i = 0; i < coverPositions.Length; i++)
            {
                CreateBox(root, "Arena_Cover_" + i, coverPositions[i], new Vector3(3.8f, 1.8f, 1.3f), palette.CoverMat);
            }
        }

        private static void PopulateSpawnsAndObjectives(Transform root, BuildOutput output, GameMode mode, int storyMissionIndex)
        {
            // Alpha & Bravo Spawns inside/beside their bunkers
            for (int i = 0; i < 4; i++)
            {
                output.AlphaSpawns.Add(new Vector3(-27.5f + i * 2.2f, 0.5f, -24.5f));
                output.BravoSpawns.Add(new Vector3(27.5f - i * 2.2f, 0.5f, 24.5f));
            }

            // Patrol waypoints covering ground lanes, doorways, and elevated ramps
            output.PatrolWaypoints.AddRange(new[]
            {
                new Vector3(-24f, 0.5f, -13f),
                new Vector3(-25f, 0.5f, 0f),
                new Vector3(-25f, 0.5f, 12f),
                new Vector3(-13f, 0.5f, 12f),
                new Vector3(0f, 0.5f, -16f),
                new Vector3(0f, 4.7f, 0f),
                new Vector3(0f, 0.5f, 16f),
                new Vector3(14f, 0.5f, -15f),
                new Vector3(24f, 0.5f, -15f),
                new Vector3(24f, 0.5f, -4f),
                new Vector3(24f, 0.5f, 13f)
            });

            if (mode == GameMode.Domination)
            {
                output.CapturePoints.Add(new Vector3(-25f, 0.2f, 12f)); // A: West Cargo Bay interior
                output.CapturePoints.Add(new Vector3(0f, 4.65f, 0f));  // B: Central Mid Platform
                output.CapturePoints.Add(new Vector3(24f, 0.2f, -15f)); // C: East Foundry Security Room

                for (int i = 0; i < output.CapturePoints.Count; i++)
                {
                    CreateCapturePoint(root, "CapturePoint_" + (char)('A' + i), output.CapturePoints[i]);
                }
            }
            else if (mode == GameMode.Story)
            {
                if (storyMissionIndex == 1)
                {
                    // Mission 02: Signal Blackout (elevated rooftop & catwalk uplink nodes)
                    output.StoryCheckpoints.Add(new Vector3(-25f, 5.15f, 19f)); // Uplink 1: Cargo Bay Rooftop
                    output.StoryCheckpoints.Add(new Vector3(0f, 8.65f, 0f));    // Uplink 2: Central Sniper Bridge
                    output.StoryCheckpoints.Add(new Vector3(25f, 8.65f, -2f));  // Uplink 3: East High Catwalk
                }
                else
                {
                    // Mission 01: Breach Drill
                    output.StoryCheckpoints.Add(new Vector3(-25f, 0.3f, 12f)); // Checkpoint 1: Infiltrate Cargo Bay
                    output.StoryCheckpoints.Add(new Vector3(0f, 4.75f, 0f));   // Checkpoint 2: Secure Central Core
                    output.StoryCheckpoints.Add(new Vector3(24f, 0.3f, 24f));  // Checkpoint 3: Breach Bravo Bunker
                }

                for (int i = 0; i < output.StoryCheckpoints.Count; i++)
                {
                    output.StoryCheckpointRenderers.Add(
                        CreateObjectiveBeacon(root, "StoryCheckpoint_" + (i + 1), output.StoryCheckpoints[i], new Color(0.18f, 0.85f, 0.98f)));
                }

                output.StoryAmbushPositions.AddRange(new[]
                {
                    new Vector3(-22f, 0.5f, 6f),
                    new Vector3(-28f, 0.5f, 15f),
                    new Vector3(-6f, 0.5f, -4f),
                    new Vector3(5f, 4.7f, 2f),
                    new Vector3(21f, 0.5f, -12f),
                    new Vector3(24f, 0.5f, 19f)
                });
            }
        }

        private static void CreateDoorwayWall(
            Transform parent,
            string doorName,
            Vector3 floorCenter,
            float wallLength,
            float wallHeight,
            bool alignAlongX,
            Material wallMat,
            Material doorMat)
        {
            const float doorWidth = 3.2f;
            const float doorHeight = 3.0f;
            const float wallThickness = 0.6f;

            Quaternion wallRot = alignAlongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
            Vector3 along = alignAlongX ? Vector3.right : Vector3.forward;

            float pillarWidth = Mathf.Max(0.2f, (wallLength - doorWidth) * 0.5f);
            float pillarOffset = doorWidth * 0.5f + pillarWidth * 0.5f;
            Vector3 pillarScale = alignAlongX
                ? new Vector3(pillarWidth, wallHeight, wallThickness)
                : new Vector3(wallThickness, wallHeight, pillarWidth);

            CreateBox(parent, doorName + "_PillarA", floorCenter - along * pillarOffset + Vector3.up * (wallHeight * 0.5f), pillarScale, wallMat);
            CreateBox(parent, doorName + "_PillarB", floorCenter + along * pillarOffset + Vector3.up * (wallHeight * 0.5f), pillarScale, wallMat);

            float lintelHeight = wallHeight - doorHeight;
            if (lintelHeight > 0.1f)
            {
                Vector3 lintelScale = alignAlongX
                    ? new Vector3(doorWidth, lintelHeight, wallThickness)
                    : new Vector3(wallThickness, lintelHeight, doorWidth);
                CreateBox(parent, doorName + "_Lintel", floorCenter + Vector3.up * (doorHeight + lintelHeight * 0.5f), lintelScale, wallMat);
            }

            var doorRoot = new GameObject(doorName);
            doorRoot.transform.SetParent(parent, false);
            doorRoot.transform.SetPositionAndRotation(floorCenter, wallRot);

            float leafWidth = doorWidth * 0.5f;
            GameObject leftLeaf = CreateBox(doorRoot.transform, "LeftLeaf", Vector3.zero, new Vector3(leafWidth, doorHeight, 0.22f), doorMat);
            leftLeaf.transform.localPosition = new Vector3(-leafWidth * 0.5f, doorHeight * 0.5f, 0f);
            leftLeaf.transform.localRotation = Quaternion.identity;

            GameObject rightLeaf = CreateBox(doorRoot.transform, "RightLeaf", Vector3.zero, new Vector3(leafWidth, doorHeight, 0.22f), doorMat);
            rightLeaf.transform.localPosition = new Vector3(leafWidth * 0.5f, doorHeight * 0.5f, 0f);
            rightLeaf.transform.localRotation = Quaternion.identity;

            GameObject statusStrip = CreateBox(doorRoot.transform, "StatusStrip", Vector3.zero, new Vector3(1.2f, 0.14f, wallThickness + 0.08f), doorMat);
            statusStrip.transform.localPosition = new Vector3(0f, doorHeight + 0.15f, 0f);
            statusStrip.transform.localRotation = Quaternion.identity;
            if (statusStrip.TryGetComponent(out Collider stripCol))
            {
                stripCol.enabled = false;
            }

            ArenaDoor door = doorRoot.AddComponent<ArenaDoor>();
            // Leave a clear 3.6m opening when both 1.6m leaves retract.
            door.Initialize(leftLeaf.transform, rightLeaf.transform, statusStrip.GetComponent<Renderer>(), slideDistance: 1.8f);
        }

        private static void CreateZipline(
            Transform parent,
            string name,
            Vector3 startPoint,
            Vector3 endPoint,
            Material cableMat,
            Material pylonMat)
        {
            var zipGo = new GameObject(name);
            zipGo.transform.SetParent(parent, false);
            zipGo.transform.position = (startPoint + endPoint) * 0.5f;

            CreatePylon(zipGo.transform, "StartPylon", startPoint, pylonMat);
            CreatePylon(zipGo.transform, "EndPylon", endPoint, pylonMat);

            LineRenderer line = zipGo.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.SetPosition(0, startPoint);
            line.SetPosition(1, endPoint);
            line.startWidth = 0.07f;
            line.endWidth = 0.07f;
            line.useWorldSpace = true;
            line.sharedMaterial = cableMat;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;

            ArenaZipline zip = zipGo.AddComponent<ArenaZipline>();
            zip.Initialize(startPoint, endPoint, rideSpeed: 19f);
        }

        private static void CreatePylon(Transform parent, string name, Vector3 pos, Material mat)
        {
            GameObject pylon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pylon.name = name;
            pylon.transform.SetParent(parent, false);
            pylon.transform.position = pos - Vector3.up * 0.25f;
            pylon.transform.localScale = new Vector3(0.32f, 0.45f, 0.32f);
            pylon.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateJumpPad(Transform parent, string name, Vector3 position, Vector3 launchVelocity, Material padMat)
        {
            GameObject padObj = new GameObject(name);
            padObj.transform.SetParent(parent, false);
            padObj.transform.position = position;

            Material frameMat = GetOrCreatePropFrameMaterial();

            // Outer recessed titanium housing base
            GameObject housing = CreateVisualPrimitive(PrimitiveType.Cylinder, "PadHousing", padObj.transform,
                new Vector3(0f, 0f, 0f), Quaternion.identity, new Vector3(2.85f, 0.08f, 2.85f), frameMat);
            housing.layer = padObj.layer;

            // 4 corner bumper brackets for clear industrial silhouette
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f + 45f;
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0.055f, 1.30f);
                CreateVisualPrimitive(PrimitiveType.Cube, "Bumper_" + i, padObj.transform,
                    offset, Quaternion.Euler(0f, angle, 0f), new Vector3(0.55f, 0.14f, 0.24f), frameMat);
            }

            // Inner glowing emerald energy deck (reuses SRP-Batcher VanguardArenaTrim material)
            CreateVisualPrimitive(PrimitiveType.Cylinder, "PadDeck", padObj.transform,
                new Vector3(0f, 0.05f, 0f), Quaternion.identity, new Vector3(2.15f, 0.045f, 2.15f), padMat);

            // Inner dark hub cap to form a sharp glowing ring silhouette
            CreateVisualPrimitive(PrimitiveType.Cylinder, "PadHub", padObj.transform,
                new Vector3(0f, 0.078f, 0f), Quaternion.identity, new Vector3(1.15f, 0.03f, 1.15f), frameMat);

            // Directional chevron bars pointing along the pad's horizontal launch vector
            Vector3 horizDir = new Vector3(launchVelocity.x, 0f, launchVelocity.z);
            Quaternion launchRot = horizDir.sqrMagnitude > 0.01f
                ? Quaternion.LookRotation(horizDir.normalized, Vector3.up)
                : Quaternion.identity;

            Transform chevronRoot = new GameObject("PadChevrons").transform;
            chevronRoot.SetParent(padObj.transform, false);
            chevronRoot.localPosition = new Vector3(0f, 0.115f, 0f);
            chevronRoot.localRotation = launchRot;

            CreateVisualPrimitive(PrimitiveType.Cube, "ChevronLeft", chevronRoot,
                new Vector3(-0.22f, 0f, 0.08f), Quaternion.Euler(0f, 40f, 0f), new Vector3(0.11f, 0.03f, 0.56f), padMat);
            CreateVisualPrimitive(PrimitiveType.Cube, "ChevronRight", chevronRoot,
                new Vector3(0.22f, 0f, 0.08f), Quaternion.Euler(0f, -40f, 0f), new Vector3(0.11f, 0.03f, 0.56f), padMat);

            ArenaJumpPad jumpPad = padObj.AddComponent<ArenaJumpPad>();
            jumpPad.Initialize(launchVelocity, triggerRadius: 1.65f);
        }

        private static void CreateGrappleAnchor(Transform parent, string name, Vector3 position, Material anchorMat)
        {
            GameObject node = new GameObject(name);
            node.transform.SetParent(parent, false);
            node.transform.position = position;

            Material frameMat = GetOrCreatePropFrameMaterial();

            // Batch-3 mechanical housing visual (colliders disabled) when available
            GameObject tetherPrefab = Resources.Load<GameObject>("Environment/trv_tether_anchor");
            if (tetherPrefab != null)
            {
                GameObject housing = Object.Instantiate(tetherPrefab, node.transform, false);
                housing.name = "TetherAnchorHousing";
                housing.transform.localPosition = Vector3.zero;
                housing.transform.localRotation = Quaternion.identity;
                housing.transform.localScale = Vector3.one;
                Collider[] hCols = housing.GetComponentsInChildren<Collider>(true);
                for (int c = 0; c < hCols.Length; c++)
                {
                    hCols[c].enabled = false;
                }
            }
            else
            {
                // Mechanical mounting housing and crossed industrial clamps fallback
                CreateVisualPrimitive(PrimitiveType.Cube, "AnchorMountH", node.transform,
                    Vector3.zero, Quaternion.identity, new Vector3(0.76f, 0.16f, 0.16f), frameMat);
                CreateVisualPrimitive(PrimitiveType.Cube, "AnchorMountV", node.transform,
                    Vector3.zero, Quaternion.identity, new Vector3(0.16f, 0.76f, 0.16f), frameMat);
                CreateVisualPrimitive(PrimitiveType.Cube, "AnchorClampA", node.transform,
                    Vector3.zero, Quaternion.Euler(0f, 45f, 0f), new Vector3(0.68f, 0.12f, 0.12f), frameMat);
                CreateVisualPrimitive(PrimitiveType.Cube, "AnchorClampB", node.transform,
                    Vector3.zero, Quaternion.Euler(0f, -45f, 0f), new Vector3(0.68f, 0.12f, 0.12f), frameMat);
            }

            // Glowing cyan energy core
            CreateVisualPrimitive(PrimitiveType.Sphere, "AnchorCore", node.transform,
                Vector3.zero, Quaternion.identity, Vector3.one * 0.36f, anchorMat);

            // Rotating beacon ring/frame (cheap Transform.Rotate in ArenaGrappleAnchor)
            Transform beaconRing = new GameObject("BeaconRing").transform;
            beaconRing.SetParent(node.transform, false);
            beaconRing.localRotation = Quaternion.Euler(0f, 0f, 45f);

            CreateVisualPrimitive(PrimitiveType.Cube, "BeaconSeg0", beaconRing,
                new Vector3(0f, 0.42f, 0f), Quaternion.identity, new Vector3(0.84f, 0.06f, 0.06f), anchorMat);
            CreateVisualPrimitive(PrimitiveType.Cube, "BeaconSeg1", beaconRing,
                new Vector3(0f, -0.42f, 0f), Quaternion.identity, new Vector3(0.84f, 0.06f, 0.06f), anchorMat);
            CreateVisualPrimitive(PrimitiveType.Cube, "BeaconSeg2", beaconRing,
                new Vector3(0.42f, 0f, 0f), Quaternion.identity, new Vector3(0.06f, 0.84f, 0.06f), anchorMat);
            CreateVisualPrimitive(PrimitiveType.Cube, "BeaconSeg3", beaconRing,
                new Vector3(-0.42f, 0f, 0f), Quaternion.identity, new Vector3(0.06f, 0.84f, 0.06f), anchorMat);

            ArenaGrappleAnchor anchor = node.AddComponent<ArenaGrappleAnchor>();
            anchor.SetBeaconTransform(beaconRing);
        }

        private static Material s_propFrameMat;

        private static Material GetOrCreatePropFrameMaterial()
        {
            if (s_propFrameMat != null)
            {
                return s_propFrameMat;
            }

            Shader trimShader = Shader.Find("VanguardBreach/URP/ArenaTrim")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
            s_propFrameMat = new Material(trimShader) { name = "Arena_InteractivePropFrame" };
            if (s_propFrameMat.HasProperty("_BaseColor"))
            {
                s_propFrameMat.SetColor("_BaseColor", new Color(0.11f, 0.13f, 0.16f, 1f));
            }
            if (s_propFrameMat.HasProperty("_GridColor"))
            {
                s_propFrameMat.SetColor("_GridColor", new Color(0.22f, 0.26f, 0.32f, 1f));
            }
            if (s_propFrameMat.HasProperty("_TrimIntensity"))
            {
                s_propFrameMat.SetFloat("_TrimIntensity", 0.25f);
            }
            if (s_propFrameMat.HasProperty("_Smoothness"))
            {
                s_propFrameMat.SetFloat("_Smoothness", 0.55f);
            }
            return s_propFrameMat;
        }

        private static Material CreateInteractivePropEmissiveMaterial(string matName, Color teamColor, float pulseSpeed)
        {
            Shader trimShader = Shader.Find("VanguardBreach/URP/ArenaTrim")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Color");
            var mat = new Material(trimShader) { name = matName };
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", teamColor * 0.45f);
            }
            if (mat.HasProperty("_GridColor"))
            {
                mat.SetColor("_GridColor", teamColor * 0.75f);
            }
            if (mat.HasProperty("_TeamColor"))
            {
                mat.SetColor("_TeamColor", teamColor);
            }
            if (mat.HasProperty("_TrimIntensity"))
            {
                mat.SetFloat("_TrimIntensity", 3.2f);
            }
            if (mat.HasProperty("_TrimWidth"))
            {
                mat.SetFloat("_TrimWidth", 0.35f);
            }
            if (mat.HasProperty("_PulseSpeed"))
            {
                mat.SetFloat("_PulseSpeed", pulseSpeed);
            }
            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", 0.75f);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.color = teamColor;
            }
            return mat;
        }

        private static GameObject CreateVisualPrimitive(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            if (go.TryGetComponent(out Collider col))
            {
                col.enabled = false;
            }
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void CreateRamp(Transform parent, string name, Vector3 startBottom, Vector3 endTop, float width, Material mat)
        {
            Vector3 delta = endTop - startBottom;
            float length = delta.magnitude;
            if (length < 0.05f)
            {
                return;
            }

            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);
            Vector3 mid = (startBottom + endTop) * 0.5f;

            GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = name;
            ramp.transform.SetParent(parent, false);
            ramp.transform.rotation = rot;
            ramp.transform.localScale = new Vector3(width, 0.4f, length);
            ramp.transform.position = mid - (rot * Vector3.up) * 0.2f;
            ramp.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 position, Vector3 scale, Material mat)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.position = position;
            box.transform.localScale = scale;
            if (!box.TryGetComponent<BoxCollider>(out _))
            {
                box.AddComponent<BoxCollider>();
            }
            box.GetComponent<Renderer>().sharedMaterial = mat;
            return box;
        }

        private static Renderer CreateObjectiveBeacon(Transform parent, string name, Vector3 position, Color color)
        {
            GameObject point = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            point.name = name;
            point.transform.SetParent(parent, false);
            point.transform.position = position;
            point.transform.localScale = new Vector3(2.8f, 0.10f, 2.8f);
            if (point.TryGetComponent(out Collider col))
            {
                col.enabled = false;
            }

            Renderer renderer = point.GetComponent<Renderer>();
            renderer.sharedMaterial = CreateColorMaterial(color, unlit: true);
            return renderer;
        }

        private static void CreateCapturePoint(Transform parent, string name, Vector3 position)
        {
            GameObject point = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            point.name = name;
            point.transform.SetParent(parent, false);
            point.transform.position = position;
            point.transform.localScale = new Vector3(3.2f, 0.08f, 3.2f);
            if (point.TryGetComponent(out Collider col))
            {
                col.enabled = false;
            }

            point.GetComponent<Renderer>().sharedMaterial = CreateColorMaterial(new Color(0.95f, 0.75f, 0.18f), unlit: true);
        }

        private static Palette CreatePalette()
        {
            Material floorCleanRes = Resources.Load<Material>("Environment/M_tex_concrete_floor_clean");
            Material wallRes = Resources.Load<Material>("Environment/M_tex_concrete_wall");
            Material gratingRes = Resources.Load<Material>("Environment/M_tex_grating");
            Material steelGraphiteRes = Resources.Load<Material>("Environment/M_tex_steel_graphite");
            Material steelTitaniumRes = Resources.Load<Material>("Environment/M_tex_steel_titanium");
            Material hazardRes = Resources.Load<Material>("Environment/M_tex_hazard_stripes");
            Material rubberRes = Resources.Load<Material>("Environment/M_tex_rubber_floor");
            Material gripRes = Resources.Load<Material>("Environment/M_tex_grip_panel");

            Material floorMat = floorCleanRes != null
                ? new Material(floorCleanRes) { mainTextureScale = new Vector2(24f, 24f) }
                : TacticalArenaLightingHelper.CreateArenaTrimMaterial(null, trimIntensity: 0.35f);
            Material wallMat = wallRes != null
                ? new Material(wallRes) { mainTextureScale = new Vector2(6f, 2f) }
                : CreateColorMaterial(new Color(0.18f, 0.22f, 0.27f));
            Material deckMat = gratingRes != null
                ? new Material(gratingRes) { mainTextureScale = new Vector2(4f, 4f) }
                : CreateColorMaterial(new Color(0.24f, 0.29f, 0.35f));
            Material coverMat = steelGraphiteRes != null
                ? new Material(steelGraphiteRes) { mainTextureScale = new Vector2(2f, 1f) }
                : CreateColorMaterial(new Color(0.30f, 0.36f, 0.43f));
            Material doorLeafMat = steelTitaniumRes != null
                ? new Material(steelTitaniumRes) { mainTextureScale = new Vector2(1f, 1f) }
                : CreateColorMaterial(new Color(0.14f, 0.17f, 0.21f));
            Material hazardMat = hazardRes != null
                ? new Material(hazardRes) { mainTextureScale = new Vector2(2f, 1f) }
                : CreateColorMaterial(new Color(0.95f, 0.65f, 0.12f));
            Material vaultMat = rubberRes != null
                ? new Material(rubberRes) { mainTextureScale = new Vector2(2f, 1f) }
                : CreateColorMaterial(new Color(0.15f, 0.16f, 0.18f));
            Material gripMat = gripRes != null
                ? new Material(gripRes) { mainTextureScale = new Vector2(2f, 2f) }
                : CreateColorMaterial(new Color(0.12f, 0.20f, 0.26f));

            return new Palette
            {
                FloorTrim = floorMat,
                AlphaTrim = TacticalArenaLightingHelper.CreateArenaTrimMaterial(TeamAffiliation.Alpha, trimIntensity: 1.75f),
                BravoTrim = TacticalArenaLightingHelper.CreateArenaTrimMaterial(TeamAffiliation.Bravo, trimIntensity: 1.75f),
                WallMat = wallMat,
                DeckMat = deckMat,
                CoverMat = coverMat,
                DoorLeafMat = doorLeafMat,
                JumpPadMat = CreateInteractivePropEmissiveMaterial("Arena_JumpPadEmissive", new Color(0.14f, 0.95f, 0.62f), pulseSpeed: 3.4f),
                ZiplineMat = CreateColorMaterial(new Color(0.95f, 0.80f, 0.24f), unlit: true),
                AnchorMat = CreateInteractivePropEmissiveMaterial("Arena_GrappleAnchorEmissive", new Color(0.20f, 0.88f, 1.0f), pulseSpeed: 2.8f),
                VaultMat = vaultMat,
                HazardMat = hazardMat,
                LaserTrimMat = gripMat
            };
        }

        private static Material CreateColorMaterial(Color color, bool unlit = false)
        {
            string shaderName = unlit ? "Universal Render Pipeline/Unlit" : "VanguardBreach/URP/ArenaTrim";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[ArenaLevelBuilder] Shader.Find(\"{shaderName}\") returned null; falling back.");
                shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                if (shader == null)
                {
                    Debug.LogWarning($"[ArenaLevelBuilder] Fallback shader lookup also returned null for \"{shaderName}\".");
                }
            }

            var material = new Material(shader)
            {
                name = "Arena_" + ColorUtility.ToHtmlStringRGB(color),
                enableInstancing = true
            };
            material.color = color;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            return material;
        }

        private static void SetupLighting(bool orbitalDockPreset)
        {
            var lightGo = new GameObject("Arena_DirectionalLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Hard;
            lightGo.transform.rotation = Quaternion.Euler(50f, -34f, 0f);

            TacticalArenaLightingHelper.ApplyArenaLightingPreset(
                orbitalDockPreset ? ArenaLightingPreset.OrbitalDock : ArenaLightingPreset.NeonFoundry,
                light);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 68f;
            RenderSettings.fogEndDistance = 148f;
        }

        private static bool HasValidBakedGeometry()
        {
            GameObject baked = GameObject.Find("BakedArenaGeometry");
            if (baked == null || !baked.activeInHierarchy)
            {
                return false;
            }

            MeshRenderer[] renderers = baked.GetComponentsInChildren<MeshRenderer>(false);
            int validRendererCount = 0;
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer renderer = renderers[i];
                if (renderer == null || !renderer.enabled)
                {
                    continue;
                }

                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                {
                    return false;
                }

                Material[] mats = renderer.sharedMaterials;
                if (mats == null || mats.Length == 0)
                {
                    return false;
                }

                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null)
                    {
                        return false;
                    }
                }

                validRendererCount++;
            }

            if (validRendererCount == 0)
            {
                return false;
            }

            // A baked set replaces the procedural set only when its walkable floor and
            // all four physical perimeter boundaries are present.
            string[] required = { "L1_Floor", "L1_Wall_North", "L1_Wall_South", "L1_Wall_West", "L1_Wall_East" };
            for (int i = 0; i < required.Length; i++)
            {
                Transform piece = baked.transform.Find(required[i]);
                if (piece == null || piece.GetComponent<Collider>() == null || piece.GetComponent<MeshRenderer>() == null)
                {
                    return false;
                }
            }

            bool hasCollidableCover = baked.GetComponentsInChildren<Transform>(false).Any(piece =>
                (piece.name.IndexOf("cover", System.StringComparison.OrdinalIgnoreCase) >= 0
                 || piece.name.IndexOf("barrier", System.StringComparison.OrdinalIgnoreCase) >= 0)
                && piece.GetComponent<Collider>() != null
                && piece.GetComponent<MeshRenderer>() != null);
            if (!hasCollidableCover)
            {
                return false;
            }

            return true;
        }

        private static bool HasActiveDirectionalLight()
        {
            Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l != null && l.isActiveAndEnabled && l.type == LightType.Directional)
                {
                    return true;
                }
            }

            return false;
        }

        private static BuildOutput BuildLevelOne4x(float half)
        {
            var output = new BuildOutput();
            var root = new GameObject("Arena_Level1_4x_Geometry").transform;

            GameObject baked = GameObject.Find("BakedArenaGeometry");
            int bakedRendererCount = baked != null ? baked.GetComponentsInChildren<MeshRenderer>(false).Length : 0;
            bool hasBakedGeometry = HasValidBakedGeometry();
            if (baked != null && !hasBakedGeometry)
            {
                // Incomplete baked kits are not allowed to mask the complete procedural level.
                baked.SetActive(false);
            }
            if (!HasActiveDirectionalLight())
            {
                var lightGo = new GameObject("Arena_DirectionalLight");
                Light light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.shadows = LightShadows.Hard;
                lightGo.transform.rotation = Quaternion.Euler(48f, -36f, 0f);
                TacticalArenaLightingHelper.ApplyLevel1SectorLighting(Level1Sector.EntryTrench, light);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.38f, 0.46f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.26f, 0.30f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.16f, 0.20f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.12f, 0.16f, 0.22f);
            RenderSettings.fogStartDistance = 36f;
            RenderSettings.fogEndDistance = 165f;

            EnsureArenaReflectionProbe(root, half);

            var director = UnityEngine.Object.FindFirstObjectByType<VanguardTdmDirector>();
            var textures = director != null && director.TacticalTextures != null
                ? director.TacticalTextures
                : new ProceduralTacticalTextures();
            Palette palette = CreatePalette();
            palette.LadderMat = TacticalArenaLightingHelper.CreateLadderGripMaterial(textures);
            palette.VaultMat = TacticalArenaLightingHelper.CreateVaultBarricadeMaterial(textures);
            palette.HazardMat = TacticalArenaLightingHelper.CreateHazardWarningMaterial(textures);
            palette.LaserTrimMat = TacticalArenaLightingHelper.CreateHazardLaserGridTrimMaterial();

            if (!hasBakedGeometry)
            {
                // 1. 4x Area Floor & 16m Perimeter Fortress Walls (144m x 144m)
                palette.FloorTrim.SetFloat(TacticalShaderIds.GridScale, 48f);
                palette.FloorTrim.SetColor(TacticalShaderIds.GridColor, new Color(0.28f, 0.36f, 0.48f));
                CreateBox(root, "L1_Floor", new Vector3(0f, -0.15f, 0f), new Vector3(half * 2f, 0.3f, half * 2f), palette.FloorTrim);
                CreateBox(root, "L1_Wall_North", new Vector3(0f, 8f, half), new Vector3(half * 2f + 1f, 16f, 1f), palette.WallMat);
                CreateBox(root, "L1_Wall_South", new Vector3(0f, 8f, -half), new Vector3(half * 2f + 1f, 16f, 1f), palette.WallMat);
                CreateBox(root, "L1_Wall_West", new Vector3(-half, 8f, 0f), new Vector3(1f, 16f, half * 2f), palette.WallMat);
                CreateBox(root, "L1_Wall_East", new Vector3(half, 8f, 0f), new Vector3(1f, 16f, half * 2f), palette.WallMat);

                // Architectural framing: perimeter structural columns & overhead truss beams
                for (int c = -2; c <= 2; c++)
                {
                    float offset = c * 28f;
                    CreateBox(root, $"L1_Col_N_{c + 2}", new Vector3(offset, 8f, half - 1.2f), new Vector3(2.2f, 16f, 2.2f), palette.CoverMat);
                    CreateBox(root, $"L1_Col_S_{c + 2}", new Vector3(offset, 8f, -half + 1.2f), new Vector3(2.2f, 16f, 2.2f), palette.CoverMat);
                    CreateBox(root, $"L1_Col_W_{c + 2}", new Vector3(-half + 1.2f, 8f, offset), new Vector3(2.2f, 16f, 2.2f), palette.CoverMat);
                    CreateBox(root, $"L1_Col_E_{c + 2}", new Vector3(half - 1.2f, 8f, offset), new Vector3(2.2f, 16f, 2.2f), palette.CoverMat);
                }
                GameObject truss1 = CreateBox(root, "L1_OverheadTruss_1", new Vector3(0f, 15.2f, -28f), new Vector3(half * 2f, 1.4f, 1.8f), palette.CoverMat);
                if (truss1.TryGetComponent(out Collider t1Col)) t1Col.enabled = false;
                GameObject truss2 = CreateBox(root, "L1_OverheadTruss_2", new Vector3(0f, 15.2f, 28f), new Vector3(half * 2f, 1.4f, 1.8f), palette.CoverMat);
                if (truss2.TryGetComponent(out Collider t2Col)) t2Col.enabled = false;
                BuildLevelOneRoofAndSupports(root, half, palette);

                // 2. Build 6 Distinct Sectors Across 144m x 144m Facility
                // Sector 1: Entry Trench (-54, 0, -54)
                BuildBaseBunker(root, "L1_EntryBunker", -54f, -54f, 1f, palette.AlphaTrim, palette.WallMat, palette.DoorLeafMat);
                CreateBox(root, "L1_TrenchWall_E", new Vector3(-36f, 1.5f, -56f), new Vector3(1.2f, 3f, 18f), palette.WallMat);
                CreateBox(root, "L1_TrenchCover_A", new Vector3(-44f, 0.7f, -43f), new Vector3(3.4f, 1.4f, 1.1f), palette.CoverMat);
                CreateBox(root, "L1_TrenchCover_B", new Vector3(-34f, 0.7f, -45f), new Vector3(1.1f, 1.4f, 3.6f), palette.CoverMat);
                GameObject laneStrip = CreateBox(root, "L1_LaneStrip_1", new Vector3(-36f, 0.015f, -46f), new Vector3(24f, 0.03f, 0.55f), palette.AlphaTrim);
                if (laneStrip.TryGetComponent(out BoxCollider laneCol))
                {
                    laneCol.enabled = false;
                }

                // Sector 2: Cargo Yard (-18, 0, -44)
                CreateBox(root, "L1_Cargo_ContainerA", new Vector3(-24f, 1.8f, -48f), new Vector3(6f, 3.6f, 3.2f), palette.CoverMat);
                CreateBox(root, "L1_Cargo_ContainerB", new Vector3(-10f, 1.8f, -38f), new Vector3(3.2f, 3.6f, 7f), palette.CoverMat);
                // A visible, operable gate marks the Cargo Yard's eastern route into the tower lane.
                CreateDoorwayWall(root, "L1_CargoYard_BlastDoor", new Vector3(-2f, 0f, -44f),
                    wallLength: 24f, wallHeight: 4.8f, alignAlongX: false, palette.WallMat, palette.DoorLeafMat);
            CreateBox(root, "L1_Cargo_UpperDeck", new Vector3(-20f, 2.2f, -34f), new Vector3(10f, 0.5f, 8f), palette.DeckMat);
            CreateRamp(root, "L1_Cargo_Ramp", new Vector3(-12f, 0f, -34f), new Vector3(-15f, 2.2f, -34f), 3.2f, palette.DeckMat);

            // Sector 3: Climb Tower (26, 4, -32) — 8m & 12m multi-tier vertical tower
            CreateBox(root, "L1_Tower_BaseTier", new Vector3(26f, 3.8f, -32f), new Vector3(14f, 0.6f, 14f), palette.DeckMat);
            CreateBox(root, "L1_Tower_UpperTier", new Vector3(26f, 7.8f, -30f), new Vector3(12f, 0.6f, 12f), palette.AlphaTrim);
            CreateBox(root, "L1_Tower_CorePillar", new Vector3(26f, 4f, -32f), new Vector3(3.5f, 8f, 3.5f), palette.WallMat);
            CreateRamp(root, "L1_Tower_EntryRamp", new Vector3(12f, 0f, -34f), new Vector3(19f, 4f, -34f), 3.6f, palette.DeckMat);

            // Sector 4: Conduit Bridge (36, 8, 10) — Elevated 8m skybridge with jump gaps & moving platform
            CreateBox(root, "L1_Conduit_SouthDeck", new Vector3(36f, 7.8f, -8f), new Vector3(10f, 0.6f, 12f), palette.DeckMat);
            CreateBox(root, "L1_Conduit_NorthDeck", new Vector3(36f, 7.8f, 14f), new Vector3(10f, 0.6f, 14f), palette.DeckMat);
            CreateBox(root, "L1_Conduit_SideCoverA", new Vector3(32f, 9.0f, 12f), new Vector3(1.2f, 1.8f, 4f), palette.CoverMat);
            CreateBox(root, "L1_Conduit_SideCoverB", new Vector3(40f, 9.0f, 18f), new Vector3(1.2f, 1.8f, 4f), palette.CoverMat);

            // Sector 5: Reactor Catwalk (-6, 6, 42) — High catwalks + parkour stepping blocks
            CreateBox(root, "L1_Reactor_MainDeck", new Vector3(-6f, 5.8f, 42f), new Vector3(24f, 0.6f, 14f), palette.DeckMat);
            CreateBox(root, "L1_Reactor_Core", new Vector3(-6f, 9f, 42f), new Vector3(5f, 6f, 5f), palette.LaserTrimMat);
            CreateBox(root, "L1_Reactor_JumpBlock1", new Vector3(14f, 6.2f, 34f), new Vector3(4f, 0.6f, 4f), palette.AlphaTrim);
            CreateBox(root, "L1_Reactor_JumpBlock2", new Vector3(8f, 6.2f, 38f), new Vector3(4f, 0.6f, 4f), palette.AlphaTrim);

            // Sector 6: Extraction Dock (-50, 2, 52) — Final fortified extraction plaza
            CreateBox(root, "L1_Extract_Plaza", new Vector3(-50f, 1.8f, 52f), new Vector3(26f, 0.6f, 24f), palette.DeckMat);
            CreateRamp(root, "L1_Extract_CatwalkRamp", new Vector3(-20f, 5.8f, 44f), new Vector3(-37f, 2.0f, 48f), 4.2f, palette.DeckMat);
            BuildBaseBunker(root, "L1_ExtractBunker", -56f, 56f, -1f, palette.BravoTrim, palette.WallMat, palette.DoorLeafMat);

            // Armoury Bunker (NE sector, opposite corner from Entry Bunker, clear of all existing L1_* geometry)
            output.ArmouryCenter = new Vector3(54f, 0f, 58f);
            BuildBaseBunker(root, "L1_ArmouryBunker", 54f, 58f, -1f, palette.AlphaTrim, palette.WallMat, palette.DoorLeafMat);
            // Lightweight interior Armoury dressing along the back (North, z=65) and outer (East, x=61) walls
            CreateBox(root, "L1_ArmouryBunker_WeaponRack_N1", new Vector3(50.5f, 1.0f, 64.1f), new Vector3(2.8f, 2.0f, 0.7f), palette.CoverMat);
            CreateBox(root, "L1_ArmouryBunker_WeaponRack_N2", new Vector3(57.5f, 1.0f, 64.1f), new Vector3(2.8f, 2.0f, 0.7f), palette.CoverMat);
            CreateBox(root, "L1_ArmouryBunker_LoadoutConsole", new Vector3(54.0f, 0.65f, 63.7f), new Vector3(2.4f, 1.3f, 0.9f), palette.AlphaTrim);
            CreateBox(root, "L1_ArmouryBunker_WeaponRack_E1", new Vector3(60.1f, 1.0f, 58.0f), new Vector3(0.7f, 2.0f, 3.6f), palette.CoverMat);
            ArenaDoor[] allDoors = root.GetComponentsInChildren<ArenaDoor>(true);
            for (int d = 0; d < allDoors.Length; d++)
            {
                ArenaDoor door = allDoors[d];
                if (door != null && door.gameObject.name.StartsWith("L1_ArmouryBunker_"))
                {
                    output.ArmouryDoors.Add(door);
                }
            }

            // 3. Instantiate Every Obstacle from LevelOneLayoutBlueprint
            IReadOnlyList<LevelObstacleSpec> obstacles = LevelOneLayoutBlueprint.GetObstacles();
            for (int i = 0; i < obstacles.Count; i++)
            {
                BuildLevelOneObstacle(root, obstacles[i], palette);
            }

            bool perimeterWallsExist = hasBakedGeometry
                ? HasBakedPerimeterWalls(GameObject.Find("BakedArenaGeometry"))
                : new[] { "L1_Wall_North", "L1_Wall_South", "L1_Wall_West", "L1_Wall_East" }
                    .All(name => root.Find(name) != null && root.Find(name).GetComponent<Collider>() != null);
            int doorCount = root.GetComponentsInChildren<ArenaDoor>(true).Length;
            Debug.Log($"[ArenaLevelBuilder] Story mission 0: hasBakedGeometry={hasBakedGeometry}, bakedRendererCount={bakedRendererCount}, perimeterWallsExist={perimeterWallsExist}, doorCount={doorCount}");

            // Extra climbable ladder & jump blocks for alternate vertical flank routes
            CreateLadder(root, "L1_ExtraLadder_Reactor", new Vector3(-16f, 0f, 35f), new Vector3(-16f, 6f, 35f), Vector3.back, palette.LadderMat);
            CreateVaultBarricade(root, "L1_ExtraVault_Mid", new Vector3(2f, 0.55f, 42f), new Vector3(4f, 1.1f, 0.8f), palette.VaultMat);

            // Grapple anchors across all 6 sectors
            Vector3[] anchors =
            {
                new Vector3(-38f, 7f, -48f),
                new Vector3(-16f, 8f, -32f),
                new Vector3(26f, 12f, -24f),
                new Vector3(36f, 12f, 4f),
                new Vector3(10f, 11f, 38f),
                new Vector3(-24f, 9f, 46f),
                new Vector3(-48f, 8f, 50f)
            };
                for (int i = 0; i < anchors.Length; i++)
                {
                    CreateGrappleAnchor(root, "L1_GrappleAnchor_" + i, anchors[i], palette.AnchorMat);
                }

                // Sector dressing props from Level1ContentTable (non-colliding except active turrets)
                Level1SectorDressingBuilder.BuildAllSectors(root, palette.CoverMat);

                // Elevated Overwatch Catwalk Network (Cargo Yard -> Climb Tower -> Conduit Bridge) + Jump Pads
                BuildOverwatchCatwalkNetwork(root, palette);

                // Phase 3 & 4 enhancements: Batch-3 skins, 6-sector PBR zoning, diegetic signage,
                // HoloBarrier checkpoint arches, exterior vista, ambient VFX, and Valkyrie-4 dropship.
                Level1VisualEnhancer.EnhancedLevelRefs enhanced = Level1VisualEnhancer.EnhanceLevelOne(root, half);
                output.CheckpointArchMaterials.AddRange(enhanced.CheckpointArchMaterials);
                output.DropshipProp = enhanced.DropshipProp;
                output.SharedMaterialCount = enhanced.SharedMaterialCount;
                output.ExteriorVistaTriangles = enhanced.ExteriorVistaTriangles;

                var transitioner = root.gameObject.AddComponent<Level1AtmosphereTransitioner>();
                transitioner.Initialize(Object.FindFirstObjectByType<Light>(), Level1Sector.EntryTrench);
            }

            // 4. Spawns, Patrols, 6 Checkpoints, and 6 Sector Ambush Positions
            for (int i = 0; i < 4; i++)
            {
                output.AlphaSpawns.Add(new Vector3(-58f + i * 2.2f, 0.5f, -56f));
                output.BravoSpawns.Add(new Vector3(-46f + i * 2.2f, 2.4f, 52f));
            }

            IReadOnlyList<LevelSectorSpec> sectors = LevelOneLayoutBlueprint.GetSectors();
            for (int i = 0; i < sectors.Count; i++)
            {
                LevelSectorSpec s = sectors[i];
                Vector3 cpPos = new Vector3(s.Center.X, s.Center.Y + 0.35f, s.Center.Z);
                output.StoryCheckpoints.Add(cpPos);
                output.StoryCheckpointRenderers.Add(
                    CreateObjectiveBeacon(root, "StoryCheckpoint_" + (i + 1), cpPos, new Color(0.18f, 0.85f, 0.98f)));

                Vector3 ambushPos = new Vector3(s.AmbushSpawnPosition.X, s.AmbushSpawnPosition.Y + 0.5f, s.AmbushSpawnPosition.Z);
                output.StoryAmbushPositions.Add(ambushPos);
                output.PatrolWaypoints.Add(ambushPos);
            }

            return output;
        }

        private static bool HasBakedPerimeterWalls(GameObject baked)
        {
            if (baked == null) return false;
            string[] walls = { "L1_Wall_North", "L1_Wall_South", "L1_Wall_West", "L1_Wall_East" };
            for (int i = 0; i < walls.Length; i++)
            {
                Transform wall = baked.transform.Find(walls[i]);
                if (wall == null || wall.GetComponent<Collider>() == null) return false;
            }
            return true;
        }

        private static void BuildLevelOneObstacle(Transform root, LevelObstacleSpec spec, Palette palette)
        {
            Vector3 pos = new Vector3(spec.Position.X, spec.Position.Y, spec.Position.Z);
            Vector3 size = new Vector3(spec.Size.X, spec.Size.Y, spec.Size.Z);
            Vector3 target = new Vector3(spec.TargetPosition.X, spec.TargetPosition.Y, spec.TargetPosition.Z);

            switch (spec.Type)
            {
                case LevelObstacleType.LadderClimb:
                    CreateLadder(root, spec.Id, pos, target, Vector3.back, palette.LadderMat);
                    break;

                case LevelObstacleType.MantleLedge:
                    GameObject ledge = CreateBox(root, spec.Id, pos, size, palette.VaultMat);
                    ledge.AddComponent<ArenaMantleLedge>().Initialize(target, Mathf.Max(size.x, size.z) * 0.65f + 1.2f);
                    break;

                case LevelObstacleType.VaultBarricade:
                    CreateVaultBarricade(root, spec.Id, pos, size, palette.VaultMat);
                    break;

                case LevelObstacleType.JumpGap:
                    // Stepping lip + landing lip framing the jump gap
                    CreateBox(root, spec.Id + "_LaunchLip", pos - new Vector3(0f, 0.25f, size.z * 0.45f), new Vector3(size.x, 0.5f, 2f), palette.AlphaTrim);
                    CreateBox(root, spec.Id + "_LandingLip", target - new Vector3(0f, 0.25f, 0f), new Vector3(size.x, 0.5f, 2.2f), palette.AlphaTrim);
                    break;

                case LevelObstacleType.HazardZone:
                    GameObject hazard = CreateBox(root, spec.Id, pos + new Vector3(0f, 0.08f, 0f), new Vector3(size.x, 0.16f, size.z), palette.HazardMat);
                    if (hazard.TryGetComponent(out Collider hCol))
                    {
                        hCol.enabled = false;
                    }
                    hazard.AddComponent<ArenaHazardZone>().Initialize(size, spec.DamagePerSecond);
                    CreateBox(root, spec.Id + "_Border", pos + new Vector3(0f, 0.18f, 0f), new Vector3(size.x + 0.3f, 0.08f, size.z + 0.3f), palette.LaserTrimMat);
                    break;

                case LevelObstacleType.MovingPlatform:
                    GameObject platform = CreateBox(root, spec.Id, pos, size, palette.AlphaTrim);
                    platform.AddComponent<ArenaMovingPlatform>().Initialize(pos, target, 0.28f);
                    break;

                case LevelObstacleType.Zipline:
                    if (spec.Id == "obs_reactor_zipline_01")
                    {
                        break;
                    }
                    CreateZipline(root, spec.Id, pos, target, palette.ZiplineMat, palette.AnchorMat);
                    break;

                case LevelObstacleType.JumpPad:
                    Vector3 launch = (target - pos).normalized * Mathf.Max(12f, spec.LaunchImpulse) + Vector3.up * 11f;
                    CreateJumpPad(root, spec.Id, pos, launch, palette.JumpPadMat);
                    break;
            }
        }

        private static void CreateLadder(Transform parent, string name, Vector3 bottom, Vector3 top, Vector3 climbNormal, Material mat)
        {
            float height = Mathf.Max(2f, top.y - bottom.y);
            Vector3 mid = (bottom + top) * 0.5f;
            GameObject rail = CreateBox(parent, name, mid, new Vector3(1.1f, height, 0.28f), mat);
            rail.AddComponent<ArenaLadder>().Initialize(bottom, top, climbNormal, 2.6f);
        }

        private static void CreateVaultBarricade(Transform parent, string name, Vector3 position, Vector3 size, Material mat)
        {
            GameObject barricade = CreateBox(parent, name, position, size, mat);
            barricade.AddComponent<ArenaVaultBarricade>().Initialize(size.y + 0.2f, Mathf.Max(size.x, size.z) * 0.6f + 1.4f);
        }

        private static void EnsureArenaReflectionProbe(Transform root, float half)
        {
            var probeGo = new GameObject("L1_ArenaReflectionProbe");
            probeGo.transform.SetParent(root, false);
            probeGo.transform.position = new Vector3(0f, 8f, 0f);
            ReflectionProbe probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.size = new Vector3(half * 2f, 24f, half * 2f);
            probe.intensity = 1.15f;
            probe.resolution = 128;
        }

        private static void BuildLevelOneRoofAndSupports(Transform root, float half, Palette palette)
        {
            // Industrial ceiling bays at y = 16m framing 3 recessed skylight strips (non-colliding).
            float span = half * 2f;
            CreateCeilingPanel(root, "L1_Roof_SouthBay", new Vector3(0f, 16.1f, -50f), new Vector3(span, 0.5f, 44f), palette.WallMat);
            CreateCeilingPanel(root, "L1_Roof_MidSouthBay", new Vector3(0f, 16.1f, -10f), new Vector3(span, 0.5f, 22f), palette.WallMat);
            CreateCeilingPanel(root, "L1_Roof_MidNorthBay", new Vector3(0f, 16.1f, 20f), new Vector3(span, 0.5f, 22f), palette.WallMat);
            CreateCeilingPanel(root, "L1_Roof_NorthBay", new Vector3(0f, 16.1f, 54f), new Vector3(span, 0.5f, 36f), palette.WallMat);

            // Side ceiling wings + cross rafters framing the skylight bays.
            CreateCeilingPanel(root, "L1_Roof_WestWing", new Vector3(-54f, 16.1f, 0f), new Vector3(36f, 0.5f, span), palette.WallMat);
            CreateCeilingPanel(root, "L1_Roof_EastWing", new Vector3(54f, 16.1f, 0f), new Vector3(36f, 0.5f, span), palette.WallMat);
            for (int r = -2; r <= 2; r++)
            {
                CreateCeilingPanel(root, $"L1_Roof_RafterZ_{r + 2}", new Vector3(r * 24f, 15.5f, 0f), new Vector3(1.6f, 0.9f, span), palette.CoverMat);
            }

            // Structural support pillars under elevated decks so none read as floating slabs.
            CreateSupportPillar(root, "L1_CargoDeck_Pillar1", new Vector3(-24.2f, 1.1f, -37.2f), 2.2f, palette.WallMat);
            CreateSupportPillar(root, "L1_CargoDeck_Pillar2", new Vector3(-15.8f, 1.1f, -30.8f), 2.2f, palette.WallMat);

            CreateSupportPillar(root, "L1_TowerBase_Pillar1", new Vector3(20f, 1.9f, -38f), 3.8f, palette.WallMat);
            CreateSupportPillar(root, "L1_TowerBase_Pillar2", new Vector3(32f, 1.9f, -38f), 3.8f, palette.WallMat);
            CreateSupportPillar(root, "L1_TowerBase_Pillar3", new Vector3(20f, 1.9f, -26f), 3.8f, palette.WallMat);
            CreateSupportPillar(root, "L1_TowerBase_Pillar4", new Vector3(32f, 1.9f, -26f), 3.8f, palette.WallMat);
            CreateSupportPillar(root, "L1_TowerUpper_Pillar1", new Vector3(21f, 5.8f, -35f), 4.0f, palette.CoverMat);
            CreateSupportPillar(root, "L1_TowerUpper_Pillar2", new Vector3(31f, 5.8f, -25f), 4.0f, palette.CoverMat);

            CreateSupportPillar(root, "L1_ConduitS_Pillar1", new Vector3(31.8f, 3.9f, -13.2f), 7.8f, palette.WallMat);
            CreateSupportPillar(root, "L1_ConduitS_Pillar2", new Vector3(40.2f, 3.9f, -2.8f), 7.8f, palette.WallMat);
            CreateSupportPillar(root, "L1_ConduitN_Pillar1", new Vector3(31.8f, 3.9f, 7.8f), 7.8f, palette.WallMat);
            CreateSupportPillar(root, "L1_ConduitN_Pillar2", new Vector3(40.2f, 3.9f, 20.2f), 7.8f, palette.WallMat);

            CreateSupportPillar(root, "L1_ReactorDeck_Pillar1", new Vector3(-17f, 2.9f, 35.8f), 5.8f, palette.WallMat);
            CreateSupportPillar(root, "L1_ReactorDeck_Pillar2", new Vector3(5f, 2.9f, 35.8f), 5.8f, palette.WallMat);
            CreateSupportPillar(root, "L1_ReactorDeck_Pillar3", new Vector3(-17f, 2.9f, 48.2f), 5.8f, palette.WallMat);
            CreateSupportPillar(root, "L1_ReactorDeck_Pillar4", new Vector3(5f, 2.9f, 48.2f), 5.8f, palette.WallMat);
        }

        private static void CreateCeilingPanel(Transform root, string name, Vector3 position, Vector3 scale, Material mat)
        {
            GameObject panel = CreateBox(root, name, position, scale, mat);
            if (panel.TryGetComponent(out Collider col))
            {
                col.enabled = false;
            }
        }

        private static void CreateSupportPillar(Transform root, string name, Vector3 centerPos, float height, Material mat)
        {
            CreateBox(root, name, centerPos, new Vector3(1.1f, height, 1.1f), mat);
        }

        private static void BuildOverwatchCatwalkNetwork(Transform root, Palette palette)
        {
            var catwalkGroup = new GameObject("L1_OverwatchCatwalks").transform;
            catwalkGroup.SetParent(root, false);

            GameObject deckPrefab = Resources.Load<GameObject>("Environment/env_floor_roof_deck");
            GameObject railPrefab = Resources.Load<GameObject>("Environment/env_railing_parapet");

            // 1. Cargo Yard Overwatch Balcony overlooking Cargo Yard (-18, 7.8, -44)
            GameObject balcony = CreateBox(catwalkGroup, "L1_Cargo_OverwatchBalcony",
                new Vector3(-18f, 7.6f, -44f), new Vector3(10f, 0.4f, 8f), palette.DeckMat);
            CreateSupportPillar(catwalkGroup, "L1_Overwatch_BalconyPillar_W", new Vector3(-22.2f, 3.7f, -47.2f), 7.4f, palette.WallMat);
            CreateSupportPillar(catwalkGroup, "L1_Overwatch_BalconyPillar_E", new Vector3(-13.8f, 3.7f, -47.2f), 7.4f, palette.WallMat);
            CreateSupportPillar(catwalkGroup, "L1_Overwatch_BalconyPillar_NW", new Vector3(-22.2f, 3.7f, -40.8f), 7.4f, palette.WallMat);
            CreateSupportPillar(catwalkGroup, "L1_Overwatch_BalconyPillar_NE", new Vector3(-13.8f, 3.7f, -40.8f), 7.4f, palette.WallMat);

            SkinWithBatch3Prefab(catwalkGroup, deckPrefab, "L1_Overwatch_BalconyDeckSkin",
                new Vector3(-18f, 7.81f, -44f), Quaternion.identity, new Vector3(2.4f, 0.2f, 1.9f));
            // Exposed south & west parapets (keep north-west jump-pad landing zone clear)
            SkinWithBatch3Prefab(catwalkGroup, railPrefab, "L1_Overwatch_BalconyRail_S",
                new Vector3(-18f, 7.8f, -47.8f), Quaternion.identity, new Vector3(2.4f, 1.0f, 1.0f));
            SkinWithBatch3Prefab(catwalkGroup, railPrefab, "L1_Overwatch_BalconyRail_E",
                new Vector3(-13.2f, 7.8f, -44f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.8f, 1.0f, 1.0f));

            // 2. Link deck from Balcony (-18, 7.8, -44) to Cargo→Tower catwalk start (-16, 7.8, -36)
            CreateCatwalkSpan(catwalkGroup, "L1_OverwatchCatwalk_BalconyLink",
                new Vector3(-18f, 7.6f, -40f), new Vector3(-16f, 7.6f, -35.5f), width: 4.5f, palette.DeckMat, palette.WallMat, deckPrefab, railPrefab,
                addLeftRail: true, addRightRail: false);

            // 3. Primary Overhead Overwatch Catwalk: Cargo Yard (-16, 7.8, -36) -> Climb Tower Upper Tier (26, 7.8, -30)
            CreateCatwalkSpan(catwalkGroup, "L1_OverwatchCatwalk_CargoToTower",
                new Vector3(-16f, 7.6f, -36f), new Vector3(26f, 7.6f, -30f), width: 4.5f, palette.DeckMat, palette.WallMat, deckPrefab, railPrefab,
                addLeftRail: false, addRightRail: true);

            // 4. Elevated bridge link: Climb Tower Upper Tier (31, 7.8, -24) -> Conduit Bridge SouthDeck (36, 7.8, -14)
            CreateCatwalkSpan(catwalkGroup, "L1_OverwatchCatwalk_TowerToConduit",
                new Vector3(31f, 7.6f, -24f), new Vector3(36f, 7.6f, -14f), width: 4.5f, palette.DeckMat, palette.WallMat, deckPrefab, railPrefab,
                addLeftRail: true, addRightRail: true);

            // 5. Functional Jump Pads launching cleanly above y = 7.8m (gravity = 19f, apex >= 9.4m)
            CreateJumpPad(catwalkGroup, "L1_JumpPad_CargoToOverwatch",
                new Vector3(-22f, 0.08f, -32f), new Vector3(2.8f, 19.0f, -8.4f), palette.JumpPadMat);
            CreateJumpPad(catwalkGroup, "L1_JumpPad_MidToCatwalk",
                new Vector3(6f, 0.08f, -34f), new Vector3(1.5f, 18.8f, 1.0f), palette.JumpPadMat);

            // Keep static analyzer clear on unused local
            _ = balcony;
        }

        private static void CreateCatwalkSpan(
            Transform parent,
            string name,
            Vector3 startCenter,
            Vector3 endCenter,
            float width,
            Material deckMat,
            Material pillarMat,
            GameObject deckPrefab,
            GameObject railPrefab,
            bool addLeftRail,
            bool addRightRail)
        {
            Vector3 delta = endCenter - startCenter;
            float length = Mathf.Max(1f, delta.magnitude);
            Vector3 mid = (startCenter + endCenter) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);

            GameObject deck = CreateBox(parent, name, mid, new Vector3(width, 0.4f, length), deckMat);
            deck.transform.rotation = rot;

            // Structural support pillars down to ground (y = 0)
            int pillarCount = Mathf.Max(2, Mathf.FloorToInt(length / 16f) + 1);
            for (int i = 0; i < pillarCount; i++)
            {
                float t = pillarCount == 1 ? 0.5f : i / (float)(pillarCount - 1);
                Vector3 p = Vector3.Lerp(startCenter, endCenter, t);
                float pillarHeight = Mathf.Max(1f, p.y - 0.2f);
                CreateSupportPillar(parent, $"{name}_Pillar_{i}", new Vector3(p.x, pillarHeight * 0.5f, p.z), pillarHeight, pillarMat);
            }

            SkinWithBatch3Prefab(parent, deckPrefab, name + "_DeckSkin",
                new Vector3(mid.x, mid.y + 0.21f, mid.z), rot, new Vector3(width / 4f, 0.2f, length / 4f));

            Vector3 right = rot * Vector3.right;
            if (addLeftRail)
            {
                SkinWithBatch3Prefab(parent, railPrefab, name + "_RailL",
                    mid - right * (width * 0.48f) + Vector3.up * 0.2f,
                    rot * Quaternion.Euler(0f, 90f, 0f),
                    new Vector3(Mathf.Max(0.8f, (length * 0.72f) / 4f), 1.0f, 1.0f));
            }
            if (addRightRail)
            {
                SkinWithBatch3Prefab(parent, railPrefab, name + "_RailR",
                    mid + right * (width * 0.48f) + Vector3.up * 0.2f,
                    rot * Quaternion.Euler(0f, 90f, 0f),
                    new Vector3(Mathf.Max(0.8f, (length * 0.72f) / 4f), 1.0f, 1.0f));
            }
        }

        private static void SkinWithBatch3Prefab(
            Transform parent,
            GameObject prefab,
            string instanceName,
            Vector3 worldPos,
            Quaternion rot,
            Vector3 scale)
        {
            if (prefab == null) return;
            GameObject go = Object.Instantiate(prefab, worldPos, rot, parent);
            go.name = instanceName;
            go.transform.localScale = scale;
            Collider[] cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                cols[i].enabled = false;
            }
        }
    }
}
