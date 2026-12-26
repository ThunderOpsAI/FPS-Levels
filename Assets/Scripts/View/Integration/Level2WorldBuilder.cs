using System.Collections.Generic;
using FPS.Core.Story;
using UnityEngine;
using VanguardBreach.View.Art;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Procedural builder for Story Level 2 ("Signal Blackout — Orbital Transit Dock + Command Concourse +
    /// Exterior Resistance Transport Ship Pad", 180m x 300m, X in [-90, 90], Z in [-70, 230])
    /// and the minimal playable Story Level 3 ("Iron Spire") street-breach stub arena.
    ///
    /// Follows AGENT_PITFALLS.md #9: all child geometry uses explicit localPosition/localRotation helpers.
    /// All Level 2 geometry is strictly contained within X in [-90, 90], Z in [-70, 230].
    /// </summary>
    public static class Level2WorldBuilder
    {
        public const float HalfWidthX = 90f;
        public const float MinZ = -70f;
        public const float MaxZ = 230f;
        public const float Act1MaxZ = 70f;
        public const float Act2MaxZ = 165f;
        public const float HalfDepthZ = 70f;
        public const float FullDepthZ = MaxZ - MinZ;
        public const float CenterZ = (MinZ + MaxZ) * 0.5f;
        public const float WallHeight = 14f;

        private sealed class DockMaterials
        {
            public Material FloorWorn;
            public Material FloorClean;
            public Material ConcreteWall;
            public Material Grating;
            public Material SteelGraphite;
            public Material SteelTitanium;
            public Material HazardStripes;
            public Material RubberFloor;
            public Material GripPanel;
            public Material ZiplineCable;
            public Material AnchorCyan;
            public Material JumpPadCyan;
            public Material LiftEmerald;
            public Material AmberAccent;
            public Material BeaconRed;
            public Material ShipHull;
            public Material ShipTrim;
            public Material CockpitGlass;
            public Material DestructibleCover;
            public Material HazardBarrel;
        }

        public static ArenaLevelBuilder.BuildOutput BuildOrbitalTransitDock()
        {
            var output = new ArenaLevelBuilder.BuildOutput();
            var root = new GameObject("L2_OrbitalTransitDock").transform;

            SetupNightDockLighting();
            DockMaterials mats = LoadDockMaterials();

            // 1. Expanded Containment Shell (180m x 300m, strictly inside [-90, 90] x [-70, 230])
            CreateChildBox(root, "L2_Floor", new Vector3(0f, -0.15f, 0f), new Vector3(HalfWidthX * 2f, 0.3f, 140f), mats.FloorWorn);
            CreateChildBox(root, "L2_Floor_Act2", new Vector3(0f, -0.15f, 117.5f), new Vector3(HalfWidthX * 2f, 0.3f, 95f), mats.FloorClean);
            CreateChildBox(root, "L2_Floor_ExteriorPad", new Vector3(0f, -0.15f, 197.5f), new Vector3(HalfWidthX * 2f, 0.3f, 65f), mats.RubberFloor);

            CreateChildBox(root, "L2_Wall_South", new Vector3(0f, WallHeight * 0.5f, MinZ + 0.5f), new Vector3(HalfWidthX * 2f, WallHeight, 1f), mats.ConcreteWall);
            CreateChildBox(root, "L2_Wall_West", new Vector3(-HalfWidthX + 0.5f, WallHeight * 0.5f, CenterZ), new Vector3(1f, WallHeight, FullDepthZ), mats.ConcreteWall);
            CreateChildBox(root, "L2_Wall_East", new Vector3(HalfWidthX - 0.5f, WallHeight * 0.5f, CenterZ), new Vector3(1f, WallHeight, FullDepthZ), mats.ConcreteWall);
            // Exterior north perimeter fence (low blast wall so the landing pad opens onto the night sky)
            CreateChildBox(root, "L2_Wall_North", new Vector3(0f, 2.25f, MaxZ - 0.5f), new Vector3(HalfWidthX * 2f, 4.5f, 1f), mats.SteelGraphite);
            CreateChildBox(root, "L2_PadBorder_NW", new Vector3(-86f, 4.5f, MaxZ - 2f), new Vector3(3.2f, 9f, 3.2f), mats.SteelTitanium);
            CreateChildBox(root, "L2_PadBorder_NE", new Vector3(86f, 4.5f, MaxZ - 2f), new Vector3(3.2f, 9f, 3.2f), mats.SteelTitanium);

            // Outer hazard border trim strips
            CreateChildBox(root, "L2_DockBorder_S", new Vector3(0f, 0.02f, MinZ + 2f), new Vector3(HalfWidthX * 2f - 4f, 0.04f, 1.2f), mats.HazardStripes);
            CreateChildBox(root, "L2_DockBorder_N", new Vector3(0f, 0.02f, Act1MaxZ - 2f), new Vector3(HalfWidthX * 2f - 4f, 0.04f, 1.2f), mats.HazardStripes);
            CreateChildBox(root, "L2_PadBorder_N", new Vector3(0f, 0.02f, MaxZ - 3.5f), new Vector3(HalfWidthX * 2f - 8f, 0.04f, 1.2f), mats.HazardStripes);

            // 2. Act 1 — Orbital Transit Dock (Z: [-70, +70]) — 3x structural depth
            BuildInsertionZone(root, mats, output);
            BuildWestRelayYard(root, mats, output);
            BuildSouthPowerSubstation(root, mats, output);
            BuildNorthCommsBlockhouse(root, mats, output);
            BuildEastCargoDock(root, mats, output);
            BuildCentralOverpassAndLift(root, mats, output);

            // 3. Act 1 -> Act 2 Boundary (Z = +70): Operable Security Bulkhead
            BuildAct2BoundaryBulkhead(root, mats, output);

            // 4. Act 2 — AI Command Concourse & Lockdown Yard (Z: [+70, +165])
            BuildCommandConcourse(root, mats, output);

            // 5. Act 2 Finale — Exterior Resistance Transport Ship Landing Pad (Z: [+165, +230])
            BuildExteriorLandingPad(root, mats, output);

            // 6. Cross-Dock + Act 2 + Exterior Traversal Network
            BuildTraversalNetwork(root, mats);

            // 7. Patrol Waypoints & Ambush Positions (Act 1 + Act 2 + Exterior Pad)
            PopulateDockSpawnsAndPatrols(output);

            return output;
        }

        public static ArenaLevelBuilder.BuildOutput BuildLevel3IronSpireStub()
        {
            var output = new ArenaLevelBuilder.BuildOutput();
            var root = new GameObject("L3_IronSpire_Stub").transform;

            SetupNightDockLighting(isIronSpire: true);
            DockMaterials mats = LoadDockMaterials();

            // Minimal playable 96m x 64m street-breach stub corridor
            CreateChildBox(root, "L3_Floor", new Vector3(0f, -0.15f, 0f), new Vector3(96f, 0.3f, 64f), mats.FloorWorn);
            CreateChildBox(root, "L3_Wall_North", new Vector3(0f, 6f, 31.5f), new Vector3(96f, 12f, 1f), mats.ConcreteWall);
            CreateChildBox(root, "L3_Wall_South", new Vector3(0f, 6f, -31.5f), new Vector3(96f, 12f, 1f), mats.ConcreteWall);
            CreateChildBox(root, "L3_Wall_West", new Vector3(-47.5f, 6f, 0f), new Vector3(1f, 12f, 64f), mats.ConcreteWall);
            CreateChildBox(root, "L3_Wall_East", new Vector3(47.5f, 6f, 0f), new Vector3(1f, 12f, 64f), mats.ConcreteWall);

            // Central street breach cover + spire monolith landmark
            CreateChildBox(root, "L3_SpireBase", new Vector3(32f, 4f, 0f), new Vector3(10f, 8f, 14f), mats.SteelGraphite);
            CreateChildBox(root, "L3_SpirePylon", new Vector3(34f, 15f, 0f), new Vector3(5f, 22f, 5f), mats.SteelTitanium);
            CreateChildBox(root, "L3_StreetCover_1", new Vector3(-16f, 0.75f, -5f), new Vector3(2.2f, 1.5f, 6f), mats.GripPanel);
            CreateChildBox(root, "L3_StreetCover_2", new Vector3(-6f, 0.75f, 6f), new Vector3(2.2f, 1.5f, 6f), mats.GripPanel);
            CreateChildBox(root, "L3_StreetCover_3", new Vector3(8f, 0.75f, -4f), new Vector3(2.2f, 1.5f, 6f), mats.GripPanel);
            CreateChildBox(root, "L3_StreetCover_4", new Vector3(18f, 0.75f, 7f), new Vector3(2.2f, 1.5f, 6f), mats.GripPanel);

            TrySpawnPrefab(root, "Props/prop_barrier", "L3_EntryBarrier", new Vector3(-28f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            TrySpawnPrefab(root, "Props/prop_container", "L3_Container_N", new Vector3(2f, 0f, 18f), Quaternion.identity);
            TrySpawnPrefab(root, "Props/prop_container", "L3_Container_S", new Vector3(-10f, 0f, -18f), Quaternion.identity);

            output.AlphaSpawns.Add(new Vector3(-38f, 1.0f, 0f));
            output.AlphaSpawns.Add(new Vector3(-36f, 1.0f, -4f));
            output.AlphaSpawns.Add(new Vector3(-36f, 1.0f, 4f));
            output.BravoSpawns.Add(new Vector3(24f, 1.0f, -8f));
            output.BravoSpawns.Add(new Vector3(24f, 1.0f, 8f));
            output.StoryAmbushPositions.Add(new Vector3(4f, 0.5f, 2f));
            output.StoryAmbushPositions.Add(new Vector3(16f, 0.5f, -6f));
            output.PatrolWaypoints.Add(new Vector3(-20f, 0.5f, 0f));
            output.PatrolWaypoints.Add(new Vector3(10f, 0.5f, 0f));
            output.PatrolWaypoints.Add(new Vector3(24f, 0.5f, 0f));
            return output;
        }

        private static void BuildInsertionZone(Transform parent, DockMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var sector = new GameObject("L2_Sector0_InsertionPier").transform;
            sector.SetParent(parent, false);
            sector.localPosition = new Vector3(-68f, 0f, -50f);

            // Arrival deck & hazard landing pad
            CreateChildBox(sector, "Pier_Deck", new Vector3(0f, 0.08f, 0f), new Vector3(24f, 0.16f, 20f), mats.FloorClean);
            CreateChildBox(sector, "Pier_Strip_E", new Vector3(11.5f, 0.17f, 0f), new Vector3(1.0f, 0.05f, 20f), mats.HazardStripes);
            CreateChildBox(sector, "Pier_Strip_N", new Vector3(0f, 0.17f, 9.5f), new Vector3(24f, 0.05f, 1.0f), mats.HazardStripes);

            // Low tactical cover barriers with clear sightlines toward all 4 sectors
            CreateChildBox(sector, "Pier_Cover_N", new Vector3(-4f, 0.65f, 8f), new Vector3(5f, 1.3f, 0.8f), mats.GripPanel);
            CreateChildBox(sector, "Pier_Cover_E", new Vector3(9f, 0.65f, 2f), new Vector3(0.8f, 1.3f, 5f), mats.GripPanel);
            CreateChildBox(sector, "Pier_Cover_NE", new Vector3(6f, 0.65f, 7f), new Vector3(3.5f, 1.3f, 0.8f), mats.SteelGraphite);

            // Destructible supply crate & hazard barrel flank cover
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Pier_DestructibleCover_1", new Vector3(-1f, 0f, 7.5f), new Vector3(2.4f, 1.2f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Pier_HazardBarrel_1", new Vector3(10.2f, 0f, -6f), mats.HazardBarrel));

            TrySpawnPrefab(sector, "Props/prop_barrier", "Pier_Barrier_1", new Vector3(-6f, 0f, 5f), Quaternion.identity);
            TrySpawnPrefab(sector, "Props/prop_crate", "Pier_Crate_1", new Vector3(-9f, 0f, -4f), Quaternion.identity);
            TrySpawnPrefab(sector, "Equipment/pickup_ablative_plate", "Pier_Plate_1", new Vector3(3f, 0.3f, -2f), Quaternion.identity);

            output.AlphaSpawns.Add(new Vector3(-68f, 1.0f, -52f));
            output.AlphaSpawns.Add(new Vector3(-64f, 1.0f, -54f));
            output.AlphaSpawns.Add(new Vector3(-72f, 1.0f, -50f));
        }

        private static void BuildWestRelayYard(Transform parent, DockMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var sector = new GameObject("L2_Sector1_WestRelayYard").transform;
            sector.SetParent(parent, false);
            sector.localPosition = new Vector3(-56f, 0f, 14f);

            // Multi-room industrial warehouse floor & walls (34m x 36m)
            CreateChildBox(sector, "Relay_Floor", new Vector3(0f, 0.05f, 0f), new Vector3(34f, 0.1f, 36f), mats.FloorClean);
            CreateChildBox(sector, "Relay_Wall_West", new Vector3(-16.5f, 4.5f, 0f), new Vector3(1f, 9f, 36f), mats.ConcreteWall);
            CreateChildBox(sector, "Relay_Wall_North", new Vector3(0f, 4.5f, 17.5f), new Vector3(34f, 9f, 1f), mats.ConcreteWall);
            // South wall split for wide entry doorway (4m gap centered at X = 0)
            CreateChildBox(sector, "Relay_Wall_South_W", new Vector3(-9.5f, 4.5f, -17.5f), new Vector3(15f, 9f, 1f), mats.ConcreteWall);
            CreateChildBox(sector, "Relay_Wall_South_E", new Vector3(9.5f, 4.5f, -17.5f), new Vector3(15f, 9f, 1f), mats.ConcreteWall);
            // East wall split for central overpass doorway (4m gap centered at Z = 0)
            CreateChildBox(sector, "Relay_Wall_East_S", new Vector3(16.5f, 4.5f, -10f), new Vector3(1f, 9f, 16f), mats.ConcreteWall);
            CreateChildBox(sector, "Relay_Wall_East_N", new Vector3(16.5f, 4.5f, 10f), new Vector3(1f, 9f, 16f), mats.ConcreteWall);
            // Interior divider wall
            CreateChildBox(sector, "Relay_DividerWall", new Vector3(-2f, 2.2f, 4f), new Vector3(1f, 4.4f, 18f), mats.SteelGraphite);

            // Operable ArenaDoor security doors
            output.Level2SecurityDoors.Add(CreateOperableDoor(sector, "L2_Relay_SouthDoor", new Vector3(0f, 0f, -17.5f), 4f, 3.6f, alignAlongX: true, mats, autoOpen: true, sealedInitially: false));
            output.Level2SecurityDoors.Add(CreateOperableDoor(sector, "L2_Relay_EastDoor", new Vector3(16.5f, 0f, 0f), 4f, 3.6f, alignAlongX: false, mats, autoOpen: true, sealedInitially: false));

            // Enclosed Ground-Level Service Maintenance Bunker / Tunnel (South-West flank under catwalk overhang)
            CreateChildBox(sector, "Relay_ServiceTunnel_WallN", new Vector3(-5f, 1.6f, -5.5f), new Vector3(18f, 3.2f, 0.8f), mats.ConcreteWall);
            CreateChildBox(sector, "Relay_ServiceTunnel_Roof", new Vector3(-5f, 3.35f, -10.5f), new Vector3(18f, 0.4f, 10f), mats.SteelGraphite);
            CreateChildBox(sector, "Relay_ServiceTunnel_Cover", new Vector3(-1f, 0.7f, -10.5f), new Vector3(1.2f, 1.4f, 3.8f), mats.GripPanel);

            // Elevated catwalk (y = 4.2m) + ramp + flanking east exterior walkway
            CreateChildBox(sector, "Relay_Catwalk", new Vector3(-11f, 4.2f, 2f), new Vector3(6f, 0.35f, 28f), mats.Grating);
            CreateChildRamp(sector, "Relay_CatwalkRamp", new Vector3(-11f, 0f, -16f), new Vector3(-11f, 4.2f, -8f), 3.4f, mats.Grating);
            CreateChildBox(sector, "Relay_CatwalkRail", new Vector3(-8.2f, 4.85f, 2f), new Vector3(0.25f, 1.0f, 24f), mats.HazardStripes);
            CreateChildBox(sector, "Relay_EastFlankWalkway", new Vector3(19.5f, 4.2f, 0f), new Vector3(4.5f, 0.35f, 32f), mats.Grating);
            CreateChildRamp(sector, "Relay_EastFlankRamp_S", new Vector3(19.5f, 0f, -21f), new Vector3(19.5f, 4.2f, -12f), 3.6f, mats.Grating);

            // 2nd-Story Rooftop Sniper Deck (y = 9.0m) over North half with parapet & ramp from catwalk
            CreateChildBox(sector, "Relay_RoofDeck", new Vector3(-2f, 9.0f, 9f), new Vector3(28f, 0.4f, 16f), mats.FloorWorn);
            CreateChildBox(sector, "Relay_RoofParapet_S", new Vector3(-2f, 9.7f, 1.2f), new Vector3(26f, 1.0f, 0.45f), mats.SteelTitanium);
            CreateChildBox(sector, "Relay_RoofParapet_E", new Vector3(11.8f, 9.7f, 9f), new Vector3(0.45f, 1.0f, 14f), mats.SteelTitanium);
            CreateChildRamp(sector, "Relay_RoofRamp", new Vector3(-11f, 4.2f, 6f), new Vector3(-11f, 9.0f, 15f), 3.2f, mats.Grating);

            // Interior cover, destructibles & hazard barrels
            CreateChildBox(sector, "Relay_Rack_1", new Vector3(5f, 1.4f, 10f), new Vector3(3.5f, 2.8f, 1.6f), mats.SteelTitanium);
            CreateChildBox(sector, "Relay_Rack_2", new Vector3(10f, 1.4f, -4f), new Vector3(3.5f, 2.8f, 1.6f), mats.SteelTitanium);
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Relay_DestructibleCover_1", new Vector3(4f, 0f, -9f), new Vector3(2.8f, 1.3f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Relay_DestructibleCover_2", new Vector3(2f, 9.2f, 7f), new Vector3(2.8f, 1.2f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Relay_HazardBarrel_1", new Vector3(8.5f, 0f, 4.5f), mats.HazardBarrel));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Relay_HazardBarrel_2", new Vector3(-7f, 0f, -12f), mats.HazardBarrel));

            TrySpawnPrefab(sector, "Environment/env_blast_door", "Relay_BlastDoorFrame", new Vector3(16.5f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            TrySpawnPrefab(sector, "Environment/env_railing_parapet", "Relay_Rail", new Vector3(-8.2f, 4.4f, 8f), Quaternion.identity);
            TrySpawnPrefab(sector, "Props/prop_generator", "Relay_Gen", new Vector3(-12f, 0f, 13f), Quaternion.identity);
            TrySpawnPrefab(sector, "Props/prop_barrel", "Relay_Barrel_1", new Vector3(2f, 0f, -9f), Quaternion.identity);
            TrySpawnPrefab(sector, "Equipment/pickup_ablative_plate", "Relay_Plate", new Vector3(-11f, 4.5f, 10f), Quaternion.identity);

            // Sentry Turret guarding Relay Jammer
            SpawnSentryTurret(sector, "L2_Relay_SentryTurret", new Vector3(11f, 0f, 8f), 140f);

            // Relay Jammer Objective Console [F]
            var jammer = CreateInteractableActor(
                sector,
                "L2_Obj_RelayJammer",
                new Vector3(6f, 0f, 13f),
                Level2InteractableKind.RelayJammer,
                "[F] DISABLE RELAY JAMMER",
                startInteractable: true,
                mats);
            output.Level2Interactables.Add(jammer);

            // Resupply Terminal #1
            var resupply = CreateResupplyTerminal(sector, "L2_Resupply_WestRelay", new Vector3(13f, 0f, -13f), Level2ObjectiveId.DisableRelayJammer, mats);
            output.Level2ResupplyTerminals.Add(resupply);

            output.BravoSpawns.Add(sector.TransformPoint(new Vector3(4f, 1f, -6f)));
            output.BravoSpawns.Add(sector.TransformPoint(new Vector3(0f, 9.6f, 8f)));
            output.StoryAmbushPositions.Add(sector.TransformPoint(new Vector3(8f, 0.5f, 4f)));
        }

        private static void BuildSouthPowerSubstation(Transform parent, DockMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var sector = new GameObject("L2_Sector2_SouthPowerSubstation").transform;
            sector.SetParent(parent, false);
            sector.localPosition = new Vector3(10f, 0f, -44f);

            // Concrete transformer yard pad (46m x 32m)
            CreateChildBox(sector, "Sub_Floor", new Vector3(0f, 0.05f, 0f), new Vector3(46f, 0.1f, 32f), mats.RubberFloor);
            CreateChildBox(sector, "Sub_HazardBand", new Vector3(0f, 0.11f, 15.2f), new Vector3(46f, 0.04f, 1.2f), mats.HazardStripes);

            // Fenced perimeter segments with center gate gap (4m)
            CreateChildBox(sector, "Sub_Fence_W", new Vector3(-22.5f, 1.6f, 0f), new Vector3(0.6f, 3.2f, 22f), mats.SteelGraphite);
            CreateChildBox(sector, "Sub_Fence_E", new Vector3(22.5f, 1.6f, 0f), new Vector3(0.6f, 3.2f, 22f), mats.SteelGraphite);
            CreateChildBox(sector, "Sub_Fence_N_W", new Vector3(-12.25f, 1.6f, 15.5f), new Vector3(20.5f, 3.2f, 0.6f), mats.SteelGraphite);
            CreateChildBox(sector, "Sub_Fence_N_E", new Vector3(12.25f, 1.6f, 15.5f), new Vector3(20.5f, 3.2f, 0.6f), mats.SteelGraphite);

            // Operable North Gate Security Door
            output.Level2SecurityDoors.Add(CreateOperableDoor(sector, "L2_Sub_NorthGate", new Vector3(0f, 0f, 15.5f), 4f, 3.2f, alignAlongX: true, mats, autoOpen: true, sealedInitially: false));

            // Cable Service Underpass Tunnel (East-West flanking deck at Z = 7.5m, roof deck at y = 3.6m)
            CreateChildBox(sector, "Sub_CableTunnel_Roof", new Vector3(0f, 3.6f, 7.5f), new Vector3(26f, 0.4f, 5.2f), mats.Grating);
            CreateChildBox(sector, "Sub_CableTunnel_WallS", new Vector3(-8f, 1.7f, 5.0f), new Vector3(8f, 3.4f, 0.5f), mats.SteelGraphite);
            CreateChildBox(sector, "Sub_CableTunnel_WallN", new Vector3(8f, 1.7f, 10.0f), new Vector3(8f, 3.4f, 0.5f), mats.SteelGraphite);

            // Elevated sniper gantry (y = 5.2m) + flanking side catwalks + Upper Control Deck (y = 9.0m)
            CreateChildBox(sector, "Sub_SniperGantry", new Vector3(0f, 5.2f, -11.5f), new Vector3(36f, 0.4f, 5.5f), mats.Grating);
            CreateChildBox(sector, "Sub_GantryRail", new Vector3(0f, 5.85f, -8.9f), new Vector3(34f, 0.9f, 0.25f), mats.HazardStripes);
            CreateChildRamp(sector, "Sub_GantryRamp_W", new Vector3(-21f, 0f, -4f), new Vector3(-18f, 5.2f, -11.5f), 3.0f, mats.Grating);
            CreateChildRamp(sector, "Sub_GantryRamp_E", new Vector3(21f, 0f, -4f), new Vector3(18f, 5.2f, -11.5f), 3.0f, mats.Grating);
            CreateChildBox(sector, "Sub_FlankCatwalk_W", new Vector3(-19.5f, 4.4f, 4f), new Vector3(3.6f, 0.35f, 18f), mats.Grating);
            CreateChildBox(sector, "Sub_FlankCatwalk_E", new Vector3(19.5f, 4.4f, 4f), new Vector3(3.6f, 0.35f, 18f), mats.Grating);
            CreateChildBox(sector, "Sub_UpperControlDeck", new Vector3(0f, 9.0f, -12.5f), new Vector3(14f, 0.4f, 4.5f), mats.SteelTitanium);
            CreateChildBox(sector, "Sub_UpperControlRail", new Vector3(0f, 9.65f, -10.4f), new Vector3(12f, 0.9f, 0.3f), mats.HazardStripes);

            // Transformer cover blocks, destructibles & hazard barrels
            CreateChildBox(sector, "Sub_Transformer_1", new Vector3(-13f, 1.4f, 3f), new Vector3(4f, 2.8f, 3f), mats.SteelTitanium);
            CreateChildBox(sector, "Sub_Transformer_2", new Vector3(13f, 1.4f, 3f), new Vector3(4f, 2.8f, 3f), mats.SteelTitanium);
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Sub_DestructibleCover_1", new Vector3(-5.5f, 0f, 1.5f), new Vector3(2.8f, 1.3f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Sub_DestructibleCover_2", new Vector3(5.5f, 0f, 1.5f), new Vector3(2.8f, 1.3f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Sub_HazardBarrel_1", new Vector3(-8f, 0f, -4f), mats.HazardBarrel));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Sub_HazardBarrel_2", new Vector3(8f, 0f, -4f), mats.HazardBarrel));

            TrySpawnPrefab(sector, "Props/prop_generator", "Sub_Gen_1", new Vector3(-17f, 0f, -3f), Quaternion.identity);
            TrySpawnPrefab(sector, "Props/prop_generator", "Sub_Gen_2", new Vector3(17f, 0f, -3f), Quaternion.identity);
            TrySpawnPrefab(sector, "Props/prop_barrier", "Sub_Barrier_1", new Vector3(0f, 0f, 9f), Quaternion.identity);
            TrySpawnPrefab(sector, "Equipment/pickup_ablative_plate", "Sub_Plate", new Vector3(0f, 5.5f, -11.5f), Quaternion.identity);

            // 3 Shootable/Damageable Power Core Actors
            Vector3[] coreOffsets =
            {
                new Vector3(-11f, 0f, -2f),
                new Vector3(0f, 0f, -2f),
                new Vector3(11f, 0f, -2f)
            };
            for (int i = 0; i < coreOffsets.Length; i++)
            {
                var core = CreatePowerCoreActor(sector, $"L2_Obj_PowerCore_{i + 1}", coreOffsets[i], i, mats);
                output.Level2PowerCores.Add(core);
            }

            // Resupply Terminal #2
            var resupply = CreateResupplyTerminal(sector, "L2_Resupply_Substation", new Vector3(-19f, 0f, 11f), Level2ObjectiveId.SabotagePowerCores, mats);
            output.Level2ResupplyTerminals.Add(resupply);

            output.BravoSpawns.Add(sector.TransformPoint(new Vector3(0f, 5.6f, -11.5f)));
            output.StoryAmbushPositions.Add(sector.TransformPoint(new Vector3(-6f, 0.5f, 5f)));
        }

        private static void BuildNorthCommsBlockhouse(Transform parent, DockMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var sector = new GameObject("L2_Sector3_NorthCommsBlockhouse").transform;
            sector.SetParent(parent, false);
            sector.localPosition = new Vector3(4f, 0f, 44f);

            // Ground floor (36m x 26m)
            CreateChildBox(sector, "Block_GroundFloor", new Vector3(0f, 0.05f, 0f), new Vector3(36f, 0.1f, 26f), mats.FloorClean);
            CreateChildBox(sector, "Block_Wall_N", new Vector3(0f, 4.5f, 12.5f), new Vector3(36f, 9f, 1f), mats.ConcreteWall);
            CreateChildBox(sector, "Block_Wall_W", new Vector3(-17.5f, 4.5f, 0f), new Vector3(1f, 9f, 26f), mats.ConcreteWall);
            CreateChildBox(sector, "Block_Wall_E", new Vector3(17.5f, 4.5f, 0f), new Vector3(1f, 9f, 26f), mats.ConcreteWall);
            // South wall with front breach doorway (4m gap centered at X = 0)
            CreateChildBox(sector, "Block_Wall_S_W", new Vector3(-10f, 4.5f, -12.5f), new Vector3(16f, 9f, 1f), mats.ConcreteWall);
            CreateChildBox(sector, "Block_Wall_S_E", new Vector3(10f, 4.5f, -12.5f), new Vector3(16f, 9f, 1f), mats.ConcreteWall);

            // Operable security doors (South breach + Roof access hatch)
            output.Level2SecurityDoors.Add(CreateOperableDoor(sector, "L2_Block_SouthDoor", new Vector3(0f, 0f, -12.5f), 4f, 3.6f, alignAlongX: true, mats, autoOpen: true, sealedInitially: false));
            output.Level2SecurityDoors.Add(CreateOperableDoor(sector, "L2_Block_RoofHatchDoor", new Vector3(14f, 9.4f, 0f), 3.6f, 3.0f, alignAlongX: false, mats, autoOpen: true, sealedInitially: false));

            // Ground-level reinforced Maintenance Tunnel Vault inside South flank
            CreateChildBox(sector, "Block_MaintTunnel_Wall", new Vector3(-7f, 1.8f, -6.5f), new Vector3(14f, 3.6f, 0.7f), mats.SteelGraphite);
            CreateChildBox(sector, "Block_MaintTunnel_Cover", new Vector3(-11f, 0.7f, -9.5f), new Vector3(2.2f, 1.4f, 1.0f), mats.GripPanel);

            // 2nd Floor Deck (y = 4.6m) with interior stairwell opening
            CreateChildBox(sector, "Block_2F_Deck_W", new Vector3(-8f, 4.6f, 1f), new Vector3(18f, 0.4f, 22f), mats.SteelGraphite);
            CreateChildBox(sector, "Block_2F_Deck_E", new Vector3(11f, 4.6f, 5f), new Vector3(12f, 0.4f, 14f), mats.SteelGraphite);
            CreateChildRamp(sector, "Block_InteriorStairs", new Vector3(11f, 0f, -10f), new Vector3(11f, 4.6f, -2f), 3.6f, mats.Grating);

            // Flanking exterior catwalks (West + East)
            CreateChildRamp(sector, "Block_ExteriorStairs", new Vector3(-21f, 0f, -10f), new Vector3(-21f, 4.6f, 4f), 3.4f, mats.Grating);
            CreateChildBox(sector, "Block_ExteriorLanding", new Vector3(-19.5f, 4.6f, 6f), new Vector3(5f, 0.4f, 6f), mats.Grating);
            CreateChildBox(sector, "Block_EastFlankCatwalk", new Vector3(20.5f, 4.6f, 2f), new Vector3(4.5f, 0.35f, 20f), mats.Grating);
            CreateChildRamp(sector, "Block_EastFlankRamp", new Vector3(20.5f, 0f, -13f), new Vector3(20.5f, 4.6f, -6f), 3.2f, mats.Grating);

            // Rooftop Antenna Deck (y = 9.2m) + 3rd-Tier Crow's Nest Sniper Perch (y = 13.0m)
            CreateChildBox(sector, "Block_RoofDeck", new Vector3(0f, 9.2f, 0f), new Vector3(36f, 0.4f, 26f), mats.FloorWorn);
            CreateChildBox(sector, "Block_RoofParapet_S", new Vector3(0f, 9.9f, -12.6f), new Vector3(34f, 1.0f, 0.5f), mats.SteelTitanium);
            CreateChildBox(sector, "Block_CrowsNestDeck", new Vector3(0f, 13.0f, 4f), new Vector3(10f, 0.4f, 8f), mats.SteelTitanium);
            CreateChildBox(sector, "Block_CrowsNestRail_S", new Vector3(0f, 13.7f, 0.2f), new Vector3(9.6f, 1.0f, 0.35f), mats.HazardStripes);
            CreateChildBox(sector, "Block_AntennaMast", new Vector3(0f, 17.5f, 4f), new Vector3(1.2f, 12f, 1.2f), mats.SteelTitanium);
            CreateChildBox(sector, "Block_AntennaDish", new Vector3(0f, 23.8f, 4f), new Vector3(6f, 0.5f, 6f), mats.AmberAccent);

            // Interior cover, destructibles & hazard barrels
            CreateChildBox(sector, "Block_2F_Cover_1", new Vector3(-4f, 5.45f, -4f), new Vector3(4f, 1.3f, 0.8f), mats.GripPanel);
            CreateChildBox(sector, "Block_1F_Cover_1", new Vector3(-6f, 0.65f, -4f), new Vector3(4f, 1.3f, 0.8f), mats.GripPanel);
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Block_DestructibleCover_1", new Vector3(4f, 0f, -2f), new Vector3(2.8f, 1.3f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Block_DestructibleCover_2", new Vector3(-11f, 4.8f, 2f), new Vector3(2.6f, 1.2f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Block_HazardBarrel_1", new Vector3(6f, 0f, 4f), mats.HazardBarrel));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Block_HazardBarrel_2", new Vector3(-2f, 9.4f, -8f), mats.HazardBarrel));

            TrySpawnPrefab(sector, "Environment/env_floor_roof_deck", "Block_DeckTrim", new Vector3(0f, 9.45f, -6f), Quaternion.identity);
            TrySpawnPrefab(sector, "Environment/env_ramp_stairs_ladder", "Block_SideLadder", new Vector3(18.2f, 0f, -6f), Quaternion.identity);
            TrySpawnPrefab(sector, "Props/prop_crate", "Block_Crate_1", new Vector3(-11f, 0f, 6f), Quaternion.identity);

            // 2nd Floor Intel Server Terminal [F] (starts 15s hold)
            var intel = CreateInteractableActor(
                sector,
                "L2_Obj_IntelServer",
                new Vector3(-8f, 4.8f, 6f),
                Level2InteractableKind.IntelServer,
                "[F] START INTEL UPLOAD (15s)",
                startInteractable: true,
                mats);
            output.Level2Interactables.Add(intel);

            // Resupply Terminal #3
            var resupply = CreateResupplyTerminal(sector, "L2_Resupply_Blockhouse", new Vector3(12f, 0f, 8f), Level2ObjectiveId.DownloadServerIntel, mats);
            output.Level2ResupplyTerminals.Add(resupply);

            output.BravoSpawns.Add(sector.TransformPoint(new Vector3(-4f, 5.2f, 4f)));
            output.StoryAmbushPositions.Add(sector.TransformPoint(new Vector3(0f, 0.5f, 2f)));
        }

        private static void BuildEastCargoDock(Transform parent, DockMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var sector = new GameObject("L2_Sector4_EastCargoDock").transform;
            sector.SetParent(parent, false);
            sector.localPosition = new Vector3(58f, 0f, -6f);

            // Wide shipping apron (44m x 64m)
            CreateChildBox(sector, "Cargo_Floor", new Vector3(0f, 0.05f, 0f), new Vector3(44f, 0.1f, 64f), mats.FloorWorn);

            // West security fence with operable Cargo West Gate facing Central Overpass
            CreateChildBox(sector, "Cargo_WestFence_S", new Vector3(-21.5f, 2.2f, -15f), new Vector3(0.8f, 4.4f, 24f), mats.SteelGraphite);
            CreateChildBox(sector, "Cargo_WestFence_N", new Vector3(-21.5f, 2.2f, 17f), new Vector3(0.8f, 4.4f, 24f), mats.SteelGraphite);
            output.Level2SecurityDoors.Add(CreateOperableDoor(sector, "L2_Cargo_WestGate", new Vector3(-21.5f, 0f, 1f), 4f, 3.6f, alignAlongX: false, mats, autoOpen: true, sealedInitially: false));

            // Shipping container maze
            Vector3[] containerPositions =
            {
                new Vector3(-12f, 0f, -20f),
                new Vector3(4f, 0f, -22f),
                new Vector3(-6f, 0f, -8f),
                new Vector3(10f, 0f, -6f),
                new Vector3(-12f, 0f, 10f),
                new Vector3(6f, 0f, 12f),
                new Vector3(-2f, 0f, 24f)
            };
            for (int i = 0; i < containerPositions.Length; i++)
            {
                Quaternion rot = (i % 2 == 0) ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
                if (!TrySpawnPrefab(sector, "Props/prop_container", $"Cargo_Container_{i + 1}", containerPositions[i], rot))
                {
                    CreateChildBox(sector, $"Cargo_ContainerFallback_{i + 1}", containerPositions[i] + new Vector3(0f, 1.4f, 0f), new Vector3(3f, 2.8f, 7f), mats.SteelGraphite);
                }
            }

            // Enclosed Container Service Tunnel (double-wall corridor with elevated catwalk roof y = 4.2m)
            CreateChildBox(sector, "Cargo_ServiceTunnel_W", new Vector3(-4.5f, 1.8f, 2f), new Vector3(0.7f, 3.6f, 18f), mats.SteelGraphite);
            CreateChildBox(sector, "Cargo_ServiceTunnel_E", new Vector3(-1.0f, 1.8f, 2f), new Vector3(0.7f, 3.6f, 18f), mats.SteelGraphite);
            CreateChildBox(sector, "Cargo_ServiceTunnel_Deck", new Vector3(-2.75f, 4.0f, 2f), new Vector3(4.5f, 0.35f, 22f), mats.Grating);
            CreateChildRamp(sector, "Cargo_FlankRamp_S", new Vector3(-2.75f, 0f, -15f), new Vector3(-2.75f, 4.0f, -8.5f), 3.6f, mats.Grating);
            CreateChildRamp(sector, "Cargo_FlankRamp_N", new Vector3(-2.75f, 0f, 19f), new Vector3(-2.75f, 4.0f, 12.5f), 3.6f, mats.Grating);

            // Overhead Crane Gantry frame + Operator Rooftop Sniper Deck (y = 12.7m)
            CreateChildBox(sector, "Cargo_CraneLeg_NW", new Vector3(-16f, 6f, 18f), new Vector3(1.4f, 12f, 1.4f), mats.HazardStripes);
            CreateChildBox(sector, "Cargo_CraneLeg_NE", new Vector3(16f, 6f, 18f), new Vector3(1.4f, 12f, 1.4f), mats.HazardStripes);
            CreateChildBox(sector, "Cargo_CraneLeg_SW", new Vector3(-16f, 6f, -14f), new Vector3(1.4f, 12f, 1.4f), mats.HazardStripes);
            CreateChildBox(sector, "Cargo_CraneLeg_SE", new Vector3(16f, 6f, -14f), new Vector3(1.4f, 12f, 1.4f), mats.HazardStripes);
            CreateChildBox(sector, "Cargo_CraneBridge", new Vector3(0f, 12f, 2f), new Vector3(34f, 1.4f, 3.2f), mats.SteelTitanium);
            CreateChildBox(sector, "Cargo_CraneSniperDeck", new Vector3(0f, 12.8f, 2f), new Vector3(16f, 0.35f, 5.2f), mats.Grating);
            CreateChildBox(sector, "Cargo_CraneParapet_N", new Vector3(0f, 13.4f, 4.4f), new Vector3(15f, 0.9f, 0.3f), mats.HazardStripes);
            CreateChildBox(sector, "Cargo_CraneParapet_S", new Vector3(0f, 13.4f, -0.4f), new Vector3(15f, 0.9f, 0.3f), mats.HazardStripes);

            // Armored convoy truck barricades near Extraction Beacon
            CreateChildBox(sector, "Cargo_ConvoyTruck_1", new Vector3(2f, 1.4f, 2f), new Vector3(3.4f, 2.8f, 8.5f), mats.SteelGraphite);
            CreateChildBox(sector, "Cargo_ConvoyTruck_2", new Vector3(-8f, 1.4f, 18f), new Vector3(8.5f, 2.8f, 3.4f), mats.SteelGraphite);

            // Destructible cover & explosive hazard barrels
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Cargo_DestructibleCover_1", new Vector3(6f, 0f, -12f), new Vector3(2.8f, 1.3f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Cargo_DestructibleCover_2", new Vector3(10f, 0f, 14f), new Vector3(2.8f, 1.3f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Cargo_HazardBarrel_1", new Vector3(9f, 0f, 4f), mats.HazardBarrel));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Cargo_HazardBarrel_2", new Vector3(-9f, 0f, -2f), mats.HazardBarrel));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Cargo_HazardBarrel_3", new Vector3(4f, 0f, 20f), mats.HazardBarrel));

            TrySpawnPrefab(sector, "Props/prop_barrier", "Cargo_Barricade_1", new Vector3(-4f, 0f, 2f), Quaternion.identity);
            TrySpawnPrefab(sector, "Props/prop_barrel", "Cargo_Barrel_1", new Vector3(9f, 0f, 4f), Quaternion.identity);
            TrySpawnPrefab(sector, "Equipment/pickup_ablative_plate", "Cargo_Plate", new Vector3(12f, 0.3f, 20f), Quaternion.identity);

            // Sentry turret guarding convoy beacon
            SpawnSentryTurret(sector, "L2_Cargo_SentryTurret", new Vector3(10f, 0f, 2f), 140f);

            // Extraction Beacon Objective [F]
            var beacon = CreateInteractableActor(
                sector,
                "L2_Obj_ConvoyBeacon",
                new Vector3(12f, 0f, 18f),
                Level2InteractableKind.ConvoyBeacon,
                "[F] SECURE CONVOY BEACON",
                startInteractable: true,
                mats);
            output.Level2Interactables.Add(beacon);

            // Resupply Terminal #4
            var resupply = CreateResupplyTerminal(sector, "L2_Resupply_CargoDock", new Vector3(-16f, 0f, -2f), Level2ObjectiveId.SecureCargoConvoy, mats);
            output.Level2ResupplyTerminals.Add(resupply);

            output.BravoSpawns.Add(sector.TransformPoint(new Vector3(0f, 1f, 8f)));
            output.StoryAmbushPositions.Add(sector.TransformPoint(new Vector3(-6f, 0.5f, 14f)));
        }

        private static void BuildCentralOverpassAndLift(Transform parent, DockMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var hub = new GameObject("L2_CentralOverpassAndLift").transform;
            hub.SetParent(parent, false);
            hub.localPosition = Vector3.zero;

            // Central lower plaza & support pillars
            CreateChildBox(hub, "Hub_Plaza", new Vector3(0f, 0.06f, 0f), new Vector3(36f, 0.12f, 36f), mats.FloorClean);
            CreateChildBox(hub, "Hub_Pillar_SW", new Vector3(-9f, 2.25f, -9f), new Vector3(1.4f, 4.5f, 1.4f), mats.ConcreteWall);
            CreateChildBox(hub, "Hub_Pillar_SE", new Vector3(9f, 2.25f, -9f), new Vector3(1.4f, 4.5f, 1.4f), mats.ConcreteWall);
            CreateChildBox(hub, "Hub_Pillar_NW", new Vector3(-9f, 2.25f, 9f), new Vector3(1.4f, 4.5f, 1.4f), mats.ConcreteWall);
            CreateChildBox(hub, "Hub_Pillar_NE", new Vector3(9f, 2.25f, 9f), new Vector3(1.4f, 4.5f, 1.4f), mats.ConcreteWall);

            // Tier-1 Overpass Bridge Deck (y = 4.4m) — strategic Act 1 rally hub (extraction moved to Exterior Ship Pad)
            CreateChildBox(hub, "Hub_OverpassDeck", new Vector3(0f, 4.4f, 0f), new Vector3(24f, 0.4f, 24f), mats.Grating);
            CreateChildBox(hub, "Hub_LiftPad", new Vector3(0f, 4.65f, 0f), new Vector3(10f, 0.18f, 10f), mats.SteelTitanium);
            CreateChildBox(hub, "Hub_LiftRing", new Vector3(0f, 4.76f, 0f), new Vector3(11.2f, 0.08f, 11.2f), mats.HazardStripes);

            // 4 Bridge Arms connecting all sectors
            CreateChildBox(hub, "Hub_Arm_West", new Vector3(-24f, 4.4f, 0f), new Vector3(24f, 0.4f, 6f), mats.Grating);
            CreateChildBox(hub, "Hub_Arm_East", new Vector3(24f, 4.4f, 0f), new Vector3(24f, 0.4f, 6f), mats.Grating);
            CreateChildBox(hub, "Hub_Arm_North", new Vector3(0f, 4.4f, 20f), new Vector3(6f, 0.4f, 16f), mats.Grating);
            CreateChildBox(hub, "Hub_Arm_South", new Vector3(0f, 4.4f, -20f), new Vector3(6f, 0.4f, 16f), mats.Grating);

            // Ramps from ground plaza to Overpass
            CreateChildRamp(hub, "Hub_Ramp_West", new Vector3(-38f, 0f, 0f), new Vector3(-24f, 4.4f, 0f), 4.2f, mats.Grating);
            CreateChildRamp(hub, "Hub_Ramp_East", new Vector3(38f, 0f, 0f), new Vector3(24f, 4.4f, 0f), 4.2f, mats.Grating);
            CreateChildRamp(hub, "Hub_Ramp_North", new Vector3(0f, 0f, 32f), new Vector3(0f, 4.4f, 20f), 4.2f, mats.Grating);
            CreateChildRamp(hub, "Hub_Ramp_South", new Vector3(0f, 0f, -32f), new Vector3(0f, 4.4f, -20f), 4.2f, mats.Grating);

            // Ground cover under the overpass
            CreateChildBox(hub, "Hub_UnderCover_W", new Vector3(-6f, 0.8f, 0f), new Vector3(1.2f, 1.6f, 5f), mats.GripPanel);
            CreateChildBox(hub, "Hub_UnderCover_E", new Vector3(6f, 0.8f, 0f), new Vector3(1.2f, 1.6f, 5f), mats.GripPanel);

            // Tier-2 Sniper Lookout Gantry (y = 8.6m)
            CreateChildBox(hub, "Hub_Tier2Bridge", new Vector3(0f, 8.6f, -9f), new Vector3(18f, 0.35f, 4.2f), mats.SteelTitanium);

            output.ArmouryCenter = new Vector3(0f, 4.7f, 0f);
        }

        private static void BuildAct2BoundaryBulkhead(Transform parent, DockMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var wallRoot = new GameObject("L2_Act2_Boundary").transform;
            wallRoot.SetParent(parent, false);
            wallRoot.localPosition = new Vector3(0f, 0f, Act1MaxZ);

            // Massive dividing wall at Z = +70 with a 12m-wide central Security Bulkhead opening
            CreateChildBox(wallRoot, "Act2_BoundaryWall_W", new Vector3(-48f, WallHeight * 0.5f, 0f), new Vector3(84f, WallHeight, 1.6f), mats.ConcreteWall);
            CreateChildBox(wallRoot, "Act2_BoundaryWall_E", new Vector3(48f, WallHeight * 0.5f, 0f), new Vector3(84f, WallHeight, 1.6f), mats.ConcreteWall);
            CreateChildBox(wallRoot, "Act2_BoundaryLintel", new Vector3(0f, 10.25f, 0f), new Vector3(12f, 7.5f, 1.8f), mats.SteelTitanium);
            CreateChildBox(wallRoot, "Act2_BoundaryFrame_W", new Vector3(-6.4f, 3.25f, 0f), new Vector3(0.8f, 6.5f, 2.2f), mats.HazardStripes);
            CreateChildBox(wallRoot, "Act2_BoundaryFrame_E", new Vector3(6.4f, 3.25f, 0f), new Vector3(0.8f, 6.5f, 2.2f), mats.HazardStripes);

            // Massive operable Security Bulkhead (starts sealed until all 4 Act 1 objectives complete)
            ArenaDoor bulkhead = CreateOperableDoor(
                wallRoot,
                "L2_Act2_SecurityBulkhead",
                Vector3.zero,
                doorWidth: 12f,
                doorHeight: 6.5f,
                alignAlongX: true,
                mats,
                autoOpen: false,
                sealedInitially: true,
                autoDetectRadius: 7.5f);
            output.Level2Act2BulkheadDoor = bulkhead;
            output.Level2SecurityDoors.Add(bulkhead);
        }

        private static void BuildCommandConcourse(Transform parent, DockMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var sector = new GameObject("L2_Sector5_CommandConcourse").transform;
            sector.SetParent(parent, false);
            // Local Z in [-47.5, +47.5] maps to world Z in [+70, +165]
            sector.localPosition = new Vector3(0f, 0f, 117.5f);

            // Central armored spine avenue leading North from bulkhead to Outer Gate
            CreateChildBox(sector, "Concourse_Spine", new Vector3(0f, 0.04f, 0f), new Vector3(18f, 0.08f, 92f), mats.FloorWorn);
            CreateChildBox(sector, "Concourse_LaneStrip_W", new Vector3(-8.5f, 0.09f, 0f), new Vector3(0.8f, 0.04f, 90f), mats.HazardStripes);
            CreateChildBox(sector, "Concourse_LaneStrip_E", new Vector3(8.5f, 0.09f, 0f), new Vector3(0.8f, 0.04f, 90f), mats.HazardStripes);

            // Entry Courtyard fortified cover & Act 2 Resupply Terminal (world Z = 86)
            CreateChildBox(sector, "Concourse_EntryCover_W", new Vector3(-10f, 0.85f, -34f), new Vector3(6f, 1.7f, 1.2f), mats.GripPanel);
            CreateChildBox(sector, "Concourse_EntryCover_E", new Vector3(10f, 0.85f, -34f), new Vector3(6f, 1.7f, 1.2f), mats.GripPanel);
            CreateChildBox(sector, "Concourse_EntryShield", new Vector3(0f, 0.9f, -29f), new Vector3(6.5f, 1.8f, 1.2f), mats.SteelGraphite);
            output.Level2Act2ResupplyTerminal = CreateResupplyTerminal(
                sector,
                "L2_Resupply_CommandConcourse",
                new Vector3(0f, 0f, -31.5f),
                Level2ObjectiveId.DisableRelayJammer,
                mats);

            // Mid-Concourse Bulkhead Divider with operable internal security door (world Z = 117.5)
            CreateChildBox(sector, "Concourse_MidWall_W", new Vector3(-31f, 3.0f, 0f), new Vector3(56f, 6.0f, 1.2f), mats.ConcreteWall);
            CreateChildBox(sector, "Concourse_MidWall_E", new Vector3(31f, 3.0f, 0f), new Vector3(56f, 6.0f, 1.2f), mats.ConcreteWall);
            CreateChildBox(sector, "Concourse_MidLintel", new Vector3(0f, 4.9f, 0f), new Vector3(6f, 2.2f, 1.4f), mats.SteelTitanium);
            output.Level2SecurityDoors.Add(CreateOperableDoor(
                sector,
                "L2_Concourse_MidGate",
                Vector3.zero,
                doorWidth: 6f,
                doorHeight: 3.8f,
                alignAlongX: true,
                mats,
                autoOpen: true,
                sealedInitially: false,
                autoDetectRadius: 5.5f));

            // Underground-style Lower Service Bypass Tunnels (West & East flanking corridors under walkways)
            BuildConcourseBypassTunnel(sector, "West", -26f, mats);
            BuildConcourseBypassTunnel(sector, "East", 26f, mats);

            // Upper Perimeter Catwalks (Y = 6.2m) & Cross-Concourse Sniper Bridge
            CreateChildBox(sector, "Concourse_Catwalk_W", new Vector3(-58f, 6.2f, 0f), new Vector3(6f, 0.4f, 76f), mats.Grating);
            CreateChildBox(sector, "Concourse_Catwalk_E", new Vector3(58f, 6.2f, 0f), new Vector3(6f, 0.4f, 76f), mats.Grating);
            CreateChildBox(sector, "Concourse_CatwalkRail_W", new Vector3(-55.2f, 6.85f, 0f), new Vector3(0.3f, 1.0f, 74f), mats.HazardStripes);
            CreateChildBox(sector, "Concourse_CatwalkRail_E", new Vector3(55.2f, 6.85f, 0f), new Vector3(0.3f, 1.0f, 74f), mats.HazardStripes);
            CreateChildRamp(sector, "Concourse_Ramp_SW", new Vector3(-58f, 0f, -44f), new Vector3(-58f, 6.2f, -34f), 4.0f, mats.Grating);
            CreateChildRamp(sector, "Concourse_Ramp_NW", new Vector3(-58f, 0f, 44f), new Vector3(-58f, 6.2f, 34f), 4.0f, mats.Grating);
            CreateChildRamp(sector, "Concourse_Ramp_SE", new Vector3(58f, 0f, -44f), new Vector3(58f, 6.2f, -34f), 4.0f, mats.Grating);
            CreateChildRamp(sector, "Concourse_Ramp_NE", new Vector3(58f, 0f, 44f), new Vector3(58f, 6.2f, 34f), 4.0f, mats.Grating);
            CreateChildBox(sector, "Concourse_SniperBridge", new Vector3(0f, 6.2f, 0f), new Vector3(114f, 0.4f, 5.2f), mats.SteelTitanium);

            // North Lockdown Sniper Perch (Y = 9.5m, world Z = 152) flanking Outer Gate
            CreateChildBox(sector, "Concourse_NorthPerch_W", new Vector3(-30f, 9.5f, 34.5f), new Vector3(16f, 0.4f, 6f), mats.SteelTitanium);
            CreateChildBox(sector, "Concourse_NorthPerch_E", new Vector3(30f, 9.5f, 34.5f), new Vector3(16f, 0.4f, 6f), mats.SteelTitanium);

            // Two Orbital Launch Clamps (world Z = 128, local Z = +10.5)
            output.Level2LaunchClamps.Add(BuildLaunchClamp(sector, "L2_LaunchClamp_W", new Vector3(-36f, 0f, 10.5f), "[F] OVERRIDE WEST LAUNCH CLAMP", mats));
            output.Level2LaunchClamps.Add(BuildLaunchClamp(sector, "L2_LaunchClamp_E", new Vector3(36f, 0f, 10.5f), "[F] OVERRIDE EAST LAUNCH CLAMP", mats));

            // Courtyard AI Monolith Pylons & Cover
            CreateChildBox(sector, "Concourse_Monolith_W", new Vector3(-18f, 3.5f, -18f), new Vector3(3.2f, 7f, 3.2f), mats.SteelGraphite);
            CreateChildBox(sector, "Concourse_Monolith_E", new Vector3(18f, 3.5f, -18f), new Vector3(3.2f, 7f, 3.2f), mats.SteelGraphite);
            CreateChildBox(sector, "Concourse_ClampCover_W", new Vector3(-28f, 0.85f, 22f), new Vector3(5.5f, 1.7f, 1.2f), mats.GripPanel);
            CreateChildBox(sector, "Concourse_ClampCover_E", new Vector3(28f, 0.85f, 22f), new Vector3(5.5f, 1.7f, 1.2f), mats.GripPanel);

            // Destructible Cover & Explosive Hazard Barrels
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Concourse_DestructibleCover_1", new Vector3(-14f, 0f, -10f), new Vector3(3.0f, 1.3f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Concourse_DestructibleCover_2", new Vector3(14f, 0f, -10f), new Vector3(3.0f, 1.3f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Concourse_DestructibleCover_3", new Vector3(-16f, 0f, 18f), new Vector3(3.0f, 1.3f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Concourse_DestructibleCover_4", new Vector3(16f, 0f, 18f), new Vector3(3.0f, 1.3f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Concourse_HazardBarrel_1", new Vector3(-26f, 0f, 12f), mats.HazardBarrel));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Concourse_HazardBarrel_2", new Vector3(26f, 0f, 12f), mats.HazardBarrel));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Concourse_HazardBarrel_3", new Vector3(-12f, 0f, -24f), mats.HazardBarrel));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Concourse_HazardBarrel_4", new Vector3(12f, 0f, -24f), mats.HazardBarrel));

            // Dual Sentry Turrets guarding Launch Clamp aprons
            SpawnSentryTurret(sector, "L2_Concourse_Turret_W", new Vector3(-44f, 0f, 20f), 160f);
            SpawnSentryTurret(sector, "L2_Concourse_Turret_E", new Vector3(44f, 0f, 20f), 160f);

            output.BravoSpawns.Add(sector.TransformPoint(new Vector3(-36f, 1f, 24f)));
            output.BravoSpawns.Add(sector.TransformPoint(new Vector3(36f, 1f, 24f)));
            output.BravoSpawns.Add(sector.TransformPoint(new Vector3(0f, 6.8f, 0f)));
            output.StoryAmbushPositions.Add(sector.TransformPoint(new Vector3(-18f, 0.5f, -12f)));
            output.StoryAmbushPositions.Add(sector.TransformPoint(new Vector3(18f, 0.5f, -12f)));
            output.StoryAmbushPositions.Add(sector.TransformPoint(new Vector3(0f, 0.5f, 28f)));
        }

        private static void BuildConcourseBypassTunnel(Transform parent, string side, float xOffset, DockMaterials mats)
        {
            var tunnel = new GameObject($"Concourse_BypassTunnel_{side}").transform;
            tunnel.SetParent(parent, false);
            tunnel.localPosition = new Vector3(xOffset, 0f, -18f);

            CreateChildBox(tunnel, "Tunnel_Wall_Inner", new Vector3(side == "West" ? 3.2f : -3.2f, 1.8f, 0f), new Vector3(0.7f, 3.6f, 32f), mats.ConcreteWall);
            CreateChildBox(tunnel, "Tunnel_Wall_Outer", new Vector3(side == "West" ? -3.2f : 3.2f, 1.8f, 0f), new Vector3(0.7f, 3.6f, 32f), mats.ConcreteWall);
            CreateChildBox(tunnel, "Tunnel_RoofDeck", new Vector3(0f, 3.8f, 0f), new Vector3(7.2f, 0.4f, 32f), mats.Grating);
            CreateChildBox(tunnel, "Tunnel_Cover", new Vector3(0f, 0.7f, 0f), new Vector3(2.2f, 1.4f, 0.9f), mats.GripPanel);
        }

        private static Level2InteractableObjectiveActor BuildLaunchClamp(
            Transform parent,
            string name,
            Vector3 localPos,
            string promptLabel,
            DockMaterials mats)
        {
            var clampRoot = new GameObject(name).transform;
            clampRoot.SetParent(parent, false);
            clampRoot.localPosition = localPos;
            clampRoot.localRotation = Quaternion.identity;

            // Heavy clamp gantry base & twin pylon arms
            CreateChildBox(clampRoot, "Clamp_BasePad", new Vector3(0f, 0.25f, 0f), new Vector3(11f, 0.5f, 11f), mats.SteelGraphite);
            CreateChildBox(clampRoot, "Clamp_Pylon_L", new Vector3(-3.8f, 6.0f, 0f), new Vector3(1.8f, 12f, 2.8f), mats.SteelTitanium);
            CreateChildBox(clampRoot, "Clamp_Pylon_R", new Vector3(3.8f, 6.0f, 0f), new Vector3(1.8f, 12f, 2.8f), mats.SteelTitanium);
            CreateChildBox(clampRoot, "Clamp_CrossBeam", new Vector3(0f, 10.5f, 0f), new Vector3(9.4f, 1.6f, 2.4f), mats.HazardStripes);
            CreateChildBox(clampRoot, "Clamp_EnergyCore", new Vector3(0f, 6.2f, 0f), new Vector3(2.6f, 6.4f, 2.6f), mats.AmberAccent);

            // Interactable override console planted in front of the clamp base
            return CreateInteractableActor(
                clampRoot,
                name + "_Console",
                new Vector3(0f, 0.5f, -4.6f),
                Level2InteractableKind.LaunchClamp,
                promptLabel,
                startInteractable: false,
                mats);
        }

        private static void BuildExteriorLandingPad(Transform parent, DockMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var sector = new GameObject("L2_Sector6_ExteriorLandingPad").transform;
            sector.SetParent(parent, false);
            // Local Z in [-32.5, +32.5] maps to world Z in [+165, +230]
            sector.localPosition = new Vector3(0f, 0f, 197.5f);

            // Outer Perimeter Wall at Z = +165 (local Z = -32.5) with 10m central gate
            CreateChildBox(sector, "OuterWall_W", new Vector3(-47.5f, 4.5f, -32.5f), new Vector3(85f, 9f, 1.4f), mats.ConcreteWall);
            CreateChildBox(sector, "OuterWall_E", new Vector3(47.5f, 4.5f, -32.5f), new Vector3(85f, 9f, 1.4f), mats.ConcreteWall);
            CreateChildBox(sector, "OuterGate_Lintel", new Vector3(0f, 7.25f, -32.5f), new Vector3(10f, 3.5f, 1.6f), mats.SteelTitanium);
            output.Level2OuterGateDoor = CreateOperableDoor(
                sector,
                "L2_OuterPerimeterGate",
                new Vector3(0f, 0f, -32.5f),
                doorWidth: 10f,
                doorHeight: 5.5f,
                alignAlongX: true,
                mats,
                autoOpen: false,
                sealedInitially: true,
                autoDetectRadius: 7.0f);
            output.Level2SecurityDoors.Add(output.Level2OuterGateDoor);

            // Raised Exterior Tarmac Landing Pad (64m x 48m)
            CreateChildBox(sector, "Pad_TarmacDeck", new Vector3(0f, 0.08f, 1.5f), new Vector3(64f, 0.16f, 48f), mats.FloorWorn);
            CreateChildBox(sector, "Pad_Trim_S", new Vector3(0f, 0.17f, -22f), new Vector3(64f, 0.04f, 1.0f), mats.HazardStripes);
            CreateChildBox(sector, "Pad_Trim_N", new Vector3(0f, 0.17f, 25f), new Vector3(64f, 0.04f, 1.0f), mats.HazardStripes);
            CreateChildBox(sector, "Pad_Trim_W", new Vector3(-31.5f, 0.17f, 1.5f), new Vector3(1.0f, 0.04f, 48f), mats.HazardStripes);
            CreateChildBox(sector, "Pad_Trim_E", new Vector3(31.5f, 0.17f, 1.5f), new Vector3(1.0f, 0.04f, 48f), mats.HazardStripes);

            // 4 Floodlight Pylons (emissive unlit heads — zero expensive realtime lights for mobile 60 FPS)
            Vector3[] pylonCoords =
            {
                new Vector3(-30f, 0f, -20f),
                new Vector3(30f, 0f, -20f),
                new Vector3(-30f, 0f, 22f),
                new Vector3(30f, 0f, 22f)
            };
            for (int i = 0; i < pylonCoords.Length; i++)
            {
                CreateChildBox(sector, $"Pad_FloodPylon_{i + 1}", pylonCoords[i] + new Vector3(0f, 4.5f, 0f), new Vector3(0.7f, 9f, 0.7f), mats.SteelTitanium);
                var bulb = CreateChildBox(sector, $"Pad_FloodHead_{i + 1}", pylonCoords[i] + new Vector3(0f, 9.2f, 0f), new Vector3(1.8f, 0.5f, 1.2f), mats.AnchorCyan);
                if (bulb.TryGetComponent(out Collider bc)) bc.enabled = false;
            }

            // 270-degree defensive barricade ring for the 45-second Extraction Hold
            CreateChildBox(sector, "Pad_Cover_SW", new Vector3(-14f, 0.75f, -15f), new Vector3(6f, 1.5f, 1.0f), mats.GripPanel);
            CreateChildBox(sector, "Pad_Cover_SE", new Vector3(14f, 0.75f, -15f), new Vector3(6f, 1.5f, 1.0f), mats.GripPanel);
            CreateChildBox(sector, "Pad_Cover_W", new Vector3(-22f, 0.75f, -2f), new Vector3(1.0f, 1.5f, 7f), mats.GripPanel);
            CreateChildBox(sector, "Pad_Cover_E", new Vector3(22f, 0.75f, -2f), new Vector3(1.0f, 1.5f, 7f), mats.GripPanel);
            CreateChildBox(sector, "Pad_Cover_Front", new Vector3(0f, 0.7f, -18f), new Vector3(5.5f, 1.4f, 1.0f), mats.SteelGraphite);

            // Flanking mini sniper perches for hold defense
            CreateChildBox(sector, "Pad_Perch_W", new Vector3(-42f, 4.2f, -11.5f), new Vector3(8f, 0.4f, 8f), mats.Grating);
            CreateChildRamp(sector, "Pad_PerchRamp_W", new Vector3(-42f, 0f, -24f), new Vector3(-42f, 4.2f, -15.5f), 3.4f, mats.Grating);
            CreateChildBox(sector, "Pad_Perch_E", new Vector3(42f, 4.2f, -11.5f), new Vector3(8f, 0.4f, 8f), mats.Grating);
            CreateChildRamp(sector, "Pad_PerchRamp_E", new Vector3(42f, 0f, -24f), new Vector3(42f, 4.2f, -15.5f), 3.4f, mats.Grating);

            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Pad_DestructibleCover_W", new Vector3(-8f, 0f, -12f), new Vector3(2.8f, 1.2f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateDestructibleCover(sector, "Pad_DestructibleCover_E", new Vector3(8f, 0f, -12f), new Vector3(2.8f, 1.2f, 0.8f), mats.DestructibleCover));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Pad_HazardBarrel_W", new Vector3(-25f, 0f, -10f), mats.HazardBarrel));
            output.Level2DestructibleProps.Add(CreateHazardBarrel(sector, "Pad_HazardBarrel_E", new Vector3(25f, 0f, -10f), mats.HazardBarrel));

            // Procedural Resistance Transport Ship (world Z = 206, local Z = +8.5)
            output.Level2ResistanceTransportShip = BuildResistanceTransportShip(sector, new Vector3(0f, 0f, 8.5f), mats);

            // Extraction Boarding Interactable moved to Ship Boarding Ramp (world Z = 192.5, local Z = -5.0)
            var lift = CreateInteractableActor(
                sector,
                "L2_Obj_ExtractionLift",
                new Vector3(0f, 0.16f, -5.0f),
                Level2InteractableKind.ExtractionLift,
                "[F] BOARD RESISTANCE TRANSPORT",
                startInteractable: false,
                mats);
            output.Level2ExtractionLift = lift;

            // Extraction Hold wave ambush spawns around the exterior perimeter
            output.StoryAmbushPositions.Add(sector.TransformPoint(new Vector3(-34f, 0.5f, -16f)));
            output.StoryAmbushPositions.Add(sector.TransformPoint(new Vector3(34f, 0.5f, -16f)));
            output.StoryAmbushPositions.Add(sector.TransformPoint(new Vector3(-34f, 0.5f, 10f)));
            output.StoryAmbushPositions.Add(sector.TransformPoint(new Vector3(34f, 0.5f, 10f)));
        }

        private static GameObject BuildResistanceTransportShip(Transform parent, Vector3 localPos, DockMaterials mats)
        {
            var ship = new GameObject("L2_ResistanceTransportShip");
            ship.transform.SetParent(parent, false);
            ship.transform.localPosition = localPos;
            ship.transform.localRotation = Quaternion.identity;

            // Landing gear struts planted at Y = 0
            CreateChildBox(ship.transform, "Ship_Gear_FL", new Vector3(-3.8f, 0.7f, -4.5f), new Vector3(0.9f, 1.4f, 1.4f), mats.SteelGraphite);
            CreateChildBox(ship.transform, "Ship_Gear_FR", new Vector3(3.8f, 0.7f, -4.5f), new Vector3(0.9f, 1.4f, 1.4f), mats.SteelGraphite);
            CreateChildBox(ship.transform, "Ship_Gear_RL", new Vector3(-4.4f, 0.7f, 4.8f), new Vector3(1.1f, 1.4f, 1.6f), mats.SteelGraphite);
            CreateChildBox(ship.transform, "Ship_Gear_RR", new Vector3(4.4f, 0.7f, 4.8f), new Vector3(1.1f, 1.4f, 1.6f), mats.SteelGraphite);

            // Armored fuselage hull + dorsal spine + nose section
            CreateChildBox(ship.transform, "Ship_Fuselage", new Vector3(0f, 3.1f, 0.5f), new Vector3(7.4f, 3.4f, 15.0f), mats.ShipHull);
            CreateChildBox(ship.transform, "Ship_DorsalSpine", new Vector3(0f, 5.15f, 1.8f), new Vector3(2.8f, 0.9f, 10.5f), mats.ShipTrim);
            CreateChildBox(ship.transform, "Ship_NoseSection", new Vector3(0f, 2.75f, 9.5f), new Vector3(5.2f, 2.5f, 4.4f), mats.ShipHull);
            CreateChildBox(ship.transform, "Ship_CockpitCanopy", new Vector3(0f, 4.05f, 9.0f), new Vector3(4.2f, 1.1f, 3.0f), mats.CockpitGlass);

            // Swept main wings + wingtip stabilizers
            var wingL = CreateChildBox(ship.transform, "Ship_Wing_L", new Vector3(-9.2f, 3.6f, 0.8f), new Vector3(11.5f, 0.65f, 4.6f), mats.ShipHull);
            wingL.transform.localRotation = Quaternion.Euler(0f, -14f, -4f);
            var wingR = CreateChildBox(ship.transform, "Ship_Wing_R", new Vector3(9.2f, 3.6f, 0.8f), new Vector3(11.5f, 0.65f, 4.6f), mats.ShipHull);
            wingR.transform.localRotation = Quaternion.Euler(0f, 14f, 4f);
            CreateChildBox(ship.transform, "Ship_WingTip_L", new Vector3(-14.6f, 4.0f, 1.8f), new Vector3(0.5f, 2.4f, 3.2f), mats.ShipTrim);
            CreateChildBox(ship.transform, "Ship_WingTip_R", new Vector3(14.6f, 4.0f, 1.8f), new Vector3(0.5f, 2.4f, 3.2f), mats.ShipTrim);

            // Twin VTOL thruster nacelles + glowing exhaust rings
            CreateChildBox(ship.transform, "Ship_Nacelle_L", new Vector3(-6.2f, 3.4f, 3.8f), new Vector3(2.4f, 2.0f, 5.2f), mats.SteelGraphite);
            CreateChildBox(ship.transform, "Ship_Nacelle_R", new Vector3(6.2f, 3.4f, 3.8f), new Vector3(2.4f, 2.0f, 5.2f), mats.SteelGraphite);
            CreateChildBox(ship.transform, "Ship_ThrusterGlow_L", new Vector3(-6.2f, 2.35f, 3.8f), new Vector3(1.8f, 0.25f, 1.8f), mats.AnchorCyan);
            CreateChildBox(ship.transform, "Ship_ThrusterGlow_R", new Vector3(6.2f, 2.35f, 3.8f), new Vector3(1.8f, 0.25f, 1.8f), mats.AnchorCyan);

            // Tail V-fin stabilizers
            var tailL = CreateChildBox(ship.transform, "Ship_TailFin_L", new Vector3(-2.6f, 6.2f, -6.2f), new Vector3(0.55f, 4.0f, 3.4f), mats.ShipTrim);
            tailL.transform.localRotation = Quaternion.Euler(-12f, 0f, 18f);
            var tailR = CreateChildBox(ship.transform, "Ship_TailFin_R", new Vector3(2.6f, 6.2f, -6.2f), new Vector3(0.55f, 4.0f, 3.4f), mats.ShipTrim);
            tailR.transform.localRotation = Quaternion.Euler(-12f, 0f, -18f);

            // Lowered boarding ramp extending South toward local Z = -12.0 (world Z = 194)
            CreateChildRamp(ship.transform, "Ship_BoardingRamp", new Vector3(0f, 0.12f, -12.0f), new Vector3(0f, 1.55f, -6.8f), 4.6f, mats.Grating);
            CreateChildBox(ship.transform, "Ship_RampLight_L", new Vector3(-2.4f, 0.45f, -11.5f), new Vector3(0.35f, 0.5f, 0.35f), mats.LiftEmerald);
            CreateChildBox(ship.transform, "Ship_RampLight_R", new Vector3(2.4f, 0.45f, -11.5f), new Vector3(0.35f, 0.5f, 0.35f), mats.LiftEmerald);

            // Navigation beacon lights (emissive unlit spheres)
            CreateBeaconSphere(ship.transform, "Ship_Beacon_PortRed", new Vector3(-14.6f, 5.4f, 1.8f), 0.55f, mats.BeaconRed);
            CreateBeaconSphere(ship.transform, "Ship_Beacon_StarboardGreen", new Vector3(14.6f, 5.4f, 1.8f), 0.55f, mats.LiftEmerald);
            CreateBeaconSphere(ship.transform, "Ship_Beacon_DorsalAmber", new Vector3(0f, 5.95f, 1.8f), 0.5f, mats.AmberAccent);

            return ship;
        }

        private static void BuildTraversalNetwork(Transform parent, DockMaterials mats)
        {
            var traversal = new GameObject("L2_TraversalNetwork").transform;
            traversal.SetParent(parent, false);
            traversal.localPosition = Vector3.zero;
            traversal.localRotation = Quaternion.identity;

            // Act 1 Ziplines connecting sectors <-> Central Overpass
            CreateZipline(traversal, "L2_Zip_PierToRelay", new Vector3(-60f, 3.2f, -42f), new Vector3(-56f, 4.6f, -4f), mats.ZiplineCable, mats.AnchorCyan);
            CreateZipline(traversal, "L2_Zip_RelayToHub", new Vector3(-39f, 4.8f, 8f), new Vector3(-12f, 4.8f, 4f), mats.ZiplineCable, mats.AnchorCyan);
            CreateZipline(traversal, "L2_Zip_HubToCargo", new Vector3(12f, 4.8f, -4f), new Vector3(44f, 4.8f, -4f), mats.ZiplineCable, mats.AnchorCyan);
            CreateZipline(traversal, "L2_Zip_HubToBlockhouse", new Vector3(0f, 8.9f, -7f), new Vector3(4f, 9.6f, 31f), mats.ZiplineCable, mats.AnchorCyan);

            // Cross-sector Act 1 -> Act 2 + Concourse flank Ziplines
            CreateZipline(traversal, "L2_Zip_ConcourseBulkheadToWest", new Vector3(-12f, 4.5f, 78f), new Vector3(-55f, 6.8f, 102f), mats.ZiplineCable, mats.AnchorCyan);
            CreateZipline(traversal, "L2_Zip_ConcourseBulkheadToEast", new Vector3(12f, 4.5f, 78f), new Vector3(55f, 6.8f, 102f), mats.ZiplineCable, mats.AnchorCyan);

            // Jump Pads (Act 1 + Act 2 + Exterior Pad)
            CreateJumpPad(traversal, "L2_JumpPad_HubSW", new Vector3(-14f, 0.1f, -14f), new Vector3(5f, 15.5f, 5f), mats.JumpPadCyan);
            CreateJumpPad(traversal, "L2_JumpPad_HubNE", new Vector3(14f, 0.1f, 14f), new Vector3(-5f, 15.5f, -5f), mats.JumpPadCyan);
            CreateJumpPad(traversal, "L2_JumpPad_Substation", new Vector3(10f, 0.1f, -29f), new Vector3(0f, 16.0f, -6f), mats.JumpPadCyan);
            CreateJumpPad(traversal, "L2_JumpPad_Blockhouse", new Vector3(-14f, 0.1f, 36f), new Vector3(4f, 18.0f, 4f), mats.JumpPadCyan);
            CreateJumpPad(traversal, "L2_JumpPad_CargoCrane", new Vector3(58f, 0.1f, -18f), new Vector3(0f, 19.5f, 6f), mats.JumpPadCyan);
            CreateJumpPad(traversal, "L2_JumpPad_ConcourseW", new Vector3(-42f, 0.1f, 108f), new Vector3(3f, 17.5f, 3f), mats.JumpPadCyan);
            CreateJumpPad(traversal, "L2_JumpPad_ConcourseE", new Vector3(42f, 0.1f, 108f), new Vector3(-3f, 17.5f, 3f), mats.JumpPadCyan);
            CreateJumpPad(traversal, "L2_JumpPad_PadCenter", new Vector3(0f, 0.18f, 174f), new Vector3(0f, 13.5f, 9f), mats.JumpPadCyan);

            // Grapple Anchors across Act 1, Act 2 Concourse, and Exterior Landing Pad
            Vector3[] anchors =
            {
                new Vector3(0f, 10.2f, -9f),
                new Vector3(-12f, 6.2f, 0f),
                new Vector3(12f, 6.2f, 0f),
                new Vector3(-56f, 6.0f, 10f),
                new Vector3(-40f, 6.2f, 2f),
                new Vector3(10f, 7.0f, -55f),
                new Vector3(-10f, 7.0f, -55f),
                new Vector3(-14f, 10.8f, 44f),
                new Vector3(4f, 11.2f, 31f),
                new Vector3(58f, 12.6f, -4f),
                // Act 2 Command Concourse
                new Vector3(-36f, 11.5f, 128f),
                new Vector3(36f, 11.5f, 128f),
                new Vector3(0f, 8.2f, 117.5f),
                new Vector3(-30f, 11.0f, 152f),
                new Vector3(30f, 11.0f, 152f),
                // Exterior Landing Pad
                new Vector3(-42f, 6.2f, 186f),
                new Vector3(42f, 6.2f, 186f)
            };
            for (int i = 0; i < anchors.Length; i++)
            {
                var anchorGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                anchorGo.name = $"L2_GrappleAnchor_{i + 1}";
                anchorGo.transform.SetParent(traversal, false);
                anchorGo.transform.localPosition = anchors[i];
                anchorGo.transform.localRotation = Quaternion.identity;
                anchorGo.transform.localScale = Vector3.one * 0.7f;
                if (anchorGo.TryGetComponent(out Renderer r)) r.sharedMaterial = mats.AnchorCyan;
                if (anchorGo.TryGetComponent(out SphereCollider sc)) sc.isTrigger = true;
                anchorGo.AddComponent<ArenaGrappleAnchor>();
                TrySpawnPrefab(anchorGo.transform, "Environment/trv_tether_anchor", "TetherMesh", Vector3.zero, Quaternion.identity);
            }
        }

        private static void PopulateDockSpawnsAndPatrols(ArenaLevelBuilder.BuildOutput output)
        {
            // Act 1 patrols & ambushes
            output.PatrolWaypoints.Add(new Vector3(-56f, 0.5f, 4f));
            output.PatrolWaypoints.Add(new Vector3(-24f, 0.5f, -18f));
            output.PatrolWaypoints.Add(new Vector3(10f, 0.5f, -34f));
            output.PatrolWaypoints.Add(new Vector3(38f, 0.5f, -16f));
            output.PatrolWaypoints.Add(new Vector3(54f, 0.5f, 8f));
            output.PatrolWaypoints.Add(new Vector3(12f, 0.5f, 26f));
            output.PatrolWaypoints.Add(new Vector3(0f, 4.9f, 0f));

            output.StoryAmbushPositions.Add(new Vector3(-42f, 0.5f, -14f));
            output.StoryAmbushPositions.Add(new Vector3(-4f, 0.5f, -26f));
            output.StoryAmbushPositions.Add(new Vector3(28f, 0.5f, -6f));
            output.StoryAmbushPositions.Add(new Vector3(-6f, 0.5f, 22f));

            // Act 2 Command Concourse patrols
            output.PatrolWaypoints.Add(new Vector3(-24f, 0.5f, 92f));
            output.PatrolWaypoints.Add(new Vector3(24f, 0.5f, 92f));
            output.PatrolWaypoints.Add(new Vector3(-36f, 0.5f, 128f));
            output.PatrolWaypoints.Add(new Vector3(36f, 0.5f, 128f));
            output.PatrolWaypoints.Add(new Vector3(0f, 6.6f, 117.5f));
            output.PatrolWaypoints.Add(new Vector3(0f, 0.5f, 152f));

            // Exterior Landing Pad patrols
            output.PatrolWaypoints.Add(new Vector3(-24f, 0.5f, 182f));
            output.PatrolWaypoints.Add(new Vector3(24f, 0.5f, 182f));
            output.PatrolWaypoints.Add(new Vector3(0f, 0.5f, 190f));
        }

        private static ArenaDoor CreateOperableDoor(
            Transform parent,
            string doorName,
            Vector3 localFloorCenter,
            float doorWidth,
            float doorHeight,
            bool alignAlongX,
            DockMaterials mats,
            bool autoOpen,
            bool sealedInitially,
            float autoDetectRadius = 4.2f)
        {
            var doorRoot = new GameObject(doorName);
            doorRoot.transform.SetParent(parent, false);
            doorRoot.transform.localPosition = localFloorCenter;
            doorRoot.transform.localRotation = alignAlongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);

            float leafWidth = doorWidth * 0.5f;
            float leafThickness = doorWidth > 8f ? 0.55f : 0.28f;

            GameObject leftLeaf = CreateChildBox(
                doorRoot.transform,
                "LeftLeaf",
                new Vector3(-leafWidth * 0.5f, doorHeight * 0.5f, 0f),
                new Vector3(leafWidth, doorHeight, leafThickness),
                mats.SteelTitanium);

            GameObject rightLeaf = CreateChildBox(
                doorRoot.transform,
                "RightLeaf",
                new Vector3(leafWidth * 0.5f, doorHeight * 0.5f, 0f),
                new Vector3(leafWidth, doorHeight, leafThickness),
                mats.SteelTitanium);

            GameObject statusStrip = CreateChildBox(
                doorRoot.transform,
                "StatusStrip",
                new Vector3(0f, doorHeight + 0.18f, 0f),
                new Vector3(Mathf.Min(doorWidth * 0.6f, 4.0f), 0.22f, leafThickness + 0.14f),
                mats.AmberAccent);
            if (statusStrip.TryGetComponent(out Collider stripCol))
            {
                stripCol.enabled = false;
            }

            ArenaDoor door = doorRoot.AddComponent<ArenaDoor>();
            door.Initialize(
                leftLeaf.transform,
                rightLeaf.transform,
                statusStrip.GetComponent<Renderer>(),
                slideDistance: Mathf.Max(1.4f, leafWidth - 0.15f),
                autoDetectRadius: autoDetectRadius);
            door.AutoOpen = autoOpen;
            if (sealedInitially)
            {
                door.CloseAndSeal();
            }
            return door;
        }

        private static Level2DestructiblePropActor CreateDestructibleCover(Transform parent, string name, Vector3 localFloorPos, Vector3 size, Material mat)
        {
            var go = CreateChildBox(parent, name, localFloorPos + new Vector3(0f, size.y * 0.5f, 0f), size, mat);
            var actor = go.AddComponent<Level2DestructiblePropActor>();
            actor.Initialize(initialHealth: 85f, explosive: false);
            return actor;
        }

        private static Level2DestructiblePropActor CreateHazardBarrel(Transform parent, string name, Vector3 localFloorPos, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localFloorPos + new Vector3(0f, 0.7f, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(0.9f, 0.7f, 0.9f);
            if (go.TryGetComponent(out Renderer r) && mat != null)
            {
                r.sharedMaterial = mat;
            }
            var actor = go.AddComponent<Level2DestructiblePropActor>();
            actor.Initialize(initialHealth: 35f, explosive: true, radius: 6.0f, damage: 85f);
            return actor;
        }

        private static Level2DestructibleCoreActor CreatePowerCoreActor(Transform parent, string name, Vector3 localPos, int index, DockMaterials mats)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.identity;

            CreateChildBox(root.transform, "PowerCoreBase", new Vector3(0f, 0.35f, 0f), new Vector3(2.2f, 0.7f, 2.2f), mats.SteelGraphite);
            CreateChildBox(root.transform, "PowerCoreCap", new Vector3(0f, 2.6f, 0f), new Vector3(2.0f, 0.5f, 2.0f), mats.SteelTitanium);
            CreateChildBox(root.transform, "PowerCoreEnergyCell", new Vector3(0f, 1.45f, 0f), new Vector3(1.1f, 1.8f, 1.1f), mats.AmberAccent);

            var actor = root.AddComponent<Level2DestructibleCoreActor>();
            actor.Initialize(index);
            return actor;
        }

        private static Level2InteractableObjectiveActor CreateInteractableActor(
            Transform parent,
            string name,
            Vector3 localPos,
            Level2InteractableKind kind,
            string label,
            bool startInteractable,
            DockMaterials mats)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.identity;

            CreateChildBox(root.transform, "ConsolePedestal", new Vector3(0f, 0.65f, 0f), new Vector3(1.5f, 1.3f, 1.0f), mats.SteelGraphite);
            CreateBeaconSphere(root.transform, "ObjectiveStatusBeacon", new Vector3(0f, 1.95f, 0f), 0.55f, mats.AnchorCyan);

            var actor = root.AddComponent<Level2InteractableObjectiveActor>();
            actor.Initialize(kind, label, 4.8f, startInteractable);
            return actor;
        }

        private static void CreateBeaconSphere(Transform parent, string name, Vector3 localPos, float diameter, Material mat)
        {
            var beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beacon.name = name;
            beacon.transform.SetParent(parent, false);
            beacon.transform.localPosition = localPos;
            beacon.transform.localRotation = Quaternion.identity;
            beacon.transform.localScale = Vector3.one * diameter;
            if (beacon.TryGetComponent(out Collider c)) c.enabled = false;
            if (beacon.TryGetComponent(out Renderer r) && mat != null) r.sharedMaterial = mat;
        }

        private static Level2ResupplyTerminalActor CreateResupplyTerminal(
            Transform parent,
            string name,
            Vector3 localPos,
            Level2ObjectiveId objectiveId,
            DockMaterials mats)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.identity;

            CreateChildBox(root.transform, "TerminalBody", new Vector3(0f, 1.0f, 0f), new Vector3(1.8f, 2.0f, 0.9f), mats.SteelTitanium);
            CreateChildBox(root.transform, "TerminalStatusLight", new Vector3(0f, 2.25f, 0f), new Vector3(1.4f, 0.25f, 0.35f), mats.AmberAccent);

            var actor = root.AddComponent<Level2ResupplyTerminalActor>();
            actor.Initialize(objectiveId);
            return actor;
        }

        private static void SpawnSentryTurret(Transform parent, string name, Vector3 localPos, float health)
        {
            GameObject turretGo;
            GameObject prefab = Resources.Load<GameObject>("Enemies/enm_sentry_turret");
            if (prefab != null)
            {
                turretGo = Object.Instantiate(prefab, parent);
                turretGo.name = name;
                turretGo.transform.localPosition = localPos;
                turretGo.transform.localRotation = Quaternion.identity;
            }
            else
            {
                turretGo = new GameObject(name);
                turretGo.transform.SetParent(parent, false);
                turretGo.transform.localPosition = localPos;
                turretGo.transform.localRotation = Quaternion.identity;
                CreateChildBox(turretGo.transform, "TurretFallbackBody", new Vector3(0f, 0.7f, 0f), new Vector3(1.0f, 1.4f, 1.0f), CreateUnlitMat("TurretFallback", new Color(0.28f, 0.30f, 0.34f)));
            }

            var actor = turretGo.GetComponent<Level1SentryTurretActor>() ?? turretGo.AddComponent<Level1SentryTurretActor>();
            actor.Initialize(health);
        }

        private static bool TrySpawnPrefab(Transform parent, string resourcePath, string name, Vector3 localPos, Quaternion localRot)
        {
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                return false;
            }

            GameObject go = Object.Instantiate(prefab, parent);
            go.name = name;
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            return true;
        }

        private static GameObject CreateChildBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = scale;
            if (go.TryGetComponent(out Renderer r) && mat != null)
            {
                r.sharedMaterial = mat;
            }
            return go;
        }

        private static void CreateChildRamp(Transform parent, string name, Vector3 localStart, Vector3 localEnd, float width, Material mat)
        {
            Vector3 dir = localEnd - localStart;
            float len = dir.magnitude;
            if (len < 0.01f)
            {
                return;
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (localStart + localEnd) * 0.5f - new Vector3(0f, 0.15f, 0f);
            go.transform.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            go.transform.localScale = new Vector3(width, 0.3f, len);
            if (go.TryGetComponent(out Renderer r) && mat != null)
            {
                r.sharedMaterial = mat;
            }
        }

        private static void CreateZipline(Transform parent, string name, Vector3 localStart, Vector3 localEnd, Material cableMat, Material pylonMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            Vector3 mid = (localStart + localEnd) * 0.5f;
            float dist = Vector3.Distance(localStart, localEnd);

            var cable = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cable.name = name + "_Cable";
            cable.transform.SetParent(root.transform, false);
            cable.transform.localPosition = mid;
            cable.transform.localRotation = Quaternion.LookRotation((localEnd - localStart).normalized, Vector3.up);
            cable.transform.localScale = new Vector3(0.08f, 0.08f, dist);
            if (cable.TryGetComponent(out Renderer cr)) cr.sharedMaterial = cableMat;
            if (cable.TryGetComponent(out Collider cc)) cc.isTrigger = true;

            var pylonA = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pylonA.name = name + "_PylonA";
            pylonA.transform.SetParent(root.transform, false);
            pylonA.transform.localPosition = localStart - new Vector3(0f, 0.8f, 0f);
            pylonA.transform.localRotation = Quaternion.identity;
            pylonA.transform.localScale = new Vector3(0.35f, 0.8f, 0.35f);
            if (pylonA.TryGetComponent(out Renderer ra)) ra.sharedMaterial = pylonMat;

            var pylonB = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pylonB.name = name + "_PylonB";
            pylonB.transform.SetParent(root.transform, false);
            pylonB.transform.localPosition = localEnd - new Vector3(0f, 0.8f, 0f);
            pylonB.transform.localRotation = Quaternion.identity;
            pylonB.transform.localScale = new Vector3(0.35f, 0.8f, 0.35f);
            if (pylonB.TryGetComponent(out Renderer rb)) rb.sharedMaterial = pylonMat;

            var zip = root.AddComponent<ArenaZipline>();
            zip.Initialize(parent.TransformPoint(localStart), parent.TransformPoint(localEnd));
        }

        private static void CreateJumpPad(Transform parent, string name, Vector3 pos, Vector3 launchVelocity, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(2.8f, 0.14f, 2.8f);
            if (go.TryGetComponent(out Renderer r)) r.sharedMaterial = mat;
            if (go.TryGetComponent(out Collider c)) c.isTrigger = true;
            TrySpawnPrefab(go.transform, "Props/prop_jump_pad", "JumpPadMesh", Vector3.zero, Quaternion.identity);

            var pad = go.AddComponent<ArenaJumpPad>();
            pad.Initialize(launchVelocity);
        }

        private static DockMaterials LoadDockMaterials()
        {
            return new DockMaterials
            {
                FloorWorn = LoadEnvMat("M_tex_concrete_floor_worn", new Color(0.22f, 0.24f, 0.28f)),
                FloorClean = LoadEnvMat("M_tex_concrete_floor_clean", new Color(0.28f, 0.31f, 0.36f)),
                ConcreteWall = LoadEnvMat("M_tex_concrete_wall", new Color(0.30f, 0.33f, 0.38f)),
                Grating = LoadEnvMat("M_tex_grating", new Color(0.26f, 0.28f, 0.32f)),
                SteelGraphite = LoadEnvMat("M_tex_steel_graphite", new Color(0.20f, 0.23f, 0.27f)),
                SteelTitanium = LoadEnvMat("M_tex_steel_titanium", new Color(0.45f, 0.49f, 0.55f)),
                HazardStripes = LoadEnvMat("M_tex_hazard_stripes", new Color(0.92f, 0.65f, 0.12f)),
                RubberFloor = LoadEnvMat("M_tex_rubber_floor", new Color(0.16f, 0.18f, 0.21f)),
                GripPanel = LoadEnvMat("M_tex_grip_panel", new Color(0.24f, 0.27f, 0.32f)),
                ZiplineCable = CreateUnlitMat("L2_ZiplineCable", new Color(0.22f, 0.90f, 1.0f)),
                AnchorCyan = CreateUnlitMat("L2_AnchorCyan", new Color(0.18f, 0.86f, 1.0f)),
                JumpPadCyan = CreateUnlitMat("L2_JumpPadCyan", new Color(0.18f, 0.96f, 0.82f)),
                LiftEmerald = CreateUnlitMat("L2_LiftEmerald", new Color(0.14f, 0.78f, 0.46f)),
                AmberAccent = CreateUnlitMat("L2_AmberAccent", new Color(1.0f, 0.56f, 0.14f)),
                BeaconRed = CreateUnlitMat("L2_BeaconRed", new Color(1.0f, 0.20f, 0.16f)),
                ShipHull = LoadEnvMat("M_tex_steel_graphite", new Color(0.25f, 0.30f, 0.34f)),
                ShipTrim = LoadEnvMat("M_tex_steel_titanium", new Color(0.58f, 0.62f, 0.66f)),
                CockpitGlass = CreateUnlitMat("L2_CockpitGlass", new Color(0.14f, 0.42f, 0.58f)),
                DestructibleCover = LoadEnvMat("M_tex_grip_panel", new Color(0.42f, 0.36f, 0.24f)),
                HazardBarrel = CreateUnlitMat("L2_HazardBarrel", new Color(0.92f, 0.24f, 0.14f))
            };
        }

        private static Material LoadEnvMat(string name, Color fallback)
        {
            Material mat = Resources.Load<Material>("Environment/" + name);
            if (mat != null)
            {
                return mat;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var created = new Material(shader) { name = name + "_Fallback" };
            created.color = fallback;
            if (created.HasProperty(TacticalShaderIds.BaseColor))
            {
                created.SetColor(TacticalShaderIds.BaseColor, fallback);
            }
            return created;
        }

        private static Material CreateUnlitMat(string name, Color color)
        {
            var mat = new Material(TacticalShaderIds.FindUrpUnlitShader()) { name = name };
            mat.color = color;
            if (mat.HasProperty(TacticalShaderIds.BaseColor))
            {
                mat.SetColor(TacticalShaderIds.BaseColor, color);
            }
            return mat;
        }

        private static void SetupNightDockLighting(bool isIronSpire = false)
        {
            Light dirLight = Object.FindFirstObjectByType<Light>();
            if (dirLight == null)
            {
                var go = new GameObject("Directional Light");
                dirLight = go.AddComponent<Light>();
                dirLight.type = LightType.Directional;
            }

            if (isIronSpire)
            {
                dirLight.color = new Color(0.95f, 0.80f, 0.65f);
                dirLight.intensity = 1.2f;
                dirLight.transform.rotation = Quaternion.Euler(38f, -45f, 0f);
                RenderSettings.fog = true;
                RenderSettings.fogColor = new Color(0.16f, 0.13f, 0.12f);
                RenderSettings.fogDensity = 0.006f;
                RenderSettings.ambientLight = new Color(0.24f, 0.22f, 0.22f);
            }
            else
            {
                // Rain/night Orbital Transit Dock cool moonlight preset
                dirLight.color = new Color(0.62f, 0.78f, 1.0f);
                dirLight.intensity = 1.05f;
                dirLight.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
                RenderSettings.fog = true;
                RenderSettings.fogColor = new Color(0.06f, 0.10f, 0.16f);
                RenderSettings.fogDensity = 0.0055f;
                RenderSettings.ambientLight = new Color(0.18f, 0.24f, 0.34f);
            }
        }
    }
}
