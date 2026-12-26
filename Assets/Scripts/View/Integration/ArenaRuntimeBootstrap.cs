using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Match;
using FPS.Core.Story;
using UnityEngine;
using UnityEngine.AI;
using VanguardBreach.View.Art;

namespace VanguardBreach.View.Integration
{
    public sealed class ArenaRuntimeBootstrap : MonoBehaviour
    {
        private static readonly string[] BotWeaponIds =
        {
            "wpn_ar9_pulse",
            "wpn_vectork_smg",
            "wpn_breacher12_shotgun"
        };

        [SerializeField] private float botMoveSpeed = 3.2f;
        [SerializeField] private float arenaHalfSize = 36f;

        private readonly List<BotRuntime> _bots = new List<BotRuntime>();
        private readonly List<BotNavState> _botNav = new List<BotNavState>();
        private readonly List<Vector3> _alphaSpawns = new List<Vector3>();
        private readonly List<Vector3> _bravoSpawns = new List<Vector3>();
        private readonly List<Vector3> _alphaFlipSpawns = new List<Vector3>();
        private readonly List<Vector3> _bravoFlipSpawns = new List<Vector3>();
        private readonly List<Vector3> _ffaSpawns = new List<Vector3>();
        private readonly List<Vector3> _capturePoints = new List<Vector3>();
        private readonly List<Vector3> _storyCheckpoints = new List<Vector3>();
        private readonly List<Renderer> _storyCheckpointRenderers = new List<Renderer>();
        private readonly List<Material> _checkpointArchMaterials = new List<Material>();
        private readonly List<Vector3> _storyAmbushPositions = new List<Vector3>();
        private readonly List<Vector3> _patrolWaypoints = new List<Vector3>();
        private readonly List<ArenaDoor> _armouryDoors = new List<ArenaDoor>();
        private readonly List<Level2DestructibleCoreActor> _level2PowerCores = new List<Level2DestructibleCoreActor>();
        private readonly List<Level2InteractableObjectiveActor> _level2Interactables = new List<Level2InteractableObjectiveActor>();
        private readonly List<Level2ResupplyTerminalActor> _level2ResupplyTerminals = new List<Level2ResupplyTerminalActor>();
        private readonly List<Level2InteractableObjectiveActor> _level2LaunchClamps = new List<Level2InteractableObjectiveActor>();
        private readonly List<Level2DestructiblePropActor> _level2DestructibleProps = new List<Level2DestructiblePropActor>();
        private Level2InteractableObjectiveActor _level2ExtractionLift;
        private ArenaDoor _level2Act2BulkheadDoor;
        private ArenaDoor _level2OuterGateDoor;
        private Level2ResupplyTerminalActor _level2Act2ResupplyTerminal;
        private GameObject _level2ResistanceTransportShip;
        private Level2EncounterDirector _level2EncounterDirector;
        private readonly List<Level3GeneratorActor> _level3Generators = new List<Level3GeneratorActor>();
        private Level3BeaconTerminalActor _level3BeaconTerminal;
        private Level3ResupplyTerminalActor _level3ArmouryTerminal;
        private Level3ConvoyGateActor _level3ConvoyGate;
        private Level3EncounterDirector _level3EncounterDirector;
        private Vector3 _armouryCenter = new Vector3(54f, 0f, 58f);
        private Level1EncounterDirector _encounterDirector;
        private Level1AtmosphereTransitioner _atmosphereTransitioner;
        private Level1ExtractionDropshipProp _dropshipProp;
        private OperatorRegistry _operators;
        private GameMode _mode;
        private MapLayout _layout = MapLayout.Core;
        private GameModeConfig _modeConfig;
        private MapDefinition _mapDefinition;
        private int _storyMissionIndex;
        private float _effectiveArenaHalfSize = 36f;
        private float _effectiveArenaHalfSizeZ = 36f;
        private bool _hasExplicitMapBounds;
        private Bounds _activeMapBounds;
        private Material _reachedCheckpointMaterial;
        private int _totalBotSpawnSerial;
        private int _nextSlotId = 1;
        private bool _usedProceduralBuilder;

        public IReadOnlyList<BotRuntime> Bots => _bots;
        public IReadOnlyList<Vector3> AlphaSpawns => _alphaSpawns;
        public IReadOnlyList<Vector3> BravoSpawns => _bravoSpawns;
        public IReadOnlyList<Vector3> AlphaFlipSpawns => _alphaFlipSpawns;
        public IReadOnlyList<Vector3> BravoFlipSpawns => _bravoFlipSpawns;
        public IReadOnlyList<Vector3> FfaSpawns => _ffaSpawns;
        public IReadOnlyList<Vector3> CapturePoints => _capturePoints;
        public MapDefinition ActiveMapDefinition => _mapDefinition;
        public MapLayout ActiveLayout => _layout;
        public GameModeConfig ActiveModeConfig => _modeConfig;
        public bool UsedProceduralBuilder => _usedProceduralBuilder;
        public float MaxWalkableY => _mapDefinition != null ? _mapDefinition.MaxWalkableY : MaxWalkableSurfaceY;
        public float MinWalkableY => _mapDefinition != null ? _mapDefinition.MinWalkableY : DefaultMinWalkableSurfaceY;
        public float ActiveBotStepHeight => _mapDefinition != null ? _mapDefinition.MaxBotStepHeight : MaxBotStepHeight;
        public IReadOnlyList<Vector3> StoryCheckpoints => _storyCheckpoints;
        public IReadOnlyList<ArenaDoor> ArmouryDoors => _armouryDoors;
        public IReadOnlyList<Level2DestructibleCoreActor> Level2PowerCores => _level2PowerCores;
        public IReadOnlyList<Level2InteractableObjectiveActor> Level2Interactables => _level2Interactables;
        public IReadOnlyList<Level2ResupplyTerminalActor> Level2ResupplyTerminals => _level2ResupplyTerminals;
        public IReadOnlyList<Level2InteractableObjectiveActor> Level2LaunchClamps => _level2LaunchClamps;
        public IReadOnlyList<Level2DestructiblePropActor> Level2DestructibleProps => _level2DestructibleProps;
        public Level2InteractableObjectiveActor Level2ExtractionLift => _level2ExtractionLift;
        public ArenaDoor Level2Act2BulkheadDoor => _level2Act2BulkheadDoor;
        public ArenaDoor Level2OuterGateDoor => _level2OuterGateDoor;
        public Level2ResupplyTerminalActor Level2Act2ResupplyTerminal => _level2Act2ResupplyTerminal;
        public GameObject Level2ResistanceTransportShip => _level2ResistanceTransportShip;
        public IReadOnlyList<Level3GeneratorActor> Level3Generators => _level3Generators;
        public Level3BeaconTerminalActor Level3BeaconTerminal => _level3BeaconTerminal;
        public Level3ResupplyTerminalActor Level3ArmouryTerminal => _level3ArmouryTerminal;
        public Level3ConvoyGateActor Level3ConvoyGate => _level3ConvoyGate;
        public Vector3 ArmouryCenter => _armouryCenter;
        public GameMode Mode => _mode;

        private void Start()
        {
            int savedMode = PlayerPrefs.GetInt(StudioBootstrap.SelectedGameModePrefKey, (int)GameMode.TeamDeathmatch);
            _mode = (GameMode)Mathf.Clamp(savedMode, (int)GameMode.TeamDeathmatch, (int)GameMode.Story);
            _operators = OperatorCatalogLoader.LoadOrDefault();

            BuildArenaLayout();
            SpawnParticipants();
        }

        private void Update()
        {
            UpdateBots();
        }

        public void InitializeLayoutForTest(GameMode mode, MapLayout layout)
        {
            _mode = mode;
            _layout = GameModeConfig.IsLayoutSupportedForMode(mode, layout) ? layout : MapLayout.Full;
            _modeConfig = GameModeConfig.ForModeAndLayout(_mode, _layout);
            BuildArenaLayout();
        }

        private void BuildArenaLayout()
        {
            int savedLayout = PlayerPrefs.GetInt(StudioBootstrap.SelectedMapLayoutPrefKey, (int)MapLayout.Core);
            _layout = (MapLayout)Mathf.Clamp(savedLayout, (int)MapLayout.Core, (int)MapLayout.Warfront);
            if (!GameModeConfig.IsLayoutSupportedForMode(_mode, _layout))
            {
                _layout = MapLayout.Full;
            }
            _modeConfig = GameModeConfig.ForModeAndLayout(_mode, _layout);

            _alphaSpawns.Clear();
            _bravoSpawns.Clear();
            _alphaFlipSpawns.Clear();
            _bravoFlipSpawns.Clear();
            _ffaSpawns.Clear();
            _capturePoints.Clear();
            _patrolWaypoints.Clear();

            // B1: When a scene contains MapDefinition, read geometry bounds, spawns, and objectives from it
            // and skip ArenaLevelBuilder.Build completely.
            _mapDefinition = FindFirstObjectByType<MapDefinition>();
            if (_mapDefinition != null)
            {
                _usedProceduralBuilder = false;
                _hasExplicitMapBounds = true;
                _activeMapBounds = _mapDefinition.WorldBounds;
                _effectiveArenaHalfSize = Mathf.Max(1f, _activeMapBounds.extents.x);
                _effectiveArenaHalfSizeZ = Mathf.Max(1f, _activeMapBounds.extents.z);

                _mapDefinition.ApplyLayoutVisibility(_layout);
                _mapDefinition.CopyAlphaHomeSpawns(_layout, _alphaSpawns);
                _mapDefinition.CopyBravoHomeSpawns(_layout, _bravoSpawns);
                _mapDefinition.CopyAlphaFlipSpawns(_layout, _alphaFlipSpawns);
                _mapDefinition.CopyBravoFlipSpawns(_layout, _bravoFlipSpawns);
                _mapDefinition.CopyFfaSpawns(_layout, _ffaSpawns);
                _mapDefinition.CopyCapturePoints(_layout, _capturePoints);
                _mapDefinition.CopyPatrolWaypoints(_patrolWaypoints);
                _atmosphereTransitioner = Object.FindFirstObjectByType<Level1AtmosphereTransitioner>();

                // Phase 5: wire map atmosphere, timed event controller & minimap (multiplayer maps only; MainScene untouched).
                MapAtmosphereAndEventController eventCtrl = FindFirstObjectByType<MapAtmosphereAndEventController>();
                if (eventCtrl == null)
                {
                    var envHost = new GameObject("MapAtmosphereAndEvents");
                    eventCtrl = envHost.AddComponent<MapAtmosphereAndEventController>();
                    eventCtrl.Initialize(_mapDefinition.MapId, applySceneAtmosphere: true);
                }
                if (FindFirstObjectByType<MapMinimapOverlay>() == null)
                {
                    var miniGo = new GameObject("MapMinimapOverlay");
                    var mini = miniGo.AddComponent<MapMinimapOverlay>();
                    mini.Initialize(_mapDefinition, eventCtrl, null);
                }
                return;
            }

            _usedProceduralBuilder = true;
            _hasExplicitMapBounds = false;
            _storyMissionIndex = PlayerPrefs.GetInt(StudioBootstrap.SelectedStoryMissionIndexPrefKey, 0);
            _effectiveArenaHalfSize = (_mode == GameMode.Story && _storyMissionIndex == 0)
                ? LevelOneLayoutBlueprint.HalfSizeMeters
                : (_mode == GameMode.Story && _storyMissionIndex == 1)
                    ? Level2WorldBuilder.HalfWidthX
                    : (_mode == GameMode.Story && _storyMissionIndex == 2)
                        ? Level3WorldBuilder.HalfWidthX
                        : arenaHalfSize;
            _effectiveArenaHalfSizeZ = (_mode == GameMode.Story && _storyMissionIndex == 2)
                ? Level3WorldBuilder.HalfDepthZ
                : _effectiveArenaHalfSize;
            _activeMapBounds = new Bounds(
                Vector3.zero,
                new Vector3(_effectiveArenaHalfSize * 2f, MaxWalkableY - MinWalkableY, _effectiveArenaHalfSizeZ * 2f));
            ArenaLevelBuilder.BuildOutput built = ArenaLevelBuilder.Build(_effectiveArenaHalfSize, _mode, _storyMissionIndex);
            _alphaSpawns.AddRange(built.AlphaSpawns);
            _bravoSpawns.AddRange(built.BravoSpawns);
            _capturePoints.AddRange(built.CapturePoints);
            _storyCheckpoints.AddRange(built.StoryCheckpoints);
            _storyCheckpointRenderers.AddRange(built.StoryCheckpointRenderers);
            _checkpointArchMaterials.AddRange(built.CheckpointArchMaterials);
            _dropshipProp = built.DropshipProp;
            _storyAmbushPositions.AddRange(built.StoryAmbushPositions);
            _patrolWaypoints.AddRange(built.PatrolWaypoints);
            _armouryCenter = built.ArmouryCenter;
            _armouryDoors.Clear();
            _armouryDoors.AddRange(built.ArmouryDoors);
            _level2PowerCores.Clear();
            _level2PowerCores.AddRange(built.Level2PowerCores);
            _level2Interactables.Clear();
            _level2Interactables.AddRange(built.Level2Interactables);
            _level2ResupplyTerminals.Clear();
            _level2ResupplyTerminals.AddRange(built.Level2ResupplyTerminals);
            _level2LaunchClamps.Clear();
            _level2LaunchClamps.AddRange(built.Level2LaunchClamps);
            _level2DestructibleProps.Clear();
            _level2DestructibleProps.AddRange(built.Level2DestructibleProps);
            _level2ExtractionLift = built.Level2ExtractionLift;
            _level2Act2BulkheadDoor = built.Level2Act2BulkheadDoor;
            _level2OuterGateDoor = built.Level2OuterGateDoor;
            _level2Act2ResupplyTerminal = built.Level2Act2ResupplyTerminal;
            _level2ResistanceTransportShip = built.Level2ResistanceTransportShip;
            _level3Generators.Clear();
            _level3Generators.AddRange(built.Level3Generators);
            _level3BeaconTerminal = built.Level3BeaconTerminal;
            _level3ArmouryTerminal = built.Level3ArmouryTerminal;
            _level3ConvoyGate = built.Level3ConvoyGate;
            _atmosphereTransitioner = UnityEngine.Object.FindFirstObjectByType<Level1AtmosphereTransitioner>();
        }

        public void MarkStoryCheckpointReached(int index)
        {
            if (index >= 0 && index < _storyCheckpointRenderers.Count && _storyCheckpointRenderers[index] != null)
            {
                if (_reachedCheckpointMaterial == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                    _reachedCheckpointMaterial = new Material(shader) { name = "Arena_CheckpointReached" };
                    _reachedCheckpointMaterial.color = new Color(0.22f, 0.92f, 0.42f);
                }

                _storyCheckpointRenderers[index].sharedMaterial = _reachedCheckpointMaterial;
            }

            if (index >= 0 && index < _checkpointArchMaterials.Count && _checkpointArchMaterials[index] != null)
            {
                Color emerald = new Color(0.18f, 0.96f, 0.54f, 0.45f);
                Material archMat = _checkpointArchMaterials[index];
                archMat.color = emerald;
                if (archMat.HasProperty(TacticalShaderIds.TeamColor)) archMat.SetColor(TacticalShaderIds.TeamColor, emerald);
                if (archMat.HasProperty(TacticalShaderIds.BaseColor)) archMat.SetColor(TacticalShaderIds.BaseColor, emerald);
            }

            if (_mode == GameMode.Story)
            {
                Level1Sector sector = TacticalArenaLightingHelper.MapStorySectorIndexToLighting(index + 1);
                if (_atmosphereTransitioner != null)
                {
                    _atmosphereTransitioner.TransitionToSector(sector, Level1AtmosphereTransitioner.DefaultTransitionDurationSec);
                }
                else
                {
                    Light dirLight = UnityEngine.Object.FindFirstObjectByType<Light>();
                    TacticalArenaLightingHelper.ApplyLevel1SectorLighting(sector, dirLight);
                }

                if (_storyMissionIndex == 0 && _encounterDirector != null)
                {
                    _encounterDirector.SpawnSectorWave(index + 2, SpawnStagedStoryBot, CountLiveBots, RecycleDeadOrOldestBot);
                }

                if (index >= 4 && _dropshipProp != null)
                {
                    _dropshipProp.ActivateExtractionFinale();
                }
            }
        }

        public Bounds GetCapturePointBounds(int index)
        {
            if (_mapDefinition != null && _mapDefinition.TryGetCapturePointBounds(_layout, index, out Bounds mapBounds))
            {
                return mapBounds;
            }

            Vector3 center = (index >= 0 && index < _capturePoints.Count) ? _capturePoints[index] : Vector3.zero;
            return new Bounds(center, new Vector3(8f, 4f, 8f));
        }

        private void SpawnParticipants()
        {
            DemoteExistingSceneCameras();
            _nextSlotId = 1;

            if (_mode == GameMode.Story && _storyMissionIndex == 0)
            {
                _encounterDirector = new Level1EncounterDirector();
                _encounterDirector.SpawnInitialWaves(SpawnStagedStoryBot, CountLiveBots, RecycleDeadOrOldestBot);
            }
            else if (_mode == GameMode.Story)
            {
                for (int i = 0; i < _storyAmbushPositions.Count; i++)
                {
                    AddBot("BOT_" + (i + 1), _storyAmbushPositions[i], TeamId.Bravo, i, slotId: _nextSlotId++);
                }
            }
            else
            {
                // B10: Spawn loop driven by layout PlayerCount / TeamSize (Core 8/4, Full 12/6, Warfront 16/8).
                GameModeConfig cfg = _modeConfig.PlayerCount > 0 ? _modeConfig : GameModeConfig.ForModeAndLayout(_mode, _layout);
                int botCount = Mathf.Max(0, cfg.PlayerCount - 1);
                int alphaBots = _mode == GameMode.FreeForAll ? 0 : Mathf.Max(0, cfg.TeamSize - 1);

                for (int i = 0; i < botCount; i++)
                {
                    int slotId = i + 1;
                    TeamId team = (_mode == GameMode.FreeForAll)
                        ? TeamId.Bravo
                        : (i < alphaBots ? TeamId.Alpha : TeamId.Bravo);

                    List<Vector3> spawns = _mode == GameMode.FreeForAll && _ffaSpawns.Count > 0
                        ? _ffaSpawns
                        : (team == TeamId.Alpha ? _alphaSpawns : _bravoSpawns);
                    Vector3 position = spawns.Count > 0 ? spawns[i % spawns.Count] : Vector3.zero;
                    position.z += team == TeamId.Alpha ? 2.5f : -2.5f;

                    AddBot("BOT_" + slotId, position, team, i, slotId: slotId);
                }
                _nextSlotId = cfg.PlayerCount;
            }

            Vector3 playerSpawn = _alphaSpawns.Count > 0 ? _alphaSpawns[0] : new Vector3(-24f, 0.5f, -24f);
            GameObject localPlayer = new GameObject(
                "Local_Player",
                typeof(CharacterController),
                typeof(ArenaFirstPersonController),
                typeof(ArenaTraversalController));
            localPlayer.transform.position = playerSpawn;

            string selectedOperator = PlayerPrefs.GetString(StudioBootstrap.SelectedOperatorPrefKey, "op_vanguard");
            OperatorCharacterInstance localAvatar = OperatorViewLoader.SpawnOperator(
                _operators,
                selectedOperator,
                TeamAffiliation.Alpha,
                worldPosition: playerSpawn);
            localAvatar.transform.SetParent(localPlayer.transform, worldPositionStays: false);
            localAvatar.transform.localPosition = Vector3.zero;
            localAvatar.transform.localRotation = Quaternion.identity;
            SetLayerRecursively(localAvatar.gameObject, 8);
            ArenaFirstPersonController controller = localPlayer.GetComponent<ArenaFirstPersonController>();
            MapMinimapOverlay minimap = FindFirstObjectByType<MapMinimapOverlay>();
            if (minimap != null)
            {
                minimap.SetPlayerTransform(localPlayer.transform);
            }
            controller.SlotId = 0;
            if (controller.ViewCamera != null)
            {
                controller.ViewCamera.cullingMask &= ~(1 << 8);
            }
        }

        private int SpawnStagedStoryBot(int sectorIndex, Vector3 pos, BotArchetypeSpec archetype)
        {
            _totalBotSpawnSerial++;
            string name = $"BOT_S{sectorIndex + 1}_{archetype.RoleLabel}_{_totalBotSpawnSerial}";
            AddBot(name, pos, TeamId.Bravo, _totalBotSpawnSerial, archetype.OperatorId, archetype.WeaponId);
            return _totalBotSpawnSerial;
        }

        private int CountLiveBots()
        {
            int alive = 0;
            for (int i = 0; i < _bots.Count; i++)
            {
                if (_bots[i].Instance == null) continue;
                BotCombatant c = i < _botNav.Count ? _botNav[i].Combatant : null;
                if (c == null || c.IsAlive)
                {
                    alive++;
                }
            }
            return alive;
        }

        private void RecycleDeadOrOldestBot()
        {
            int victimIdx = -1;
            for (int i = 0; i < _bots.Count; i++)
            {
                BotCombatant c = i < _botNav.Count ? _botNav[i].Combatant : null;
                if (_bots[i].Instance != null && c != null && !c.IsAlive)
                {
                    victimIdx = i;
                    break;
                }
            }

            if (victimIdx < 0 && _bots.Count > 0)
            {
                victimIdx = 0;
            }

            if (victimIdx >= 0)
            {
                if (_bots[victimIdx].Instance != null)
                {
                    Destroy(_bots[victimIdx].Instance);
                }
                _bots.RemoveAt(victimIdx);
                if (victimIdx < _botNav.Count)
                {
                    _botNav.RemoveAt(victimIdx);
                }
            }
        }

        public int CountLiveBotsByTeam(TeamId team)
        {
            int alive = 0;
            for (int i = 0; i < _bots.Count; i++)
            {
                if (_bots[i].Instance == null || _bots[i].Team != team) continue;
                BotCombatant c = i < _botNav.Count ? _botNav[i].Combatant : null;
                if (c == null || c.IsAlive)
                {
                    alive++;
                }
            }
            return alive;
        }

        public int SpawnArmouryAllies()
        {
            if (_encounterDirector == null)
            {
                _encounterDirector = new Level1EncounterDirector();
            }

            return _encounterDirector.SpawnArmouryAllies(
                _armouryCenter,
                (pos, spec) =>
                {
                    int serial = _totalBotSpawnSerial++;
                    AddBot($"AlphaAlly_{serial}_{spec.RoleLabel}", pos, TeamId.Alpha, serial, spec.OperatorId, spec.WeaponId);
                },
                CountLiveBots);
        }

        public int SpawnOnslaughtWave(int waveIndex)
        {
            if (_encounterDirector == null)
            {
                _encounterDirector = new Level1EncounterDirector();
            }

            int liveAllies = CountLiveBotsByTeam(TeamId.Alpha);
            int liveEnemies = CountLiveBotsByTeam(TeamId.Bravo);
            return _encounterDirector.SpawnOnslaughtWave(
                _armouryCenter,
                waveIndex,
                liveAllies,
                liveEnemies,
                (pos, spec) =>
                {
                    int serial = _totalBotSpawnSerial++;
                    AddBot($"Onslaught_{waveIndex}_{serial}_{spec.RoleLabel}", pos, TeamId.Bravo, serial, spec.OperatorId, spec.WeaponId);
                });
        }

        public int SpawnLevel2Wave(Vector3 anchor, int count, int waveIndex)
        {
            if (_level2EncounterDirector == null)
            {
                _level2EncounterDirector = new Level2EncounterDirector();
            }

            int liveEnemies = CountLiveBotsByTeam(TeamId.Bravo);
            return _level2EncounterDirector.SpawnWaveAroundAnchor(
                anchor,
                count,
                waveIndex,
                liveEnemies,
                (pos, spec) =>
                {
                    int serial = _totalBotSpawnSerial++;
                    AddBot($"L2Wave_{waveIndex}_{serial}_{spec.RoleLabel}", pos, TeamId.Bravo, serial, spec.OperatorId, spec.WeaponId);
                });
        }

        public int SpawnLevel2Act2Wave(Vector3 concourseCenter, int waveIndex)
        {
            if (_level2EncounterDirector == null)
            {
                _level2EncounterDirector = new Level2EncounterDirector();
            }

            int liveEnemies = CountLiveBotsByTeam(TeamId.Bravo);
            return _level2EncounterDirector.SpawnAct2ConcourseWave(
                concourseCenter,
                waveIndex,
                liveEnemies,
                (pos, spec) =>
                {
                    int serial = _totalBotSpawnSerial++;
                    AddBot($"L2Act2_{waveIndex}_{serial}_{spec.RoleLabel}", pos, TeamId.Bravo, serial, spec.OperatorId, spec.WeaponId);
                });
        }

        public int SpawnLevel2ExtractionWave(Vector3 liftPos, int waveIndex)
        {
            if (_level2EncounterDirector == null)
            {
                _level2EncounterDirector = new Level2EncounterDirector();
            }

            int liveEnemies = CountLiveBotsByTeam(TeamId.Bravo);
            return _level2EncounterDirector.SpawnExtractionHoldWave(
                liftPos,
                waveIndex,
                liveEnemies,
                (pos, spec) =>
                {
                    int serial = _totalBotSpawnSerial++;
                    AddBot($"L2Extract_{waveIndex}_{serial}_{spec.RoleLabel}", pos, TeamId.Bravo, serial, spec.OperatorId, spec.WeaponId);
                });
        }

        public int SpawnLevel3Skirmish(IReadOnlyList<Vector3> ambushPositions, int maxCount)
        {
            if (_level3EncounterDirector == null)
            {
                _level3EncounterDirector = new Level3EncounterDirector();
            }

            int liveEnemies = CountLiveBotsByTeam(TeamId.Bravo);
            return _level3EncounterDirector.SpawnZoneSkirmish(
                ambushPositions,
                maxCount,
                liveEnemies,
                (pos, spec) =>
                {
                    int serial = _totalBotSpawnSerial++;
                    AddBot($"L3Skirmish_{serial}_{spec.RoleLabel}", pos, TeamId.Bravo, serial, spec.OperatorId, spec.WeaponId);
                });
        }

        public int SpawnLevel3Wave(int waveNumber, Vector3 genAlphaPos, Vector3 genBetaPos)
        {
            if (_level3EncounterDirector == null)
            {
                _level3EncounterDirector = new Level3EncounterDirector();
            }

            int liveEnemies = CountLiveBotsByTeam(TeamId.Bravo);
            return _level3EncounterDirector.SpawnBastionWave(
                waveNumber,
                genAlphaPos,
                genBetaPos,
                liveEnemies,
                (pos, spec) =>
                {
                    int serial = _totalBotSpawnSerial++;
                    AddBot($"L3Wave{waveNumber}_{serial}_{spec.RoleLabel}", pos, TeamId.Bravo, serial, spec.OperatorId, spec.WeaponId);
                });
        }

        public void UnlockArmouryDoorsForSealing(System.Action<ArenaDoor> onDoorSealed)
        {
            for (int i = 0; i < _armouryDoors.Count; i++)
            {
                ArenaDoor door = _armouryDoors[i];
                if (door == null) continue;
                door.CanBeSealed = true;
                if (onDoorSealed != null)
                {
                    door.OnSealed -= onDoorSealed;
                    door.OnSealed += onDoorSealed;
                }
            }
        }

        public void ResetArmouryDoors()
        {
            for (int i = 0; i < _armouryDoors.Count; i++)
            {
                if (_armouryDoors[i] != null)
                {
                    _armouryDoors[i].ResetSealState();
                }
            }
        }

        private void AddBot(
            string name,
            Vector3 position,
            TeamId team,
            int botIndex,
            string operatorIdOverride = null,
            string weaponIdOverride = null,
            int slotId = -1)
        {
            int assignedSlotId = slotId >= 0 ? slotId : _nextSlotId++;
            GameObject botObj = CreateBot(name, position, team, botIndex, operatorIdOverride, weaponIdOverride, assignedSlotId);
            var runtime = new BotRuntime(botObj, team, assignedSlotId);

            NavMeshAgent agent = null;
            if (NavMesh.SamplePosition(botObj.transform.position, out NavMeshHit navHit, 2.5f, NavMesh.AllAreas))
            {
                if (!botObj.TryGetComponent(out agent))
                {
                    agent = botObj.AddComponent<NavMeshAgent>();
                }
                agent.speed = botMoveSpeed;
                agent.angularSpeed = 360f;
                agent.acceleration = 16f;
                agent.stoppingDistance = 1.5f;
                agent.radius = 0.34f;
                agent.height = 1.8f;
                agent.Warp(navHit.position);
            }

            _bots.Add(runtime);
            _botNav.Add(new BotNavState
            {
                Combatant = botObj.GetComponent<BotCombatant>(),
                Agent = agent,
                WaypointIndex = botIndex % Mathf.Max(1, _patrolWaypoints.Count),
                RetargetAt = Time.time + Random.Range(1.5f, 4.0f),
                SectorAnchor = botObj.transform.position,
                LastStuckCheckPos = botObj.transform.position,
                StuckTimer = 0f
            });
        }

        private GameObject CreateBot(
            string name,
            Vector3 position,
            TeamId team,
            int botIndex,
            string operatorIdOverride = null,
            string weaponIdOverride = null,
            int slotId = -1)
        {
            Vector3 groundedPosition = ResolveSafeSpawnPosition(position, MaxWalkableY, MinWalkableY);
            TeamAffiliation affiliation = team == TeamId.Alpha ? TeamAffiliation.Alpha : TeamAffiliation.Bravo;
            string requestedOp = !string.IsNullOrEmpty(operatorIdOverride)
                ? operatorIdOverride
                : (team == TeamId.Bravo ? "op_mercenary" : "op_aegis");

            System.Func<string, GameObject> customResolver = null;
            string catalogOpId = requestedOp;
            if (string.Equals(requestedOp, "op_proxy", System.StringComparison.OrdinalIgnoreCase))
            {
                catalogOpId = "op_mercenary";
                customResolver = _ => Resources.Load<GameObject>("Operators/op_proxy");
            }
            else if (!_operators.TryGet(catalogOpId, out _))
            {
                catalogOpId = "op_mercenary";
            }

            OperatorCharacterInstance character = OperatorViewLoader.SpawnOperator(
                _operators,
                catalogOpId,
                affiliation,
                worldPosition: groundedPosition,
                customPrefabResolver: customResolver);
            GameObject bot = character.gameObject;
            bot.name = name;

            float scaleY = Mathf.Max(0.01f, Mathf.Abs(bot.transform.localScale.y));
            float scaleXZ = Mathf.Max(0.01f, Mathf.Max(Mathf.Abs(bot.transform.localScale.x), Mathf.Abs(bot.transform.localScale.z)));
            CapsuleCollider hitbox = bot.AddComponent<CapsuleCollider>();
            hitbox.height = 1.8f / scaleY;
            hitbox.radius = 0.34f / scaleXZ;
            hitbox.center = new Vector3(0f, 0.9f / scaleY, 0f);

            string weaponId = !string.IsNullOrEmpty(weaponIdOverride)
                ? weaponIdOverride
                : BotWeaponIds[botIndex % BotWeaponIds.Length];

            BotCombatant combatant = bot.AddComponent<BotCombatant>();
            combatant.Initialize(slotId, team, groundedPosition, weaponId);

            Transform muzzle = AttachBotWeapon(bot, weaponId);
            combatant.SetMuzzleTransform(muzzle);
            return bot;
        }

        public const float MaxWalkableSurfaceY = 13.5f;
        public const float DefaultMinWalkableSurfaceY = -5.5f;
        public const float MaxBotStepHeight = 1.25f;

        public static Vector3 GroundBotPosition(Vector3 position)
        {
            return GroundBotPosition(position, MaxWalkableSurfaceY, DefaultMinWalkableSurfaceY, out _);
        }

        public static Vector3 GroundBotPosition(Vector3 position, out bool hasSurface)
        {
            return GroundBotPosition(position, MaxWalkableSurfaceY, DefaultMinWalkableSurfaceY, out hasSurface);
        }

        public static Vector3 GroundBotPosition(
            Vector3 position,
            float maxWalkableY,
            float minWalkableY,
            out bool hasSurface)
        {
            Vector3 rayOrigin = position + Vector3.up * 2.5f;
            if (rayOrigin.y > maxWalkableY)
            {
                rayOrigin.y = maxWalkableY;
            }

            float rayLength = Mathf.Max(8.0f, (rayOrigin.y - minWalkableY) + 2.0f);
            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, rayLength, ~0, QueryTriggerInteraction.Ignore);
            if (hits != null && hits.Length > 0)
            {
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                for (int i = 0; i < hits.Length; i++)
                {
                    if (IsValidWalkableHit(hits[i], maxWalkableY, minWalkableY))
                    {
                        hasSurface = true;
                        return new Vector3(position.x, hits[i].point.y, position.z);
                    }
                }
            }

            hasSurface = false;
            return position;
        }

        public static Vector3 ResolveSafeSpawnPosition(Vector3 requestedPosition)
        {
            return ResolveSafeSpawnPosition(requestedPosition, MaxWalkableSurfaceY, DefaultMinWalkableSurfaceY);
        }

        public static Vector3 ResolveSafeSpawnPosition(
            Vector3 requestedPosition,
            float maxWalkableY,
            float minWalkableY)
        {
            Vector3 grounded = GroundBotPosition(requestedPosition, maxWalkableY, minWalkableY, out bool hasSurface);
            if (hasSurface
                && Mathf.Abs(grounded.y - requestedPosition.y) <= 2.5f
                && grounded.y < maxWalkableY
                && grounded.y >= minWalkableY)
            {
                return grounded;
            }

            // B3: Dynamic ceiling-to-floor ray derived from MapDefinition bounds instead of hard-coded 12.5m / 18m.
            float highOriginY = maxWalkableY - 1.0f;
            float fallbackRayLength = Mathf.Max(1.0f, (highOriginY - minWalkableY) + 1.0f);
            Vector3 highOrigin = new Vector3(requestedPosition.x, highOriginY, requestedPosition.z);
            RaycastHit[] hits = Physics.RaycastAll(highOrigin, Vector3.down, fallbackRayLength, ~0, QueryTriggerInteraction.Ignore);
            if (hits != null && hits.Length > 0)
            {
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                for (int i = 0; i < hits.Length; i++)
                {
                    if (IsValidWalkableHit(hits[i], maxWalkableY, minWalkableY))
                    {
                        return new Vector3(requestedPosition.x, hits[i].point.y, requestedPosition.z);
                    }
                }
            }

            return new Vector3(requestedPosition.x, Mathf.Clamp(0f, minWalkableY, maxWalkableY), requestedPosition.z);
        }

        public static bool TryStepBotOnSurface(
            Vector3 currentPos,
            Vector3 candidateNextPos,
            float maxStepHeight,
            out Vector3 resolvedPos)
        {
            return TryStepBotOnSurface(
                currentPos,
                candidateNextPos,
                maxStepHeight,
                MaxWalkableSurfaceY,
                DefaultMinWalkableSurfaceY,
                out resolvedPos);
        }

        public static bool TryStepBotOnSurface(
            Vector3 currentPos,
            Vector3 candidateNextPos,
            float maxStepHeight,
            float maxWalkableY,
            float minWalkableY,
            out Vector3 resolvedPos)
        {
            Vector3 grounded = GroundBotPosition(candidateNextPos, maxWalkableY, minWalkableY, out bool hasSurface);
            if (!hasSurface
                || grounded.y >= maxWalkableY
                || grounded.y < minWalkableY
                || (maxStepHeight > 0f && Mathf.Abs(grounded.y - currentPos.y) > maxStepHeight))
            {
                Vector3 currentGrounded = GroundBotPosition(currentPos, maxWalkableY, minWalkableY, out bool currentHasSurface);
                resolvedPos = currentHasSurface ? currentGrounded : currentPos;
                return false;
            }

            resolvedPos = grounded;
            return true;
        }

        private static bool IsValidWalkableHit(in RaycastHit hit, float maxWalkableY, float minWalkableY)
        {
            Collider col = hit.collider;
            if (col == null || col.isTrigger)
            {
                return false;
            }

            if (hit.point.y >= maxWalkableY || hit.point.y < minWalkableY)
            {
                return false;
            }

            string colName = col.gameObject.name;
            if (IsNonWalkableStructureName(colName))
            {
                return false;
            }

            Transform root = col.transform.root;
            if (root != null)
            {
                if (root.name == "Local_Player" || root.GetComponent<BotCombatant>() != null)
                {
                    return false;
                }
                if (IsNonWalkableStructureName(root.name))
                {
                    return false;
                }
            }

            Transform parent = col.transform.parent;
            while (parent != null)
            {
                if (IsNonWalkableStructureName(parent.name))
                {
                    return false;
                }
                parent = parent.parent;
            }

            return true;
        }

        private static bool IsNonWalkableStructureName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            return name.StartsWith("L1_OverheadTruss", System.StringComparison.Ordinal)
                || name.StartsWith("L1_Roof", System.StringComparison.Ordinal)
                || name.StartsWith("L1_ExteriorVista", System.StringComparison.Ordinal);
        }

        public readonly struct BotWeaponGripSpec
        {
            public Vector3 MountLocalPos { get; }
            public Vector3 LocalEuler { get; }
            public Vector3 RightHandGripLocalPos { get; }
            public Vector3 LeftHandGripLocalPos { get; }

            public BotWeaponGripSpec(
                Vector3 mountLocalPos,
                Vector3 localEuler,
                Vector3 rightHandGripLocalPos,
                Vector3 leftHandGripLocalPos)
            {
                MountLocalPos = mountLocalPos;
                LocalEuler = localEuler;
                RightHandGripLocalPos = rightHandGripLocalPos;
                LeftHandGripLocalPos = leftHandGripLocalPos;
            }
        }

        private static readonly BotWeaponGripSpec DefaultBotWeaponGrip = new BotWeaponGripSpec(
            mountLocalPos: new Vector3(0.16f, 1.30f, 0.30f),
            localEuler: Vector3.zero,
            rightHandGripLocalPos: new Vector3(0f, -0.04f, -0.04f),
            leftHandGripLocalPos: new Vector3(0f, -0.01f, 0.24f));

        private static readonly Dictionary<string, BotWeaponGripSpec> BotWeaponGrips = new Dictionary<string, BotWeaponGripSpec>
        {
            ["wpn_ar9_pulse"] = new BotWeaponGripSpec(new Vector3(0.16f, 1.30f, 0.30f), Vector3.zero, new Vector3(0f, -0.04f, -0.04f), new Vector3(0f, -0.01f, 0.24f)),
            ["wpn_vectork_smg"] = new BotWeaponGripSpec(new Vector3(0.15f, 1.29f, 0.28f), Vector3.zero, new Vector3(0f, -0.04f, -0.04f), new Vector3(0f, -0.01f, 0.18f)),
            ["wpn_breacher12_shotgun"] = new BotWeaponGripSpec(new Vector3(0.16f, 1.30f, 0.30f), Vector3.zero, new Vector3(0f, -0.04f, -0.04f), new Vector3(0f, -0.02f, 0.26f)),
            ["wpn_longbow_rail"] = new BotWeaponGripSpec(new Vector3(0.17f, 1.31f, 0.32f), Vector3.zero, new Vector3(0f, -0.04f, -0.04f), new Vector3(0f, -0.01f, 0.28f)),
            ["wpn_thumper_plasma"] = new BotWeaponGripSpec(new Vector3(0.16f, 1.29f, 0.29f), Vector3.zero, new Vector3(0f, -0.04f, -0.04f), new Vector3(0f, -0.03f, 0.22f)),
            ["wpn_magnum_sidearm"] = new BotWeaponGripSpec(new Vector3(0.16f, 1.32f, 0.36f), Vector3.zero, new Vector3(0f, -0.03f, 0.0f), new Vector3(0f, -0.05f, 0.04f))
        };

        public static BotWeaponGripSpec GetBotWeaponGripSpec(string weaponId)
        {
            if (!string.IsNullOrEmpty(weaponId) && BotWeaponGrips.TryGetValue(weaponId, out BotWeaponGripSpec spec))
            {
                return spec;
            }

            return DefaultBotWeaponGrip;
        }

        private static Transform AttachBotWeapon(GameObject bot, string weaponId)
        {
            GameObject weaponPrefab = Resources.Load<GameObject>("Weapons/" + weaponId);
            if (weaponPrefab == null)
            {
                return null;
            }

            BotWeaponGripSpec grip = GetBotWeaponGripSpec(weaponId);

            // Mount the weapon in front of the bot's chest/shoulder rather than parenting to an A-pose RightHand bone.
            // Animator IK (via BotAnimatorIkRelay on the Animator GameObject) pulls both hands onto the grips.
            GameObject weaponMount = new GameObject("WeaponMount");
            weaponMount.transform.SetParent(bot.transform, false);
            weaponMount.transform.localPosition = grip.MountLocalPos;
            weaponMount.transform.localRotation = Quaternion.Euler(grip.LocalEuler);
            weaponMount.transform.localScale = Vector3.one;

            GameObject weaponInstance = Instantiate(weaponPrefab, weaponMount.transform, false);
            weaponInstance.name = "BotWeapon_" + weaponId;
            weaponInstance.transform.localPosition = Vector3.zero;
            weaponInstance.transform.localRotation = Quaternion.identity;
            weaponInstance.transform.localScale = Vector3.one;

            var rightGrip = new GameObject("RightHandGrip");
            rightGrip.transform.SetParent(weaponInstance.transform, false);
            rightGrip.transform.localPosition = grip.RightHandGripLocalPos;

            var leftGrip = new GameObject("LeftHandGrip");
            leftGrip.transform.SetParent(weaponInstance.transform, false);
            leftGrip.transform.localPosition = grip.LeftHandGripLocalPos;

            Collider[] colliders = weaponInstance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }

            Transform muzzle = FindChildRecursive(weaponInstance.transform, "Muzzle");
            if (muzzle != null)
            {
                Vector3 toMuzzle = muzzle.position - weaponInstance.transform.position;
                float forwardDot = toMuzzle.sqrMagnitude > 0.0001f
                    ? Vector3.Dot(toMuzzle.normalized, bot.transform.forward)
                    : Vector3.Dot(weaponInstance.transform.forward, bot.transform.forward);
                Debug.Log($"[ArenaRuntimeBootstrap] Attached '{weaponId}' to '{bot.name}' (mount=chest, muzzleForwardDot={forwardDot:F3})");
            }

            return muzzle;
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null)
            {
                return null;
            }
            if (root.name == targetName)
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), targetName);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (Transform child in root.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private void UpdateBots()
        {
            for (int i = 0; i < _bots.Count; i++)
            {
                BotRuntime bot = _bots[i];
                if (bot.Instance == null)
                {
                    continue;
                }

                BotNavState nav = i < _botNav.Count ? _botNav[i] : null;
                if (nav != null && nav.Combatant != null && !nav.Combatant.IsAlive)
                {
                    if (bot.Animator != null && bot.HasSpeedParameter)
                    {
                        bot.Animator.SetFloat("Speed", 0f);
                    }
                    continue;
                }

                if (_mapDefinition != null && _mapDefinition.IsBelowKillVolume(bot.Instance.transform.position))
                {
                    if (nav != null && nav.Combatant != null && nav.Combatant.IsAlive)
                    {
                        nav.Combatant.ApplyDamageFromAttacker(9999f, -1);
                    }
                    continue;
                }

                Vector3 target = ResolveBotTarget(bot, nav, i);
                Vector3 toTarget = target - bot.Instance.transform.position;
                toTarget.y = 0f;

                bool arrived = toTarget.sqrMagnitude <= 4.0f;
                if (arrived && nav != null && _patrolWaypoints.Count > 0)
                {
                    nav.WaypointIndex = (nav.WaypointIndex + 1) % _patrolWaypoints.Count;
                    nav.RetargetAt = Time.time + 5.0f;
                    target = _patrolWaypoints[nav.WaypointIndex];
                    toTarget = target - bot.Instance.transform.position;
                    toTarget.y = 0f;
                }

                bool moving = toTarget.sqrMagnitude > 0.5f;
                if (nav != null && nav.Agent != null && nav.Agent.isActiveAndEnabled && nav.Agent.isOnNavMesh)
                {
                    // B2: Traverse NavMeshLinks (drops, jump pads, ladders, ziplines) smoothly.
                    if (nav.Agent.isOnOffMeshLink)
                    {
                        if (!nav.TraversingLink)
                        {
                            nav.TraversingLink = true;
                            nav.LinkStart = bot.Instance.transform.position;
                            nav.LinkEnd = nav.Agent.currentOffMeshLinkData.endPos;
                            nav.LinkElapsed = 0f;
                            nav.LinkDuration = Mathf.Clamp(Vector3.Distance(nav.LinkStart, nav.LinkEnd) / Mathf.Max(3f, botMoveSpeed * 1.6f), 0.25f, 1.25f);
                        }

                        nav.LinkElapsed += Time.deltaTime;
                        float t = Mathf.Clamp01(nav.LinkElapsed / nav.LinkDuration);
                        Vector3 pos = Vector3.Lerp(nav.LinkStart, nav.LinkEnd, t);
                        float arcHeight = Mathf.Max(0f, nav.LinkEnd.y - nav.LinkStart.y) * 0.35f + 0.6f;
                        pos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;
                        bot.Instance.transform.position = pos;

                        if (t >= 1f)
                        {
                            nav.TraversingLink = false;
                            nav.Agent.CompleteOffMeshLink();
                            nav.Agent.Warp(nav.LinkEnd);
                            nav.LastStuckCheckPos = nav.LinkEnd;
                            nav.StuckTimer = 0f;
                        }
                        continue;
                    }

                    // Stuck guard: if displacement < 0.5m for >= 2.0s, repath to next waypoint so bots never stall > 5s.
                    if (moving)
                    {
                        float movedSq = (bot.Instance.transform.position - nav.LastStuckCheckPos).sqrMagnitude;
                        if (movedSq >= 0.25f)
                        {
                            nav.LastStuckCheckPos = bot.Instance.transform.position;
                            nav.StuckTimer = 0f;
                        }
                        else
                        {
                            nav.StuckTimer += Time.deltaTime;
                            if (nav.StuckTimer >= 2.0f)
                            {
                                nav.StuckTimer = 0f;
                                nav.LastStuckCheckPos = bot.Instance.transform.position;
                                if (_patrolWaypoints.Count > 0)
                                {
                                    nav.WaypointIndex = (nav.WaypointIndex + 1) % _patrolWaypoints.Count;
                                    target = _patrolWaypoints[nav.WaypointIndex];
                                }
                                nav.RetargetAt = Time.time + 3.0f;
                                if (NavMesh.SamplePosition(bot.Instance.transform.position, out NavMeshHit recoverHit, 4.0f, NavMesh.AllAreas))
                                {
                                    nav.Agent.Warp(recoverHit.position);
                                }
                                nav.Agent.ResetPath();
                            }
                        }
                    }

                    nav.Agent.speed = botMoveSpeed;
                    nav.Agent.isStopped = !moving;
                    if (moving)
                    {
                        nav.Agent.SetDestination(target);
                    }

                    if (bot.Animator != null && bot.HasSpeedParameter)
                    {
                        bot.Animator.SetFloat("Speed", nav.Agent.velocity.magnitude);
                    }
                    continue;
                }

                if (moving)
                {
                    Vector3 currentPos = bot.Instance.transform.position;
                    Vector3 desiredDir = toTarget.normalized;
                    Vector3 steerDir = SteerAroundObstacles(currentPos, desiredDir, nav);
                    Vector3 nextPos = currentPos + steerDir * (botMoveSpeed * Time.deltaTime);

                    // B2 / B3: Clamp only to explicit MapDefinition bounds or procedural arena extents (no hard-coded 34.5m).
                    if (_hasExplicitMapBounds)
                    {
                        Bounds b = _activeMapBounds;
                        nextPos.x = Mathf.Clamp(nextPos.x, b.min.x + 1.0f, b.max.x - 1.0f);
                        nextPos.z = Mathf.Clamp(nextPos.z, b.min.z + 1.0f, b.max.z - 1.0f);
                    }
                    else
                    {
                        float halfX = Mathf.Max(1.0f, _effectiveArenaHalfSize - 1.5f);
                        float halfZ = Mathf.Max(1.0f, _effectiveArenaHalfSizeZ - 1.5f);
                        nextPos.x = Mathf.Clamp(nextPos.x, -halfX, halfX);
                        nextPos.z = Mathf.Clamp(nextPos.z, -halfZ, halfZ);
                    }

                    float maxY = MaxWalkableY;
                    float minY = MinWalkableY;
                    float stepLimit = _mapDefinition != null ? _mapDefinition.MaxBotStepHeight : 0f;
                    if (TryStepBotOnSurface(currentPos, nextPos, stepLimit, maxY, minY, out Vector3 resolvedPos))
                    {
                        bot.Instance.transform.position = resolvedPos;
                        bot.Instance.transform.rotation = Quaternion.Slerp(
                            bot.Instance.transform.rotation,
                            Quaternion.LookRotation(steerDir),
                            6f * Time.deltaTime);
                    }
                    else
                    {
                        // Ledge/cliff guard: keep bot grounded on current platform and redirect back toward anchor/next waypoint.
                        bot.Instance.transform.position = resolvedPos;
                        if (nav != null)
                        {
                            if (_patrolWaypoints.Count > 0)
                            {
                                nav.WaypointIndex = (nav.WaypointIndex + 1) % _patrolWaypoints.Count;
                                nav.RetargetAt = Time.time + 2.5f;
                            }

                            Vector3 toAnchor = nav.SectorAnchor - currentPos;
                            toAnchor.y = 0f;
                            if (toAnchor.sqrMagnitude > 0.25f)
                            {
                                bot.Instance.transform.rotation = Quaternion.Slerp(
                                    bot.Instance.transform.rotation,
                                    Quaternion.LookRotation(toAnchor.normalized),
                                    8f * Time.deltaTime);
                            }
                        }
                    }
                }

                if (bot.Animator != null && bot.HasSpeedParameter)
                {
                    bot.Animator.SetFloat("Speed", moving ? botMoveSpeed : 0f);
                }
            }
        }

        private Vector3 ResolveBotTarget(BotRuntime bot, BotNavState nav, int botIndex)
        {
            if (_mode == GameMode.Domination && _capturePoints.Count > 0)
            {
                return _capturePoints[botIndex % _capturePoints.Count];
            }

            if (_mode == GameMode.Story && _storyCheckpoints.Count > 0)
            {
                return _storyCheckpoints[botIndex % _storyCheckpoints.Count];
            }

            if (_patrolWaypoints.Count > 0 && nav != null)
            {
                if (Time.time >= nav.RetargetAt)
                {
                    nav.WaypointIndex = (nav.WaypointIndex + Random.Range(1, 4)) % _patrolWaypoints.Count;
                    nav.RetargetAt = Time.time + Random.Range(4.0f, 7.5f);
                }

                return _patrolWaypoints[nav.WaypointIndex];
            }

            return bot.Team == TeamId.Alpha
                ? (_bravoSpawns.Count > 0 ? _bravoSpawns[0] : Vector3.zero)
                : (_alphaSpawns.Count > 0 ? _alphaSpawns[0] : Vector3.zero);
        }

        private Vector3 SteerAroundObstacles(Vector3 position, Vector3 desiredDir, BotNavState nav)
        {
            Vector3 probeOrigin = position + Vector3.up * 1.0f;
            if (!Physics.SphereCast(probeOrigin, 0.35f, desiredDir, out RaycastHit hit, 2.2f))
            {
                return desiredDir;
            }

            // Do not steer away from sliding doors (they open automatically) or players/bots.
            if (hit.collider.GetComponentInParent<ArenaDoor>() != null || hit.collider.GetComponentInParent<BotCombatant>() != null)
            {
                return desiredDir;
            }

            Vector3 rightSide = Quaternion.Euler(0f, 55f, 0f) * desiredDir;
            if (!Physics.Raycast(probeOrigin, rightSide, 2.2f))
            {
                return rightSide;
            }

            Vector3 leftSide = Quaternion.Euler(0f, -55f, 0f) * desiredDir;
            if (!Physics.Raycast(probeOrigin, leftSide, 2.2f))
            {
                return leftSide;
            }

            if (nav != null && _patrolWaypoints.Count > 0)
            {
                nav.WaypointIndex = (nav.WaypointIndex + 1) % _patrolWaypoints.Count;
                nav.RetargetAt = Time.time + 3.0f;
            }

            return Quaternion.Euler(0f, 110f, 0f) * desiredDir;
        }

        private static void DemoteExistingSceneCameras()
        {
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            foreach (Camera cam in cameras)
            {
                cam.depth = -10f;
                cam.enabled = false;
                if (cam.TryGetComponent(out AudioListener listener))
                {
                    listener.enabled = false;
                }
            }
        }

        private sealed class BotNavState
        {
            public BotCombatant Combatant;
            public NavMeshAgent Agent;
            public int WaypointIndex;
            public float RetargetAt;
            public Vector3 SectorAnchor;
            public Vector3 LastStuckCheckPos;
            public float StuckTimer;
            public bool TraversingLink;
            public Vector3 LinkStart;
            public Vector3 LinkEnd;
            public float LinkElapsed;
            public float LinkDuration;
        }

        public static bool AnimatorHasFloatParameter(Animator animator, string parameterName)
        {
            if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(parameterName))
            {
                return false;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].type == AnimatorControllerParameterType.Float
                    && string.Equals(parameters[i].name, parameterName, System.StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        public readonly struct BotRuntime
        {
            public GameObject Instance { get; }
            public TeamId Team { get; }
            public int SlotId { get; }
            public Animator Animator { get; }
            public bool HasSpeedParameter { get; }

            public BotRuntime(GameObject instance, TeamId team, int slotId = -1)
            {
                Instance = instance;
                Team = team;
                SlotId = slotId;
                Animator = instance != null ? instance.GetComponentInChildren<Animator>() : null;
                HasSpeedParameter = AnimatorHasFloatParameter(Animator, "Speed");
            }
        }
    }
}
