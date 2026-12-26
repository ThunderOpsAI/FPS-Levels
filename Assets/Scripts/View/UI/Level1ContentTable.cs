using System;
using System.Collections.Generic;
using FPS.Core.Story;
using UnityEngine;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// Data-driven content table for Level 1 sectors, story beats, entry prompts,
    /// obstacle prompts, and modular prop references.
    /// </summary>
    public sealed class Level1ContentTable : ScriptableObject
    {
        public const string ExtractionCallsign = "Valkyrie-4";

        [Serializable]
        public struct PropPlacementSpec
        {
            public string PrefabResourcePath;
            public string RoleLabel;
            public Vector3 NormalizedBoundsOffset;
            public Vector3 EulerRotation;
            public Vector3 UniformScale;

            public PropPlacementSpec(
                string prefabResourcePath,
                string roleLabel,
                Vector3 normalizedBoundsOffset,
                Vector3 eulerRotation,
                Vector3 uniformScale)
            {
                PrefabResourcePath = prefabResourcePath;
                RoleLabel = roleLabel;
                NormalizedBoundsOffset = normalizedBoundsOffset;
                EulerRotation = eulerRotation;
                UniformScale = uniformScale;
            }
        }

        [Serializable]
        public sealed class SectorContent
        {
            public string Id;
            public string Title;
            public string Objective;
            public string StoryBeat;
            public string EntryPrompt;
            public PropPlacementSpec[] Props;
        }

        [Serializable]
        public struct ObstaclePromptEntry
        {
            public LevelObstacleType ObstacleType;
            public string PromptText;
            public bool IsHazard;
        }

        [SerializeField] private SectorContent[] _sectors = Array.Empty<SectorContent>();
        [SerializeField] private ObstaclePromptEntry[] _obstaclePrompts = Array.Empty<ObstaclePromptEntry>();

        public IReadOnlyList<SectorContent> Sectors => _sectors;
        public IReadOnlyList<ObstaclePromptEntry> ObstaclePrompts => _obstaclePrompts;

        public static Level1ContentTable CreateDefault()
        {
            Level1ContentTable table = CreateInstance<Level1ContentTable>();
            table.hideFlags = HideFlags.DontSave;
            table._sectors = BuildDefaultSectors();
            table._obstaclePrompts = BuildDefaultObstaclePrompts();
            return table;
        }

        public SectorContent GetSectorByIndex(int oneBasedSectorIndex)
        {
            if (_sectors == null || _sectors.Length == 0)
            {
                return null;
            }

            int idx = Mathf.Clamp(oneBasedSectorIndex - 1, 0, _sectors.Length - 1);
            return _sectors[idx];
        }

        public SectorContent GetSectorById(string checkpointId)
        {
            if (_sectors == null || string.IsNullOrEmpty(checkpointId))
            {
                return null;
            }

            for (int i = 0; i < _sectors.Length; i++)
            {
                if (string.Equals(_sectors[i].Id, checkpointId, StringComparison.Ordinal))
                {
                    return _sectors[i];
                }
            }

            return null;
        }

        public bool TryGetObstaclePrompt(LevelObstacleType obstacleType, out string promptText, out bool isHazard)
        {
            if (_obstaclePrompts != null)
            {
                for (int i = 0; i < _obstaclePrompts.Length; i++)
                {
                    if (_obstaclePrompts[i].ObstacleType == obstacleType)
                    {
                        promptText = _obstaclePrompts[i].PromptText;
                        isHazard = _obstaclePrompts[i].IsHazard;
                        return !string.IsNullOrEmpty(promptText);
                    }
                }
            }

            promptText = string.Empty;
            isHazard = false;
            return false;
        }

        private static SectorContent[] BuildDefaultSectors()
        {
            return new[]
            {
                new SectorContent
                {
                    Id = "cp_entry_trench",
                    Title = "Entry Trench",
                    Objective = "OBJECTIVE // BREACH THE OUTER AIRLOCK",
                    StoryBeat = "Vanguard insertion complete. Outer perimeter sensors are offline, but sentry squads still hold the entry trench.",
                    EntryPrompt = "ENTRY TRENCH // VAULT BARRICADES & CLEAR PERIMETER",
                    Props = new[]
                    {
                        new PropPlacementSpec("Environment/env_cover_barrier", "TrenchFlankCover_W", new Vector3(-0.45f, 0f, -0.25f), new Vector3(0f, 90f, 0f), Vector3.one),
                        new PropPlacementSpec("Environment/env_cover_barrier", "TrenchFlankCover_E", new Vector3(0.42f, 0f, 0.35f), new Vector3(0f, 0f, 0f), Vector3.one),
                        new PropPlacementSpec("Environment/env_pillar_structural", "AirlockFrame_W", new Vector3(-0.55f, 0f, 0.55f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_pillar_structural", "AirlockFrame_E", new Vector3(0.55f, 0f, 0.55f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_blast_door", "TrenchAirlockFrame", new Vector3(0f, 0f, 0.45f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Props/prop_barrier", "TrenchForwardBarrier", new Vector3(0.10f, 0f, -0.35f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Props/prop_crate", "TrenchAmmoCrate", new Vector3(-0.35f, 0f, 0.25f), new Vector3(0f, 25f, 0f), Vector3.one),
                        new PropPlacementSpec("Environment/bld_guardhouse_checkpoint", "TrenchGuardhouse", new Vector3(-0.78f, 0f, 0.62f), new Vector3(0f, 90f, 0f), Vector3.one)
                    }
                },
                new SectorContent
                {
                    Id = "cp_cargo_yard",
                    Title = "Cargo Yard",
                    Objective = "OBJECTIVE // CROSS CARGO YARD & BREACH EAST GATE",
                    StoryBeat = "Orbital freight containers choke the lower yard while ruptured coolant pools across the south lane. Mantle the upper deck to bypass the spill.",
                    EntryPrompt = "CARGO YARD // MANTLE DECK & AVOID COOLANT HAZARD",
                    Props = new[]
                    {
                        new PropPlacementSpec("Environment/env_cargo_container", "YardContainer_NW", new Vector3(-0.55f, 0f, 0.45f), new Vector3(0f, 15f, 0f), Vector3.one),
                        new PropPlacementSpec("Environment/env_cargo_container", "YardContainer_SE", new Vector3(0.45f, 0f, -0.45f), new Vector3(0f, 90f, 0f), Vector3.one),
                        new PropPlacementSpec("Environment/env_cover_barrier", "YardDockCover_1", new Vector3(-0.15f, 0f, 0.55f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_cover_barrier", "YardDockCover_2", new Vector3(0.25f, 0f, 0.55f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_floor_roof_deck", "YardServiceDeck", new Vector3(-0.10f, 0.22f, 0.48f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_ramp_stairs_ladder", "YardAccessStair", new Vector3(0.18f, 0f, 0.45f), new Vector3(0f, 90f, 0f), Vector3.one),
                        new PropPlacementSpec("Props/prop_container", "YardFreightContainer", new Vector3(-0.40f, 0f, -0.35f), new Vector3(0f, 45f, 0f), Vector3.one),
                        new PropPlacementSpec("Props/prop_barrel", "YardFuelBarrel", new Vector3(0.35f, 0f, 0.20f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/bld_maintenance_shed", "YardMaintenanceShed", new Vector3(0.76f, 0f, 0.58f), new Vector3(0f, -90f, 0f), Vector3.one)
                    }
                },
                new SectorContent
                {
                    Id = "cp_climb_tower",
                    Title = "Climb Tower",
                    Objective = "OBJECTIVE // ASCEND THE CLIMB TOWER",
                    StoryBeat = "The central relay tower rises above the foundry floor. Take the maintenance ladder or hit the kinetic jump pad to seize the upper tier.",
                    EntryPrompt = "CLIMB TOWER // CLIMB LADDER OR USE JUMP PAD",
                    Props = new[]
                    {
                        new PropPlacementSpec("Environment/env_pillar_structural", "TowerSupport_SW", new Vector3(-0.55f, -0.285f, -0.55f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_pillar_structural", "TowerSupport_NE", new Vector3(0.55f, -0.285f, 0.55f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_cover_barrier", "TowerUpperCover_W", new Vector3(-0.35f, 0.285f, 0.35f), new Vector3(0f, 90f, 0f), Vector3.one),
                        new PropPlacementSpec("Environment/env_catwalk_4m", "TowerTrimWalk", new Vector3(0.40f, 0.285f, -0.35f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_railing_parapet", "TowerEdgeRail_N", new Vector3(0f, 0.285f, 0.45f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/trv_tether_anchor", "TowerTetherHousing", new Vector3(0.30f, 0.42f, 0.35f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Props/prop_jump_pad", "TowerKineticPad", new Vector3(0.25f, -0.285f, -0.25f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Equipment/pickup_ablative_plate", "TowerArmorPlate", new Vector3(-0.20f, 0.285f, 0.20f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/bld_comms_relay_shack", "TowerCommsShack", new Vector3(-0.78f, -0.285f, 0.60f), new Vector3(0f, 90f, 0f), Vector3.one)
                    }
                },
                new SectorContent
                {
                    Id = "cp_conduit_bridge",
                    Title = "Conduit Bridge",
                    Objective = "OBJECTIVE // CROSS THE CONDUIT BRIDGE",
                    StoryBeat = "High-voltage conduits span the atrium above the reactor chasm. Time the moving transfer platform across the severed span under suppressive fire.",
                    EntryPrompt = "CONDUIT BRIDGE // CLEAR JUMP GAP & RIDE PLATFORM",
                    Props = new[]
                    {
                        new PropPlacementSpec("Environment/env_wall_panel_4m", "ConduitBulkhead_W", new Vector3(-0.55f, 0f, -0.45f), new Vector3(0f, 90f, 0f), Vector3.one),
                        new PropPlacementSpec("Environment/env_wall_panel_4m", "ConduitBulkhead_E", new Vector3(0.55f, 0f, 0.45f), new Vector3(0f, 90f, 0f), Vector3.one),
                        new PropPlacementSpec("Environment/env_cover_barrier", "BridgeCover_N", new Vector3(-0.20f, 0f, 0.55f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_railing_parapet", "BridgeEdgeRail_W", new Vector3(-0.36f, 0.02f, 0.15f), new Vector3(0f, 90f, 0f), Vector3.one),
                        new PropPlacementSpec("Environment/env_floor_roof_deck", "BridgeSpanDeck", new Vector3(0f, -0.02f, 0.20f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Props/prop_generator", "ConduitPowerGen", new Vector3(0.40f, 0f, -0.40f), new Vector3(0f, -90f, 0f), Vector3.one)
                    }
                },
                new SectorContent
                {
                    Id = "cp_reactor_catwalk",
                    Title = "Reactor Catwalk",
                    Objective = "OBJECTIVE // ZIP ACROSS THE REACTOR CATWALK",
                    StoryBeat = "Unshielded plasma manifolds bleed radiation across the lower deck. Ride the overhead zipline to stay clear of the hazard floor.",
                    EntryPrompt = "REACTOR CATWALK // USE ZIPLINE ABOVE HAZARD FLOOR",
                    Props = new[]
                    {
                        new PropPlacementSpec("Environment/env_pillar_structural", "ReactorPylon_W", new Vector3(-0.55f, 0f, 0.40f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_pillar_structural", "ReactorPylon_E", new Vector3(0.55f, 0f, 0.40f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_wall_panel_4m", "ReactorShield_N", new Vector3(0f, 0f, 0.60f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_catwalk_4m", "ReactorSideWalk", new Vector3(-0.45f, 0f, -0.35f), new Vector3(0f, 90f, 0f), Vector3.one),
                        new PropPlacementSpec("Environment/env_railing_parapet", "ReactorEdgeRail_N", new Vector3(0.10f, 0.02f, 0.36f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/trv_tether_anchor", "ReactorTetherHousing", new Vector3(0.25f, 0.30f, -0.20f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Enemies/enm_sentry_turret", "ReactorSentryTurret", new Vector3(0.45f, 0f, 0.30f), new Vector3(0f, -135f, 0f), Vector3.one)
                    }
                },
                new SectorContent
                {
                    Id = "cp_extraction_dock",
                    Title = "Extraction Dock",
                    Objective = "OBJECTIVE // SECURE THE EXTRACTION DOCK",
                    StoryBeat = "Dropship " + ExtractionCallsign + " is inbound on final approach. Vault the plaza barricades, clear the garrison, and hold the beacon until extraction.",
                    EntryPrompt = "EXTRACTION DOCK // HOLD PLAZA FOR " + ExtractionCallsign,
                    Props = new[]
                    {
                        new PropPlacementSpec("Environment/env_cover_barrier", "ExtractRing_E", new Vector3(0.45f, 0f, 0.25f), new Vector3(0f, 90f, 0f), Vector3.one),
                        new PropPlacementSpec("Environment/env_cover_barrier", "ExtractRing_S", new Vector3(-0.15f, 0f, -0.50f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_cargo_container", "ExtractSupplyCrate", new Vector3(-0.50f, 0f, -0.45f), new Vector3(0f, 30f, 0f), Vector3.one),
                        new PropPlacementSpec("Environment/env_pillar_structural", "ExtractPadBeacon_N", new Vector3(0f, 0f, 0.55f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/env_blast_door", "ExtractDockDoorFrame", new Vector3(-0.38f, 0f, 0.40f), new Vector3(0f, 90f, 0f), Vector3.one),
                        new PropPlacementSpec("Environment/env_railing_parapet", "ExtractEdgeRail_W", new Vector3(-0.52f, 0.02f, 0.05f), new Vector3(0f, 90f, 0f), Vector3.one),
                        new PropPlacementSpec("Enemies/enm_sentry_turret", "ExtractSentryTurret", new Vector3(0.40f, 0f, 0.45f), new Vector3(0f, -150f, 0f), Vector3.one),
                        new PropPlacementSpec("Equipment/pickup_ablative_plate", "ExtractArmorPlate", new Vector3(-0.30f, 0f, 0.25f), Vector3.zero, Vector3.one),
                        new PropPlacementSpec("Environment/bld_med_bay_bunker", "ExtractMedBayBunker", new Vector3(0.74f, 0f, -0.62f), new Vector3(0f, -90f, 0f), Vector3.one)
                    }
                }
            };
        }

        private static ObstaclePromptEntry[] BuildDefaultObstaclePrompts()
        {
            return new[]
            {
                new ObstaclePromptEntry
                {
                    ObstacleType = LevelObstacleType.LadderClimb,
                    PromptText = Level1SectorHudController.PromptClimbLadder,
                    IsHazard = false
                },
                new ObstaclePromptEntry
                {
                    ObstacleType = LevelObstacleType.MantleLedge,
                    PromptText = Level1SectorHudController.PromptMantle,
                    IsHazard = false
                },
                new ObstaclePromptEntry
                {
                    ObstacleType = LevelObstacleType.VaultBarricade,
                    PromptText = Level1SectorHudController.PromptVault,
                    IsHazard = false
                },
                new ObstaclePromptEntry
                {
                    ObstacleType = LevelObstacleType.HazardZone,
                    PromptText = Level1SectorHudController.PromptHazardZone,
                    IsHazard = true
                },
                new ObstaclePromptEntry
                {
                    ObstacleType = LevelObstacleType.Zipline,
                    PromptText = "[F] USE ZIPLINE",
                    IsHazard = false
                },
                new ObstaclePromptEntry
                {
                    ObstacleType = LevelObstacleType.JumpPad,
                    PromptText = "JUMP PAD READY",
                    IsHazard = false
                }
            };
        }
    }
}
