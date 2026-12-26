using System.Collections.Generic;
using FPS.Core.Story;
using UnityEngine;
using VanguardBreach.View.Art;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Procedural 260m x 200m builder for Story Level 3 ("Iron Spire: Hard Landing").
    /// Arid late-afternoon dust-storm / rusted canyon industrial biome spanning 5 distinct
    /// narrow-to-wide narrative zones strictly within X in [-130, 130], Z in [-100, 100]:
    ///   1. CrashSite          (X: -124..-76, Z: -36..36)
    ///   2. TheNarrows         (X:  -76..-20, Z: -55..55)
    ///   3. CollapsedViaduct   (X:  -20.. 36, Z: -75..75)
    ///   4. SubstationBastion  (X:   36..106, Z: -76..76)
    ///   5. ConvoyGate         (X:  106..126, Z: -24..24)
    ///
    /// Follows AGENT_PITFALLS.md #9: all child geometry explicitly sets localPosition and localRotation.
    /// Shared Resources/Environment/M_tex_* materials are instanced before tinting so disk assets
    /// are never mutated.
    /// </summary>
    public static class Level3WorldBuilder
    {
        public const float HalfWidthX = 130f;
        public const float HalfDepthZ = 100f;
        public const float WallHeight = 16f;

        private sealed class CanyonMaterials
        {
            public Material CanyonFloor;
            public Material SandstoneWall;
            public Material WornConcrete;
            public Material Grating;
            public Material OxidizedSteel;
            public Material BrushedTitanium;
            public Material HazardStripes;
            public Material GripPanel;
            public Material RubberPad;
            public Material HoloCyan;
            public Material HoloTeal;
            public Material EmberAmber;
            public Material WarningRed;
            public Material EmeraldOpen;
            public Material ScorchedHull;
        }

        public static ArenaLevelBuilder.BuildOutput BuildIronSpireBasin()
        {
            var output = new ArenaLevelBuilder.BuildOutput();
            var root = new GameObject("L3_IronSpire_Basin").transform;

            SetupAridCanyonLighting();
            CanyonMaterials mats = CreateCanyonMaterials();

            // 1. Basin Containment Shell (260m x 200m, strictly inside [-130, 130] x [-100, 100])
            CreateChildBox(root, "L3_Floor", new Vector3(0f, -0.15f, 0f), new Vector3(HalfWidthX * 2f, 0.3f, HalfDepthZ * 2f), mats.CanyonFloor);
            CreateChildBox(root, "L3_Wall_West", new Vector3(-HalfWidthX + 0.5f, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, HalfDepthZ * 2f), mats.SandstoneWall);
            CreateChildBox(root, "L3_Wall_East", new Vector3(HalfWidthX - 0.5f, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, HalfDepthZ * 2f), mats.SandstoneWall);
            CreateChildBox(root, "L3_Wall_South", new Vector3(0f, WallHeight * 0.5f, -HalfDepthZ + 0.5f), new Vector3(HalfWidthX * 2f, WallHeight, 1f), mats.SandstoneWall);
            CreateChildBox(root, "L3_Wall_North", new Vector3(0f, WallHeight * 0.5f, HalfDepthZ - 0.5f), new Vector3(HalfWidthX * 2f, WallHeight, 1f), mats.SandstoneWall);

            // Outer sandstone cliff buttresses framing the canyon rim (kept inside [-129, 129] x [-99, 99])
            CreateChildBox(root, "L3_CanyonMesa_NW", new Vector3(-92f, 7f, 82f), new Vector3(44f, 14f, 20f), mats.SandstoneWall);
            CreateChildBox(root, "L3_CanyonMesa_SW", new Vector3(-92f, 7f, -82f), new Vector3(44f, 14f, 20f), mats.SandstoneWall);
            CreateChildBox(root, "L3_SpireSilhouette_NE", new Vector3(114f, 14f, 66f), new Vector3(16f, 28f, 16f), mats.OxidizedSteel);
            CreateChildBox(root, "L3_SpireSilhouette_SE", new Vector3(114f, 12f, -66f), new Vector3(16f, 24f, 16f), mats.OxidizedSteel);

            // 2. Five Narrative Zones (West -> East progression)
            Transform crashSite = BuildCrashSiteZone(root, mats, output);
            Transform theNarrows = BuildTheNarrowsZone(root, mats, output);
            Transform viaduct = BuildCollapsedViaductZone(root, mats, output);
            Transform bastion = BuildSubstationBastionZone(root, mats, output);
            Transform convoyGate = BuildConvoyGateZone(root, mats, output);

            output.Level3ZoneRoots.Add(crashSite.gameObject);
            output.Level3ZoneRoots.Add(theNarrows.gameObject);
            output.Level3ZoneRoots.Add(viaduct.gameObject);
            output.Level3ZoneRoots.Add(bastion.gameObject);
            output.Level3ZoneRoots.Add(convoyGate.gameObject);

            // 3. Patrols & Ambush Spawns across the 5 zones
            PopulateBasinPatrols(output);

            return output;
        }

        private static Transform BuildCrashSiteZone(Transform parent, CanyonMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var zone = new GameObject("CrashSite").transform;
            zone.SetParent(parent, false);
            zone.localPosition = new Vector3(-100f, 0f, 0f);
            zone.localRotation = Quaternion.identity;

            // Scorched impact crater rim walls guiding forward sightline East
            CreateChildBox(zone, "Crater_Berms_N", new Vector3(2f, 2.2f, 28f), new Vector3(38f, 4.4f, 6f), mats.SandstoneWall);
            CreateChildBox(zone, "Crater_Berms_S", new Vector3(2f, 2.2f, -28f), new Vector3(38f, 4.4f, 6f), mats.SandstoneWall);
            CreateChildBox(zone, "Crater_ScorchPad", new Vector3(4f, 0.04f, 0f), new Vector3(34f, 0.08f, 26f), mats.RubberPad);

            // Wrecked Escape Transport Fuselage (narrow 4.5m interior cabin, open East rear ramp)
            var hull = new GameObject("Crash_TransportHull").transform;
            hull.SetParent(zone, false);
            hull.localPosition = new Vector3(-12f, 0f, 0f);
            hull.localRotation = Quaternion.identity;

            CreateChildBox(hull, "Hull_Floor", new Vector3(0f, 0.25f, 0f), new Vector3(16f, 0.5f, 5.2f), mats.WornConcrete);
            CreateChildBox(hull, "Hull_Wall_N", new Vector3(0f, 1.9f, 2.6f), new Vector3(16f, 3.3f, 0.65f), mats.ScorchedHull);
            CreateChildBox(hull, "Hull_Wall_S", new Vector3(0f, 1.9f, -2.6f), new Vector3(16f, 3.3f, 0.65f), mats.ScorchedHull);
            CreateChildBox(hull, "Hull_Bulkhead_W", new Vector3(-8.0f, 1.9f, 0f), new Vector3(0.7f, 3.3f, 5.8f), mats.OxidizedSteel);
            CreateChildBox(hull, "Hull_Roof_Aft", new Vector3(-3.0f, 3.6f, 0f), new Vector3(10.0f, 0.45f, 5.8f), mats.ScorchedHull);
            CreateChildBox(hull, "Hull_Roof_BreachRim", new Vector3(4.5f, 3.5f, 1.8f), new Vector3(4.5f, 0.45f, 2.0f), mats.BrushedTitanium);
            CreateChildBox(hull, "Hull_WingStub_N", new Vector3(-2.5f, 1.6f, 6.2f), new Vector3(5.2f, 0.6f, 7.2f), mats.ScorchedHull);
            CreateChildBox(hull, "Hull_WingStub_S", new Vector3(-2.5f, 1.6f, -6.2f), new Vector3(5.2f, 0.6f, 7.2f), mats.ScorchedHull);
            CreateChildBox(hull, "Hull_EmergencyStrip", new Vector3(2.0f, 3.25f, 0f), new Vector3(8.0f, 0.14f, 0.35f), mats.EmberAmber);
            CreateChildRamp(hull, "Hull_RearRamp", new Vector3(8.0f, 0.45f, 0f), new Vector3(13.2f, 0.05f, 0f), 4.5f, mats.Grating);

            // Crater debris cover ridges leading to The Narrows
            CreateChildBox(zone, "Crater_Cover_1", new Vector3(6f, 0.75f, 6f), new Vector3(1.2f, 1.5f, 5.5f), mats.GripPanel);
            CreateChildBox(zone, "Crater_Cover_2", new Vector3(10f, 0.75f, -7f), new Vector3(1.2f, 1.5f, 5.5f), mats.GripPanel);
            CreateChildBox(zone, "Crater_Cover_3", new Vector3(18f, 0.9f, 2f), new Vector3(2.0f, 1.8f, 6.2f), mats.OxidizedSteel);

            TrySpawnPrefab(zone, "Props/prop_barrier", "Crater_Barrier_N", new Vector3(12f, 0f, 12f), Quaternion.Euler(0f, 90f, 0f));
            TrySpawnPrefab(zone, "Props/prop_barrier", "Crater_Barrier_S", new Vector3(14f, 0f, -12f), Quaternion.Euler(0f, 90f, 0f));
            TrySpawnPrefab(zone, "Props/prop_crate", "Crater_Crate_1", new Vector3(5f, 0f, -10f), Quaternion.identity);
            TrySpawnPrefab(zone, "Props/prop_crate", "Crater_Crate_2", new Vector3(16f, 0f, 10f), Quaternion.Euler(0f, 25f, 0f));
            TrySpawnPrefab(zone, "Props/prop_barrel", "Crater_Barrel_1", new Vector3(8f, 0f, 10f), Quaternion.identity);
            TrySpawnPrefab(zone, "Props/prop_barrel", "Crater_Barrel_2", new Vector3(19f, 0f, -6f), Quaternion.identity);

            // Player spawn safely inside breached fuselage cabin
            output.AlphaSpawns.Add(zone.TransformPoint(new Vector3(-16.5f, 1.0f, 0f)));
            output.AlphaSpawns.Add(zone.TransformPoint(new Vector3(-14.5f, 1.0f, -1.2f)));
            output.AlphaSpawns.Add(zone.TransformPoint(new Vector3(-14.5f, 1.0f, 1.2f)));

            // Initial crater skirmishers
            output.StoryAmbushPositions.Add(zone.TransformPoint(new Vector3(14f, 0.5f, 5f)));
            output.StoryAmbushPositions.Add(zone.TransformPoint(new Vector3(18f, 0.5f, -7f)));
            return zone;
        }

        private static Transform BuildTheNarrowsZone(Transform parent, CanyonMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var zone = new GameObject("TheNarrows").transform;
            zone.SetParent(parent, false);
            zone.localPosition = new Vector3(-48f, 0f, 0f);
            zone.localRotation = Quaternion.identity;

            // Central Canyon Rock Spine dividing North Gorge & South Maintenance Conduit Tunnel
            CreateChildBox(zone, "Narrows_CenterMesa", new Vector3(0f, 6.0f, 0f), new Vector3(44f, 12f, 32f), mats.SandstoneWall);
            CreateChildBox(zone, "Narrows_NorthWall", new Vector3(0f, 6.0f, 44f), new Vector3(52f, 12f, 12f), mats.SandstoneWall);
            CreateChildBox(zone, "Narrows_SouthWall", new Vector3(0f, 6.0f, -44f), new Vector3(52f, 12f, 12f), mats.SandstoneWall);

            // --- NORTH ROUTE: Canyon Gorge (tight 6m-wide rocky corridor, local Z = 27) ---
            CreateChildBox(zone, "Gorge_Floor", new Vector3(0f, 0.04f, 27f), new Vector3(56f, 0.08f, 10f), mats.WornConcrete);
            CreateChildBox(zone, "Gorge_SouthLedge", new Vector3(0f, 3.0f, 19.5f), new Vector3(48f, 6f, 7f), mats.SandstoneWall);
            CreateChildBox(zone, "Gorge_NorthLedge", new Vector3(0f, 3.0f, 34.5f), new Vector3(48f, 6f, 7f), mats.SandstoneWall);
            // Choke barricades inside the 6m canyon
            CreateChildBox(zone, "Gorge_Barricade_1", new Vector3(-12f, 0.7f, 25.5f), new Vector3(1.1f, 1.4f, 3.0f), mats.GripPanel);
            CreateChildBox(zone, "Gorge_Barricade_2", new Vector3(6f, 0.7f, 28.5f), new Vector3(1.1f, 1.4f, 3.0f), mats.GripPanel);
            // Overhead catwalk ambush perch (y = 5.2m)
            CreateChildBox(zone, "Gorge_OverheadCatwalk", new Vector3(0f, 5.2f, 27f), new Vector3(12f, 0.4f, 5.2f), mats.Grating);
            CreateChildBox(zone, "Gorge_CatwalkRail_W", new Vector3(-5.8f, 5.9f, 27f), new Vector3(0.3f, 1.0f, 4.8f), mats.HazardStripes);
            CreateChildBox(zone, "Gorge_CatwalkRail_E", new Vector3(5.8f, 5.9f, 27f), new Vector3(0.3f, 1.0f, 4.8f), mats.HazardStripes);
            TrySpawnPrefab(zone, "Environment/env_catwalk_4m", "Gorge_CatwalkProp_W", new Vector3(-8f, 5.1f, 27f), Quaternion.identity);
            TrySpawnPrefab(zone, "Environment/env_catwalk_4m", "Gorge_CatwalkProp_E", new Vector3(8f, 5.1f, 27f), Quaternion.identity);
            TrySpawnPrefab(zone, "Props/prop_barrier", "Gorge_EntryBarrier", new Vector3(-22f, 0f, 27f), Quaternion.Euler(0f, 90f, 0f));

            // --- SOUTH ROUTE: Maintenance Conduit Tunnel (claustrophobic 4.5m-wide covered tunnel, local Z = -27) ---
            CreateChildBox(zone, "Conduit_Floor", new Vector3(0f, 0.05f, -27f), new Vector3(56f, 0.1f, 6.2f), mats.RubberPad);
            CreateChildBox(zone, "Conduit_Wall_N", new Vector3(0f, 2.2f, -24.4f), new Vector3(48f, 4.4f, 0.7f), mats.OxidizedSteel);
            CreateChildBox(zone, "Conduit_Wall_S", new Vector3(0f, 2.2f, -29.6f), new Vector3(48f, 4.4f, 0.7f), mats.OxidizedSteel);
            CreateChildBox(zone, "Conduit_Roof", new Vector3(0f, 4.5f, -27f), new Vector3(48f, 0.5f, 6.2f), mats.OxidizedSteel);
            // Overhead pipe cover strips & vaultable barriers
            CreateChildBox(zone, "Conduit_Pipe_N", new Vector3(0f, 3.6f, -25.1f), new Vector3(44f, 0.5f, 0.5f), mats.EmberAmber);
            CreateChildBox(zone, "Conduit_VaultCover_1", new Vector3(-11f, 0.55f, -27.5f), new Vector3(1.0f, 1.1f, 2.4f), mats.GripPanel);
            CreateChildBox(zone, "Conduit_VaultCover_2", new Vector3(10f, 0.55f, -26.5f), new Vector3(1.0f, 1.1f, 2.4f), mats.GripPanel);
            // Armoury Resupply Terminal recessed inside the maintenance tunnel
            output.Level3ArmouryTerminal = CreateResupplyTerminal(
                zone,
                "L3_ArmouryResupplyTerminal",
                new Vector3(0f, 0f, -25.2f),
                mats);

            // Narrow entry aprons linking Crash Site -> both routes
            CreateChildBox(zone, "Narrows_EntryStrip_N", new Vector3(-24f, 0.04f, 16f), new Vector3(6f, 0.08f, 20f), mats.WornConcrete);
            CreateChildBox(zone, "Narrows_EntryStrip_S", new Vector3(-24f, 0.04f, -16f), new Vector3(6f, 0.08f, 20f), mats.WornConcrete);

            output.StoryAmbushPositions.Add(zone.TransformPoint(new Vector3(2f, 5.6f, 27f)));
            output.StoryAmbushPositions.Add(zone.TransformPoint(new Vector3(14f, 0.5f, -27f)));
            return zone;
        }

        private static Transform BuildCollapsedViaductZone(Transform parent, CanyonMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var zone = new GameObject("CollapsedViaduct").transform;
            zone.SetParent(parent, false);
            zone.localPosition = new Vector3(8f, 0f, 0f);
            zone.localRotation = Quaternion.identity;

            // Broken highway piers spanning vertically across canyon
            CreateChildBox(zone, "Viaduct_Pier_W", new Vector3(-16f, 3.0f, 0f), new Vector3(6f, 6.0f, 26f), mats.WornConcrete);
            CreateChildBox(zone, "Viaduct_Pier_MidN", new Vector3(-2f, 3.0f, 28f), new Vector3(6f, 6.0f, 20f), mats.WornConcrete);
            CreateChildBox(zone, "Viaduct_Pier_MidS", new Vector3(-2f, 3.0f, -28f), new Vector3(6f, 6.0f, 20f), mats.WornConcrete);
            CreateChildBox(zone, "Viaduct_Pier_E", new Vector3(16f, 3.0f, 0f), new Vector3(6f, 6.0f, 26f), mats.WornConcrete);

            // Switchback ground ramps ascending onto North & South broken decks
            CreateChildRamp(zone, "Viaduct_Ramp_NW", new Vector3(-22f, 0f, 28f), new Vector3(-12f, 6.0f, 28f), 4.2f, mats.Grating);
            CreateChildRamp(zone, "Viaduct_Ramp_SW", new Vector3(-22f, 0f, -28f), new Vector3(-12f, 6.0f, -28f), 4.2f, mats.Grating);
            CreateChildRamp(zone, "Viaduct_Ramp_NE", new Vector3(22f, 0f, 28f), new Vector3(12f, 6.0f, 28f), 4.2f, mats.Grating);
            CreateChildRamp(zone, "Viaduct_Ramp_SE", new Vector3(22f, 0f, -28f), new Vector3(12f, 6.0f, -28f), 4.2f, mats.Grating);

            // Elevated Sniper Skybridge (narrow 4m span running North-South at Y = 6.2m)
            CreateChildBox(zone, "Viaduct_Skybridge", new Vector3(0f, 6.2f, 0f), new Vector3(4.0f, 0.4f, 64f), mats.BrushedTitanium);
            CreateChildBox(zone, "Viaduct_SkybridgeRail_W", new Vector3(-1.85f, 6.85f, 0f), new Vector3(0.25f, 0.9f, 52f), mats.HazardStripes);
            CreateChildBox(zone, "Viaduct_SkybridgeRail_E", new Vector3(1.85f, 6.85f, 0f), new Vector3(0.25f, 0.9f, 52f), mats.HazardStripes);

            // Canyon rim retaining walls framing the switchback basin
            CreateChildBox(zone, "Viaduct_Rim_N", new Vector3(0f, 5.0f, 64f), new Vector3(50f, 10f, 10f), mats.SandstoneWall);
            CreateChildBox(zone, "Viaduct_Rim_S", new Vector3(0f, 5.0f, -64f), new Vector3(50f, 10f, 10f), mats.SandstoneWall);

            // Ground-level cover slabs between piers
            CreateChildBox(zone, "Viaduct_Cover_1", new Vector3(-8f, 0.8f, 10f), new Vector3(1.4f, 1.6f, 6f), mats.GripPanel);
            CreateChildBox(zone, "Viaduct_Cover_2", new Vector3(8f, 0.8f, -10f), new Vector3(1.4f, 1.6f, 6f), mats.GripPanel);
            TrySpawnPrefab(zone, "Props/prop_container", "Viaduct_Container_N", new Vector3(-6f, 0f, 44f), Quaternion.identity);
            TrySpawnPrefab(zone, "Props/prop_container", "Viaduct_Container_S", new Vector3(6f, 0f, -44f), Quaternion.identity);

            // Traversal Kit: Zipline, Jump Pad & Tether Anchors
            CreateZipline(zone, "L3_Zip_ViaductNorth", new Vector3(-16f, 6.6f, 10f), new Vector3(16f, 6.6f, 10f), mats.HoloCyan, mats.BrushedTitanium);
            CreateJumpPad(zone, "L3_JumpPad_ViaductMid", new Vector3(-8f, 0.1f, -4f), new Vector3(5f, 17.5f, 2f), mats.HoloTeal);
            CreateGrappleAnchor(zone, "L3_TetherAnchor_1", new Vector3(-2f, 8.2f, 18f), mats.HoloCyan);
            CreateGrappleAnchor(zone, "L3_TetherAnchor_2", new Vector3(2f, 8.2f, -18f), mats.HoloCyan);
            CreateGrappleAnchor(zone, "L3_TetherAnchor_3", new Vector3(16f, 7.8f, 0f), mats.HoloCyan);

            // Sentry Turrets guarding viaduct choke points
            SpawnSentryTurret(zone, "L3_Viaduct_Turret_N", new Vector3(12f, 0f, 18f), 140f);
            SpawnSentryTurret(zone, "L3_Viaduct_Turret_S", new Vector3(12f, 0f, -18f), 140f);

            output.StoryAmbushPositions.Add(zone.TransformPoint(new Vector3(0f, 6.7f, 0f)));
            output.StoryAmbushPositions.Add(zone.TransformPoint(new Vector3(16f, 0.5f, 28f)));
            return zone;
        }

        private static Transform BuildSubstationBastionZone(Transform parent, CanyonMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var zone = new GameObject("SubstationBastion").transform;
            zone.SetParent(parent, false);
            zone.localPosition = new Vector3(71f, 0f, 0f);
            zone.localRotation = Quaternion.identity;

            // Wide defensive courtyard pad (66m x 136m)
            CreateChildBox(zone, "Bastion_CourtyardFloor", new Vector3(0f, 0.05f, 0f), new Vector3(66f, 0.1f, 136f), mats.WornConcrete);
            CreateChildBox(zone, "Bastion_HazardTrim_W", new Vector3(-32f, 0.12f, 0f), new Vector3(1.2f, 0.04f, 128f), mats.HazardStripes);

            // West outer bastion wall with wide breach doorway + flanking alleys
            CreateChildBox(zone, "Bastion_Wall_W_N", new Vector3(-33f, 4.0f, 42f), new Vector3(1.4f, 8.0f, 48f), mats.OxidizedSteel);
            CreateChildBox(zone, "Bastion_Wall_W_S", new Vector3(-33f, 4.0f, -42f), new Vector3(1.4f, 8.0f, 48f), mats.OxidizedSteel);
            CreateChildBox(zone, "Bastion_Wall_N", new Vector3(0f, 4.5f, 68f), new Vector3(68f, 9.0f, 1.4f), mats.SandstoneWall);
            CreateChildBox(zone, "Bastion_Wall_S", new Vector3(0f, 4.5f, -68f), new Vector3(68f, 9.0f, 1.4f), mats.SandstoneWall);
            // East wall split for Convoy Gate approach (X local = +34, 16m center gap)
            CreateChildBox(zone, "Bastion_Wall_E_N", new Vector3(33.5f, 4.5f, 38f), new Vector3(1.4f, 9.0f, 60f), mats.OxidizedSteel);
            CreateChildBox(zone, "Bastion_Wall_E_S", new Vector3(33.5f, 4.5f, -38f), new Vector3(1.4f, 9.0f, 60f), mats.OxidizedSteel);

            // Upper Perimeter Catwalks (Y = 4.5m) with ramps
            CreateChildBox(zone, "Bastion_Catwalk_N", new Vector3(0f, 4.5f, 56f), new Vector3(56f, 0.4f, 5.2f), mats.Grating);
            CreateChildBox(zone, "Bastion_Catwalk_S", new Vector3(0f, 4.5f, -56f), new Vector3(56f, 0.4f, 5.2f), mats.Grating);
            CreateChildBox(zone, "Bastion_Catwalk_N_Rail", new Vector3(0f, 5.15f, 53.5f), new Vector3(54f, 0.9f, 0.3f), mats.HazardStripes);
            CreateChildBox(zone, "Bastion_Catwalk_S_Rail", new Vector3(0f, 5.15f, -53.5f), new Vector3(54f, 0.9f, 0.3f), mats.HazardStripes);
            CreateChildRamp(zone, "Bastion_Ramp_NW", new Vector3(-28f, 0f, 40f), new Vector3(-28f, 4.5f, 56f), 4.0f, mats.Grating);
            CreateChildRamp(zone, "Bastion_Ramp_SW", new Vector3(-28f, 0f, -40f), new Vector3(-28f, 4.5f, -56f), 4.0f, mats.Grating);
            CreateChildRamp(zone, "Bastion_Ramp_NE", new Vector3(26f, 0f, 40f), new Vector3(26f, 4.5f, 56f), 4.0f, mats.Grating);
            CreateChildRamp(zone, "Bastion_Ramp_SE", new Vector3(26f, 0f, -40f), new Vector3(26f, 4.5f, -56f), 4.0f, mats.Grating);

            // Narrow Flank Alley Dividers & Courtyard Cover
            CreateChildBox(zone, "Bastion_AlleyWall_N", new Vector3(-16f, 2.0f, 36f), new Vector3(1.0f, 4.0f, 18f), mats.OxidizedSteel);
            CreateChildBox(zone, "Bastion_AlleyWall_S", new Vector3(-16f, 2.0f, -36f), new Vector3(1.0f, 4.0f, 18f), mats.OxidizedSteel);
            CreateChildBox(zone, "Bastion_Cover_NW", new Vector3(-12f, 0.8f, 14f), new Vector3(5.5f, 1.6f, 1.1f), mats.GripPanel);
            CreateChildBox(zone, "Bastion_Cover_SW", new Vector3(-12f, 0.8f, -14f), new Vector3(5.5f, 1.6f, 1.1f), mats.GripPanel);
            CreateChildBox(zone, "Bastion_Cover_NE", new Vector3(12f, 0.8f, 14f), new Vector3(5.5f, 1.6f, 1.1f), mats.GripPanel);
            CreateChildBox(zone, "Bastion_Cover_SE", new Vector3(12f, 0.8f, -14f), new Vector3(5.5f, 1.6f, 1.1f), mats.GripPanel);

            // Generator Alpha (North Bay) & Generator Beta (South Bay)
            Level3GeneratorActor genAlpha = CreateGeneratorActor(zone, "L3_Generator_Alpha", new Vector3(2f, 0f, 36f), Level3GeneratorId.Alpha, mats);
            Level3GeneratorActor genBeta = CreateGeneratorActor(zone, "L3_Generator_Beta", new Vector3(2f, 0f, -36f), Level3GeneratorId.Beta, mats);
            output.Level3Generators.Add(genAlpha);
            output.Level3Generators.Add(genBeta);

            // Central Reinforcement Beacon & Inter-Round Mod Station Terminal
            output.Level3BeaconTerminal = CreateBeaconTerminalActor(zone, "L3_ReinforcementBeacon", new Vector3(-2f, 0f, 0f), mats);

            // Extra props & cover
            TrySpawnPrefab(zone, "Props/prop_barrier", "Bastion_Barrier_N", new Vector3(2f, 0f, 26f), Quaternion.identity);
            TrySpawnPrefab(zone, "Props/prop_barrier", "Bastion_Barrier_S", new Vector3(2f, 0f, -26f), Quaternion.identity);
            TrySpawnPrefab(zone, "Props/prop_crate", "Bastion_Crate_1", new Vector3(18f, 0f, 22f), Quaternion.identity);
            TrySpawnPrefab(zone, "Props/prop_crate", "Bastion_Crate_2", new Vector3(18f, 0f, -22f), Quaternion.identity);

            output.ArmouryCenter = zone.TransformPoint(new Vector3(-2f, 0.5f, 0f));
            output.BravoSpawns.Add(zone.TransformPoint(new Vector3(16f, 1f, 44f)));
            output.BravoSpawns.Add(zone.TransformPoint(new Vector3(16f, 1f, -44f)));
            return zone;
        }

        private static Transform BuildConvoyGateZone(Transform parent, CanyonMaterials mats, ArenaLevelBuilder.BuildOutput output)
        {
            var zone = new GameObject("ConvoyGate").transform;
            zone.SetParent(parent, false);
            zone.localPosition = new Vector3(116f, 0f, 0f);
            zone.localRotation = Quaternion.identity;

            // Enclosed Convoy Tunnel shell flanking the twin-leaf blast gate
            CreateChildBox(zone, "Convoy_Floor", new Vector3(0f, 0.06f, 0f), new Vector3(20f, 0.12f, 30f), mats.RubberPad);
            CreateChildBox(zone, "Convoy_Wall_N", new Vector3(0f, 4.5f, 12f), new Vector3(18f, 9f, 2f), mats.OxidizedSteel);
            CreateChildBox(zone, "Convoy_Wall_S", new Vector3(0f, 4.5f, -12f), new Vector3(18f, 9f, 2f), mats.OxidizedSteel);
            CreateChildBox(zone, "Convoy_Lintel", new Vector3(-2f, 7.6f, 0f), new Vector3(2.8f, 2.8f, 22f), mats.BrushedTitanium);
            CreateChildBox(zone, "Convoy_ExitBackwall", new Vector3(9.5f, 4.5f, 0f), new Vector3(1f, 9f, 24f), mats.SandstoneWall);

            // Twin-leaf blast gate oriented across the X-axis corridor (aligned along local Z => rotate 90 Y)
            var gateRoot = new GameObject("L3_ConvoyGateDoor");
            gateRoot.transform.SetParent(zone, false);
            gateRoot.transform.localPosition = new Vector3(-2f, 0f, 0f);
            gateRoot.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            float doorWidth = 10f;
            float doorHeight = 6.2f;
            float leafWidth = doorWidth * 0.5f;
            float leafThickness = 0.6f;

            GameObject leftLeaf = CreateChildBox(
                gateRoot.transform,
                "LeftLeaf",
                new Vector3(-leafWidth * 0.5f, doorHeight * 0.5f, 0f),
                new Vector3(leafWidth, doorHeight, leafThickness),
                mats.BrushedTitanium);

            GameObject rightLeaf = CreateChildBox(
                gateRoot.transform,
                "RightLeaf",
                new Vector3(leafWidth * 0.5f, doorHeight * 0.5f, 0f),
                new Vector3(leafWidth, doorHeight, leafThickness),
                mats.BrushedTitanium);

            GameObject statusStrip = CreateChildBox(
                gateRoot.transform,
                "StatusStrip",
                new Vector3(0f, doorHeight + 0.35f, 0f),
                new Vector3(5.6f, 0.38f, leafThickness + 0.25f),
                mats.WarningRed);
            if (statusStrip.TryGetComponent(out Collider sc))
            {
                sc.enabled = false;
            }

            ArenaDoor door = gateRoot.AddComponent<ArenaDoor>();
            door.Initialize(
                leftLeaf.transform,
                rightLeaf.transform,
                statusStrip.GetComponent<Renderer>(),
                slideDistance: Mathf.Max(2.0f, leafWidth - 0.2f),
                autoDetectRadius: 7.5f);

            Level3ConvoyGateActor gateActor = gateRoot.AddComponent<Level3ConvoyGateActor>();
            gateActor.Initialize(door, statusStrip.GetComponent<Renderer>(), triggerRadius: 6.5f);
            output.Level3ConvoyGate = gateActor;

            // Extraction lane marker strip inside the tunnel
            GameObject guideStrip = CreateChildBox(zone, "Convoy_GuideStrip", new Vector3(4f, 0.14f, 0f), new Vector3(8f, 0.04f, 1.4f), mats.EmeraldOpen);
            if (guideStrip.TryGetComponent(out Collider gc))
            {
                gc.enabled = false;
            }

            return zone;
        }

        private static Level3GeneratorActor CreateGeneratorActor(
            Transform parent,
            string name,
            Vector3 localPos,
            Level3GeneratorId id,
            CanyonMaterials mats)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.identity;

            CreateChildBox(root.transform, "GeneratorPad", new Vector3(0f, 0.2f, 0f), new Vector3(6.4f, 0.4f, 6.4f), mats.RubberPad);
            if (!TrySpawnPrefab(root.transform, "Props/prop_generator", "GeneratorHousing", new Vector3(0f, 0.4f, 0f), Quaternion.identity))
            {
                CreateChildBox(root.transform, "GeneratorFallbackBody", new Vector3(0f, 1.4f, 0f), new Vector3(3.0f, 2.0f, 3.0f), mats.OxidizedSteel);
            }

            // High-contrast glowing core column above housing for instant mobile readability
            CreateChildBox(root.transform, "GeneratorEnergyCore", new Vector3(0f, 2.75f, 0f), new Vector3(1.1f, 2.2f, 1.1f), mats.HoloCyan);

            var actor = root.AddComponent<Level3GeneratorActor>();
            actor.Initialize(id, Level3GeneratorActor.DefaultMaxHealth);
            return actor;
        }

        private static Level3BeaconTerminalActor CreateBeaconTerminalActor(
            Transform parent,
            string name,
            Vector3 localPos,
            CanyonMaterials mats)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.identity;

            CreateChildBox(root.transform, "BeaconPlinth", new Vector3(0f, 0.3f, 0f), new Vector3(5.6f, 0.6f, 5.6f), mats.BrushedTitanium);
            CreateChildBox(root.transform, "BeaconConsole", new Vector3(0f, 1.3f, 0f), new Vector3(1.8f, 1.4f, 1.8f), mats.OxidizedSteel);
            CreateChildBox(root.transform, "BeaconSpireMast", new Vector3(0f, 5.2f, 0f), new Vector3(0.75f, 7.6f, 0.75f), mats.BrushedTitanium);

            // High-contrast cyan hologram strip & upper transmitter ring
            GameObject strip = CreateChildBox(root.transform, "BeaconHoloStrip", new Vector3(0f, 3.4f, 0f), new Vector3(1.35f, 2.2f, 1.35f), mats.HoloCyan);
            if (strip.TryGetComponent(out Collider stripCol))
            {
                stripCol.enabled = false;
            }
            GameObject ring = CreateChildBox(root.transform, "BeaconTopBand", new Vector3(0f, 8.6f, 0f), new Vector3(2.8f, 0.4f, 2.8f), mats.HoloTeal);
            if (ring.TryGetComponent(out Collider ringCol))
            {
                ringCol.enabled = false;
            }

            var actor = root.AddComponent<Level3BeaconTerminalActor>();
            actor.Initialize(radius: 5.5f, startInteractable: true);
            return actor;
        }

        private static Level3ResupplyTerminalActor CreateResupplyTerminal(
            Transform parent,
            string name,
            Vector3 localPos,
            CanyonMaterials mats)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.identity;

            CreateChildBox(root.transform, "TerminalBody", new Vector3(0f, 1.0f, 0f), new Vector3(1.6f, 2.0f, 0.8f), mats.BrushedTitanium);
            GameObject strip = CreateChildBox(root.transform, "TerminalHoloStrip", new Vector3(0f, 2.15f, 0f), new Vector3(1.3f, 0.25f, 0.35f), mats.HoloTeal);
            if (strip.TryGetComponent(out Collider c))
            {
                c.enabled = false;
            }

            var actor = root.AddComponent<Level3ResupplyTerminalActor>();
            actor.Initialize(unlocked: true, radius: 4.5f);
            return actor;
        }

        private static void PopulateBasinPatrols(ArenaLevelBuilder.BuildOutput output)
        {
            output.PatrolWaypoints.Add(new Vector3(-86f, 0.5f, 6f));
            output.PatrolWaypoints.Add(new Vector3(-52f, 0.5f, 27f));
            output.PatrolWaypoints.Add(new Vector3(-52f, 0.5f, -27f));
            output.PatrolWaypoints.Add(new Vector3(8f, 0.5f, 0f));
            output.PatrolWaypoints.Add(new Vector3(48f, 0.5f, 24f));
            output.PatrolWaypoints.Add(new Vector3(48f, 0.5f, -24f));
            output.PatrolWaypoints.Add(new Vector3(72f, 0.5f, 36f));
            output.PatrolWaypoints.Add(new Vector3(72f, 0.5f, -36f));
            output.PatrolWaypoints.Add(new Vector3(96f, 0.5f, 0f));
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
            cable.transform.localScale = new Vector3(0.1f, 0.1f, dist);
            if (cable.TryGetComponent(out Renderer cr)) cr.sharedMaterial = cableMat;
            if (cable.TryGetComponent(out Collider cc)) cc.isTrigger = true;

            TrySpawnPrefab(root.transform, "Environment/trv_zipline_kit", name + "_KitStart", localStart, Quaternion.identity);
            var pylonA = CreateChildBox(root.transform, name + "_PylonA", localStart - new Vector3(0f, 0.7f, 0f), new Vector3(0.5f, 1.4f, 0.5f), pylonMat);
            var pylonB = CreateChildBox(root.transform, name + "_PylonB", localEnd - new Vector3(0f, 0.7f, 0f), new Vector3(0.5f, 1.4f, 0.5f), pylonMat);
            if (pylonA.TryGetComponent(out Collider ca)) ca.isTrigger = true;
            if (pylonB.TryGetComponent(out Collider cb)) cb.isTrigger = true;

            var zip = root.AddComponent<ArenaZipline>();
            zip.Initialize(parent.TransformPoint(localStart), parent.TransformPoint(localEnd));
        }

        private static void CreateJumpPad(Transform parent, string name, Vector3 localPos, Vector3 launchVelocity, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(2.8f, 0.16f, 2.8f);
            if (go.TryGetComponent(out Renderer r)) r.sharedMaterial = mat;
            if (go.TryGetComponent(out Collider c)) c.isTrigger = true;
            TrySpawnPrefab(go.transform, "Props/prop_jump_pad", "JumpPadMesh", Vector3.zero, Quaternion.identity);

            var pad = go.AddComponent<ArenaJumpPad>();
            pad.Initialize(launchVelocity);
        }

        private static void CreateGrappleAnchor(Transform parent, string name, Vector3 localPos, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * 0.75f;
            if (go.TryGetComponent(out Renderer r)) r.sharedMaterial = mat;
            if (go.TryGetComponent(out SphereCollider sc)) sc.isTrigger = true;
            go.AddComponent<ArenaGrappleAnchor>();
            TrySpawnPrefab(go.transform, "Environment/trv_tether_anchor", "TetherMesh", Vector3.zero, Quaternion.identity);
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
                CreateChildBox(turretGo.transform, "TurretFallbackBody", new Vector3(0f, 0.7f, 0f), new Vector3(1.0f, 1.4f, 1.0f), CreateUnlitMat("L3_TurretFallback", new Color(0.35f, 0.25f, 0.22f)));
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

        private static CanyonMaterials CreateCanyonMaterials()
        {
            return new CanyonMaterials
            {
                CanyonFloor = LoadTintedEnvMat("M_tex_concrete_floor_worn", "L3_CanyonFloor", new Color(0.76f, 0.48f, 0.33f)),
                SandstoneWall = LoadTintedEnvMat("M_tex_concrete_wall", "L3_SandstoneWall", new Color(0.72f, 0.40f, 0.26f)),
                WornConcrete = LoadTintedEnvMat("M_tex_concrete_floor_clean", "L3_WornConcrete", new Color(0.74f, 0.56f, 0.42f)),
                Grating = LoadTintedEnvMat("M_tex_grating", "L3_Grating", new Color(0.56f, 0.40f, 0.32f)),
                OxidizedSteel = LoadTintedEnvMat("M_tex_steel_graphite", "L3_OxidizedSteel", new Color(0.52f, 0.32f, 0.24f)),
                BrushedTitanium = LoadTintedEnvMat("M_tex_steel_titanium", "L3_BrushedTitanium", new Color(0.68f, 0.56f, 0.48f)),
                HazardStripes = LoadTintedEnvMat("M_tex_hazard_stripes", "L3_HazardStripes", new Color(0.96f, 0.68f, 0.22f)),
                GripPanel = LoadTintedEnvMat("M_tex_grip_panel", "L3_GripPanel", new Color(0.58f, 0.38f, 0.28f)),
                RubberPad = LoadTintedEnvMat("M_tex_rubber_floor", "L3_RubberPad", new Color(0.32f, 0.24f, 0.21f)),
                ScorchedHull = LoadTintedEnvMat("M_tex_steel_graphite", "L3_ScorchedHull", new Color(0.28f, 0.22f, 0.20f)),
                HoloCyan = CreateUnlitMat("L3_HoloCyan", new Color(0.16f, 0.94f, 0.96f)),
                HoloTeal = CreateUnlitMat("L3_HoloTeal", new Color(0.14f, 0.84f, 0.78f)),
                EmberAmber = CreateUnlitMat("L3_EmberAmber", new Color(1.0f, 0.58f, 0.14f)),
                WarningRed = CreateUnlitMat("L3_WarningRed", new Color(1.0f, 0.24f, 0.16f)),
                EmeraldOpen = CreateUnlitMat("L3_EmeraldOpen", new Color(0.18f, 0.96f, 0.54f))
            };
        }

        private static Material LoadTintedEnvMat(string resourceName, string instanceName, Color tint)
        {
            Material source = Resources.Load<Material>("Environment/" + resourceName);
            Material mat;
            if (source != null)
            {
                // Clone in memory so shared asset files on disk are NEVER mutated.
                mat = new Material(source) { name = instanceName };
            }
            else
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { name = instanceName + "_Fallback" };
            }

            mat.color = tint;
            if (mat.HasProperty(TacticalShaderIds.BaseColor))
            {
                mat.SetColor(TacticalShaderIds.BaseColor, tint);
            }
            return mat;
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

        private static void SetupAridCanyonLighting()
        {
            Light dirLight = Object.FindFirstObjectByType<Light>();
            if (dirLight == null)
            {
                var go = new GameObject("Directional Light");
                dirLight = go.AddComponent<Light>();
                dirLight.type = LightType.Directional;
            }

            // Warm low-angle terracotta/ochre afternoon sun + amber-rust dust storm fog
            dirLight.color = new Color(1.0f, 0.68f, 0.42f);
            dirLight.intensity = 1.35f;
            dirLight.transform.rotation = Quaternion.Euler(24f, -118f, 0f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.52f, 0.31f, 0.21f);
            RenderSettings.fogDensity = 0.0052f;
            RenderSettings.ambientLight = new Color(0.38f, 0.26f, 0.20f);
        }
    }
}
