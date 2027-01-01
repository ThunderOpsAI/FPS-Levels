using System;
using System.IO;
using FPS.Core.Match;
using FPS.Core.Meta;
using FPS.Core.Story;
using FPS.Online.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VanguardBreach.View.UI;

namespace VanguardBreach.View.Integration
{
    public sealed class ArenaMatchRuntime : MonoBehaviour
    {
        [SerializeField] private float matchDurationSec = 300f;
        [SerializeField] private int scoreLimit = 40;

        private TdmMatchEngine _tdm;
        private FreeForAllMatchEngine _ffa;
        private DominationMatchEngine _domination;
        private StoryMissionEngine _story;
        private GameMode _mode;
        private MapLayout _layout = MapLayout.Core;
        private GameModeConfig _modeConfig;
        private string _selectedMapId = "arena_foundry";
        private float _remaining;
        private float _localHealth = 100f;
        private float _respawnTimer;
        private float _localSpawnProtectionRemaining;
        private bool _softBoundaryWarningActive;
        private float _softBoundaryRemainingSec;
        private bool _tdmSidesFlipped;
        private readonly System.Collections.Generic.List<RecentDeathEvent> _recentDeaths =
            new System.Collections.Generic.List<RecentDeathEvent>(32);
        private readonly System.Collections.Generic.List<ScoredSpawnCandidate> _spawnCandidatesBuffer =
            new System.Collections.Generic.List<ScoredSpawnCandidate>(64);
        private readonly System.Collections.Generic.List<CoreVector3> _enemyPositionsBuffer =
            new System.Collections.Generic.List<CoreVector3>(16);
        private readonly System.Collections.Generic.List<CoreVector3> _allyPositionsBuffer =
            new System.Collections.Generic.List<CoreVector3>(16);
        private readonly System.Collections.Generic.List<CoreVector3> _ownedObjectivesBuffer =
            new System.Collections.Generic.List<CoreVector3>(3);
        private readonly RaycastHit[] _spawnLosHits = new RaycastHit[16];
        private string _localOperatorId = "op_vanguard";
        private string _localWeaponId = "wpn_ar9_pulse";
        private int _storyMissionIndex;
        private bool _transitioningToNextLevel;
        private TMP_Text _hudText;
        private TMP_Text _healthText;
        private TMP_Text _hitMarkerText;
        private float _hitMarkerTimer;
        private UnityEngine.UI.Image _healthBarFill;
        private UnityEngine.UI.Image _damageFlashOverlay;
        private float _damageFlashAlpha;
        private GameObject _fallbackCanvasGo;
        private bool _hasTdmDirector;
        private Level1SectorHudController _sectorHud;
        private int _lastPresentedSector = -1;
        private MatchTelemetryBuffer _telemetry;
        private PlayerProgressionService _progression;
        private bool _level1MasteredOrAwarded;
        private bool _matchWeaponXpAwarded;
        private Level1ArmourySiegeState _armourySiege;
        private Level2SignalBlackoutState _level2State;
        private bool _level2ActorsBound;
        private float _level2WaveTimer;
        private int _level2WaveIndex;
        private float _level2ToastTimer;
        private string _level2ToastMessage = string.Empty;
        private ArmouryLoadoutOverlay _armouryLoadoutOverlay;
        private MissionDebriefOverlay _missionDebriefOverlay;
        private CombatHudView _combatHudView;
        private ObjectiveWaypointOverlay _waypointOverlay;
        private bool _level1WaypointsBound;
        private bool _level2WaypointsBound;
        private Level3IronSpireState _level3State;
        private bool _level3ActorsBound;
        private float _level3WaveElapsedSec;
        private float _level3GenPressureTimer;
        private float _level3ToastTimer;
        private string _level3ToastMessage = string.Empty;
        private bool _level3WaypointsBound;
        private GameObject _level1ArmouryBeaconGo;
        private ArenaRuntimeBootstrap _cachedArena;
        private Transform _cachedPlayerTransform;
        private ArenaFirstPersonController _cachedFps;
        private ArenaEquipmentRuntime _cachedEquip;
        private ArenaTraversalController _cachedTraversal;
        private readonly MatchCombatStatsTracker _combatStats = new MatchCombatStatsTracker();
        private bool _armouryPistolLockApplied;
        private float _onslaughtWaveTimer;
        private int _onslaughtWaveIndex;

        public GameMode Mode => _mode;
        public MapLayout ActiveLayout => _layout;
        public GameModeConfig ModeConfig => _modeConfig;
        public TdmMatchEngine TdmEngine => _tdm;
        public FreeForAllMatchEngine FfaEngine => _ffa;
        public DominationMatchEngine DominationEngine => _domination;
        public bool TdmSidesFlipped => _tdmSidesFlipped;
        public float LocalSpawnProtectionRemaining => _localSpawnProtectionRemaining;
        public bool IsLocalSpawnProtected => _localSpawnProtectionRemaining > 0f;
        public bool SoftBoundaryWarningActive => _softBoundaryWarningActive;
        public float SoftBoundaryRemainingSec => _softBoundaryRemainingSec;
        public StoryMissionEngine StoryEngine => _story;
        public Level1ArmourySiegeState ArmourySiege => _armourySiege;
        public Level2SignalBlackoutState Level2State => _level2State;
        public Level3IronSpireState Level3State => _level3State;
        public MatchCombatStatsTracker CombatStats => _combatStats;

        private void Start()
        {
            int savedMode = PlayerPrefs.GetInt(StudioBootstrap.SelectedGameModePrefKey, (int)GameMode.TeamDeathmatch);
            GameMode mode = (GameMode)Mathf.Clamp(savedMode, (int)GameMode.TeamDeathmatch, (int)GameMode.Story);
            int savedLayout = PlayerPrefs.GetInt(StudioBootstrap.SelectedMapLayoutPrefKey, (int)MapLayout.Core);
            MapLayout layout = (MapLayout)Mathf.Clamp(savedLayout, (int)MapLayout.Core, (int)MapLayout.Warfront);
            string mapId = PlayerPrefs.GetString(StudioBootstrap.SelectedMapIdPrefKey, "arena_foundry");
            _localOperatorId = PlayerPrefs.GetString(StudioBootstrap.SelectedOperatorPrefKey, _localOperatorId);
            _localWeaponId = PlayerPrefs.GetString(StudioBootstrap.SelectedPrimaryWeaponPrefKey, _localWeaponId);

            InitializeForModeAndLayout(mode, layout, mapId);
            CreateHud();
        }

        public void InitializeForModeAndLayout(GameMode mode, MapLayout layout, string arenaId = "arena_foundry")
        {
            _mode = mode;
            _layout = GameModeConfig.IsLayoutSupportedForMode(mode, layout) ? layout : MapLayout.Full;
            _selectedMapId = string.IsNullOrEmpty(arenaId) ? "arena_foundry" : arenaId;
            _modeConfig = GameModeConfig.ForModeAndLayout(_mode, _layout);
            matchDurationSec = _modeConfig.MatchDurationSec;
            scoreLimit = _modeConfig.ScoreLimit;
            _remaining = matchDurationSec;
            _localHealth = 100f;
            _localSpawnProtectionRemaining = 0f;
            _tdmSidesFlipped = false;
            _recentDeaths.Clear();

            _tdm = null;
            _ffa = null;
            _domination = null;
            _story = null;

            switch (_mode)
            {
                case GameMode.Story:
                    StoryMissionRegistry storyRegistry = LoadStoryRegistryOrDefault();
                    var missions = storyRegistry.GetAll();
                    _storyMissionIndex = Mathf.Clamp(
                        PlayerPrefs.GetInt(StudioBootstrap.SelectedStoryMissionIndexPrefKey, 0),
                        0,
                        Mathf.Max(0, missions.Count - 1));
                    StoryMissionDefinition mission = missions[_storyMissionIndex];
                    _story = new StoryMissionEngine();
                    _story.StartMission(mission, StoryDifficulty.Standard);
                    if (_storyMissionIndex == 0)
                    {
                        _telemetry = new MatchTelemetryBuffer();
                        _progression = new PlayerProgressionService();
                        _armourySiege = new Level1ArmourySiegeState();
                    }
                    else if (_storyMissionIndex == 1)
                    {
                        _level2State = new Level2SignalBlackoutState();
                        _level2ActorsBound = false;
                        _level2WaveIndex = 0;
                        _level2WaveTimer = 8f;
                    }
                    else if (_storyMissionIndex == 2)
                    {
                        _level3State = new Level3IronSpireState();
                        _level3ActorsBound = false;
                        _level3WaveElapsedSec = 0f;
                        _level3GenPressureTimer = 1.5f;
                    }
                    break;
                case GameMode.FreeForAll:
                    _ffa = new FreeForAllMatchEngine(_modeConfig);
                    for (int i = 0; i < _ffa.SlotCount; i++)
                    {
                        _ffa.AssignSlot(
                            i,
                            i == 0 ? CombatantType.Human : CombatantType.Bot,
                            i == 0 ? "local_player" : "bot_" + i,
                            i == 0 ? "PlayerOne" : "BOT-" + i,
                            i == 0 ? _localOperatorId : "op_vanguard",
                            i == 0 ? _localWeaponId : "wpn_ar9_pulse");
                    }
                    break;
                case GameMode.Domination:
                    _domination = new DominationMatchEngine(_modeConfig);
                    for (int i = 0; i < _domination.SlotCount; i++)
                    {
                        TeamId team = i < _modeConfig.TeamSize ? TeamId.Alpha : TeamId.Bravo;
                        _domination.AssignSlot(
                            i,
                            team,
                            i == 0 ? CombatantType.Human : CombatantType.Bot,
                            i == 0 ? "local_player" : "bot_" + i,
                            i == 0 ? "PlayerOne" : "BOT-" + i,
                            i == 0 ? _localOperatorId : "op_aegis",
                            i == 0 ? _localWeaponId : "wpn_ar9_pulse");
                    }
                    break;
                default:
                    _tdm = new TdmMatchEngine("match_offline_tdm", _selectedMapId, _layout, 8);
                    for (int i = 0; i < _tdm.SlotCount; i++)
                    {
                        TeamId team = i < _tdm.TeamSize ? TeamId.Alpha : TeamId.Bravo;
                        _tdm.AssignSlot(i, team, i == 0 ? CombatantType.Human : CombatantType.Bot,
                            i == 0 ? "local_player" : "bot_" + i,
                            i == 0 ? "PlayerOne" : "BOT-" + i,
                            i == 0 ? _localOperatorId : "op_aegis",
                            i == 0 ? _localWeaponId : "wpn_ar9_pulse");
                    }
                    _tdm.StartMatch(_modeConfig);
                    break;
            }
        }

        private static StoryMissionRegistry LoadStoryRegistryOrDefault()
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, StoryMissionRegistry.DefaultCatalogRelativePath);
            if (!string.IsNullOrEmpty(fullPath) && !fullPath.Contains("://") && File.Exists(fullPath))
            {
                try
                {
                    return StoryMissionRegistry.LoadFromFile(fullPath);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[ArenaMatchRuntime] Failed to parse '{fullPath}', using default story catalog: {ex.Message}");
                }
            }

            return StoryMissionRegistry.CreateDefault();
        }

        private void Update()
        {
            _remaining = Mathf.Max(0f, _remaining - Time.deltaTime);

            if (_tdm != null)
            {
                _tdm.Tick(Time.deltaTime);
                if (_tdm.Phase == MatchPhase.Completed && !_matchWeaponXpAwarded)
                {
                    AwardMatchCompletionWeaponXp(_tdm.WinnerTeam == TeamId.Alpha);
                }
            }

            if (_ffa != null && (_ffa.IsComplete || _remaining <= 0f) && !_matchWeaponXpAwarded)
            {
                bool wonFfa = _ffa.IsComplete
                    ? _ffa.WinnerSlot == 0
                    : IsLocalPlayerFfaLeader();
                AwardMatchCompletionWeaponXp(wonFfa);
            }

            if (_domination != null)
            {
                var arena = UnityEngine.Object.FindFirstObjectByType<ArenaRuntimeBootstrap>();
                if (arena != null)
                {
                    ApplyDominationPointOwnership(arena);
                }
                _domination.Tick(Time.deltaTime);
                if ((_domination.IsComplete || _remaining <= 0f) && !_matchWeaponXpAwarded)
                {
                    bool wonDomination = _domination.IsComplete
                        ? _domination.WinnerTeam == TeamId.Alpha
                        : _domination.AlphaScore > _domination.BravoScore;
                    AwardMatchCompletionWeaponXp(wonDomination);
                }
            }

            if (_story != null)
            {
                _story.Tick(Time.deltaTime);
                var arena = UnityEngine.Object.FindFirstObjectByType<ArenaRuntimeBootstrap>();
                if (arena != null)
                {
                    UpdateStoryCheckpoints(arena);
                    if (_armourySiege != null)
                    {
                        UpdateArmourySiege(arena);
                    }
                    if (_level2State != null)
                    {
                        UpdateLevel2Mission(arena);
                    }
                    if (_level3State != null)
                    {
                        UpdateLevel3Mission(arena);
                    }
                }
                if (_remaining <= 0f && _story.Status == StoryMissionStatus.InProgress)
                {
                    _story.FailMission();
                }
                if (_story.Status == StoryMissionStatus.Completed && !_matchWeaponXpAwarded)
                {
                    AwardMatchCompletionWeaponXp(won: true);
                }
            }

            if (_story != null && _story.Status == StoryMissionStatus.Completed && _storyMissionIndex == 0 && !_transitioningToNextLevel)
            {
                if (!_level1MasteredOrAwarded && _telemetry != null && _progression != null)
                {
                    _level1MasteredOrAwarded = true;
                    string missionId = _story.ActiveMission.Id;
                    _telemetry.TrackMissionTraversalSummary(missionId, _story.ElapsedSeconds);
                    SinglePlayerTraversalTelemetry snapshot = _telemetry.GetMissionTraversalSnapshot(missionId);
                    _progression.ApplySinglePlayerTraversalMastery(snapshot);
                }

                if (Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame)
                {
                    _transitioningToNextLevel = true;
                    PlayerPrefs.SetInt(StudioBootstrap.SelectedStoryMissionIndexPrefKey, 1);
                    PlayerPrefs.Save();
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    CutsceneOverlayPlayer.Play(
                        "level_2.mp4",
                        "MISSION 02: SIGNAL BLACKOUT",
                        "INFILTRATE RELAY ARRAY 09  //  SABOTAGE 3 UPLINK NODES",
                        startMutedForAutoplay: Application.platform == RuntimePlatform.WebGLPlayer,
                        onComplete: () => SceneTransitionDirector.LoadScene(
                            "MainScene",
                            "MISSION 02: SIGNAL BLACKOUT",
                            "RELAY ARRAY 09  //  SABOTAGE 3 UPLINK NODES"));
                    return;
                }
            }

            if (Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                SceneTransitionDirector.LoadScene("Boot", "RETURNING TO HANGAR HUB", "VANGUARD COMMAND  //  2046");
                return;
            }

            if (_localSpawnProtectionRemaining > 0f)
            {
                _localSpawnProtectionRemaining = Mathf.Max(0f, _localSpawnProtectionRemaining - Time.deltaTime);
            }

            if (_cachedArena == null)
            {
                _cachedArena = UnityEngine.Object.FindFirstObjectByType<ArenaRuntimeBootstrap>();
            }
            if (_cachedArena != null && _cachedArena.ActiveMapDefinition != null && _localHealth > 0f)
            {
                Transform playerTr = ArenaFirstPersonController.ActivePlayerTransform;
                if (playerTr != null && playerTr.gameObject.activeInHierarchy)
                {
                    EvaluatePlayerBoundaries(_cachedArena.ActiveMapDefinition, playerTr.position, Time.deltaTime);
                }
            }

            if (_respawnTimer > 0f)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    RespawnLocalPlayer();
                }
            }

            UpdateHud();
        }

        private void UpdateArmourySiege(ArenaRuntimeBootstrap arena)
        {
            if (!_armouryPistolLockApplied && ArenaFirstPersonController.ActivePlayerTransform != null)
            {
                var ctrl = ArenaFirstPersonController.ActivePlayerTransform.GetComponent<ArenaFirstPersonController>();
                if (ctrl != null)
                {
                    ctrl.SetPistolOnlyMode(true);
                    _armouryPistolLockApplied = true;
                }
            }

            if (_armourySiege.Phase == Level1ArmourySiegePhase.RouteToArmoury
                && ArenaFirstPersonController.ActivePlayerTransform != null)
            {
                float dist = Vector3.Distance(ArenaFirstPersonController.ActivePlayerTransform.position, arena.ArmouryCenter);
                if (dist <= 8f && _armourySiege.EnterArmoury())
                {
                    CutsceneOverlayPlayer.Play(
                        "story01_armoury_reunion.mp4",
                        "ARMOURY REUNION",
                        "Squad regrouped. Gear up before the enemy offensive hits.",
                        startMutedForAutoplay: true,
                        onComplete: OnArmouryCutsceneFinished);
                }
            }
            else if (_armourySiege.Phase == Level1ArmourySiegePhase.OnslaughtHold)
            {
                bool transitionedToSeal = _armourySiege.TickOnslaught(Time.deltaTime);
                _onslaughtWaveTimer -= Time.deltaTime;
                if (!transitionedToSeal && _onslaughtWaveTimer <= 0f)
                {
                    _onslaughtWaveTimer = 10f;
                    _onslaughtWaveIndex++;
                    arena.SpawnOnslaughtWave(_onslaughtWaveIndex);
                }

                if (transitionedToSeal)
                {
                    arena.UnlockArmouryDoorsForSealing(OnArmouryDoorSealed);
                }
            }
        }

        private void OnArmouryCutsceneFinished()
        {
            if (_armourySiege == null || !_armourySiege.FinishCutscene())
            {
                return;
            }

            if (_armouryLoadoutOverlay == null)
            {
                _armouryLoadoutOverlay = gameObject.AddComponent<ArmouryLoadoutOverlay>();
            }

            _armouryLoadoutOverlay.Show(
                new FPS.Core.Catalog.DefaultCatalogRegistry(),
                PlayerProfileStore.Load(),
                OnArmouryLoadoutDeployed);
        }

        private void OnArmouryLoadoutDeployed(ArmouryLoadoutOverlay.LoadoutSelection selection)
        {
            if (_armourySiege == null || !_armourySiege.ConfirmLoadoutAndStartOnslaught())
            {
                return;
            }

            if (ArenaFirstPersonController.ActivePlayerTransform != null)
            {
                var ctrl = ArenaFirstPersonController.ActivePlayerTransform.GetComponent<ArenaFirstPersonController>();
                ctrl?.ApplyRuntimeLoadout(
                    selection.PrimaryWeaponId,
                    selection.SidearmWeaponId,
                    selection.MeleeId,
                    selection.GrenadeId,
                    selection.TacticalId,
                    selection.SelectedAttachmentIds);
            }

            var arena = UnityEngine.Object.FindFirstObjectByType<ArenaRuntimeBootstrap>();
            if (arena != null)
            {
                arena.SpawnArmouryAllies();
                _onslaughtWaveIndex = 0;
                _onslaughtWaveTimer = 10f;
                arena.SpawnOnslaughtWave(0);
            }
        }

        private void OnArmouryDoorSealed(ArenaDoor door)
        {
            if (_armourySiege == null || !_armourySiege.RecordDoorSealed())
            {
                return;
            }

            if (_armourySiege.Phase == Level1ArmourySiegePhase.OutroCutscene)
            {
                if (!_matchWeaponXpAwarded)
                {
                    AwardMatchCompletionWeaponXp(won: true);
                }

                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                CutsceneOverlayPlayer.Play(
                    "level_1_outro.mp4",
                    "ARMOURY SEALED // EXTRACTION SIGNAL",
                    "Both blast doors locked. Enemy offensive halted. Stand by for mission debrief.",
                    startMutedForAutoplay: Application.platform == RuntimePlatform.WebGLPlayer,
                    onComplete: OnLevel1OutroFinished);
            }
        }

        private void OnLevel1OutroFinished()
        {
            if (_armourySiege == null || !_armourySiege.FinishOutroCutscene())
            {
                return;
            }

            if (_missionDebriefOverlay == null)
            {
                _missionDebriefOverlay = gameObject.AddComponent<MissionDebriefOverlay>();
            }

            float missionTime = _story != null ? _story.ElapsedSeconds : Time.timeSinceLevelLoad;
            MissionDebriefStats stats = _combatStats.BuildSnapshot(missionTime);
            _missionDebriefOverlay.Show(stats, OnMissionDebriefContinue);
        }

        private void OnMissionDebriefContinue()
        {
            if (_armourySiege == null || !_armourySiege.ContinueFromDebrief())
            {
                return;
            }

            _transitioningToNextLevel = true;
            PlayerPrefs.SetInt(StudioBootstrap.SelectedStoryMissionIndexPrefKey, 1);
            PlayerPrefs.Save();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            CutsceneOverlayPlayer.Play(
                "level_2_intro.mp4",
                "MISSION 02: SIGNAL BLACKOUT",
                "INFILTRATE RELAY ARRAY 09  //  SABOTAGE 3 UPLINK NODES",
                startMutedForAutoplay: Application.platform == RuntimePlatform.WebGLPlayer,
                onComplete: OnLevel2IntroFinished);
        }

        private void OnLevel2IntroFinished()
        {
            _armourySiege?.FinishLevel2IntroCutscene();
            SceneTransitionDirector.LoadScene(
                "MainScene",
                "MISSION 02: SIGNAL BLACKOUT",
                "RELAY ARRAY 09  //  SABOTAGE 3 UPLINK NODES");
        }

        private void UpdateLevel2Mission(ArenaRuntimeBootstrap arena)
        {
            if (!_level2ActorsBound)
            {
                BindLevel2Actors(arena);
            }

            if (_level2ToastTimer > 0f)
            {
                _level2ToastTimer = Mathf.Max(0f, _level2ToastTimer - Time.deltaTime);
            }

            if (_level2State.Phase == Level2MissionPhase.OpenOrderObjectives && _level2State.IntelUploadStarted)
            {
                bool completedIntel = _level2State.TickIntelUpload(Time.deltaTime);
                _level2WaveTimer -= Time.deltaTime;
                if (!completedIntel && _level2WaveTimer <= 0f)
                {
                    _level2WaveTimer = 7.5f;
                    _level2WaveIndex++;
                    arena.SpawnLevel2Wave(new Vector3(4f, 4.8f, 44f), 3, _level2WaveIndex);
                }

                if (completedIntel)
                {
                    OnLevel2ObjectiveCompleted(arena, Level2ObjectiveId.DownloadServerIntel, "INTEL UPLOAD COMPLETE");
                    for (int i = 0; i < arena.Level2Interactables.Count; i++)
                    {
                        if (arena.Level2Interactables[i] != null && arena.Level2Interactables[i].Kind == Level2InteractableKind.IntelServer)
                        {
                            arena.Level2Interactables[i].MarkCompleted();
                        }
                    }
                }
            }
            else if (_level2State.Phase == Level2MissionPhase.Act2ClampOverride)
            {
                _level2WaveTimer -= Time.deltaTime;
                if (_level2WaveTimer <= 0f)
                {
                    _level2WaveTimer = 11f;
                    _level2WaveIndex++;
                    arena.SpawnLevel2Act2Wave(new Vector3(0f, 0f, 128f), _level2WaveIndex);
                }
            }
            else if (_level2State.Phase == Level2MissionPhase.ExtractionHold)
            {
                bool finishedHold = _level2State.TickExtractionHold(Time.deltaTime);
                _level2WaveTimer -= Time.deltaTime;
                if (!finishedHold && _level2WaveTimer <= 0f)
                {
                    _level2WaveTimer = 9f;
                    _level2WaveIndex++;
                    Vector3 holdPos = arena.Level2ExtractionLift != null
                        ? arena.Level2ExtractionLift.transform.position
                        : new Vector3(0f, 0.16f, 192.5f);
                    arena.SpawnLevel2ExtractionWave(holdPos, _level2WaveIndex);
                }

                if (finishedHold)
                {
                    TriggerLevel2OutroCutscene();
                }
            }
        }

        private void BindLevel2Actors(ArenaRuntimeBootstrap arena)
        {
            _level2ActorsBound = true;

            for (int i = 0; i < arena.Level2PowerCores.Count; i++)
            {
                Level2DestructibleCoreActor core = arena.Level2PowerCores[i];
                if (core == null) continue;
                core.SetDestroyedCallback(c =>
                {
                    if (_level2State == null) return;
                    _level2State.RecordPowerCoreDestroyed();
                    if (_level2State.IsObjectiveComplete(Level2ObjectiveId.SabotagePowerCores))
                    {
                        OnLevel2ObjectiveCompleted(arena, Level2ObjectiveId.SabotagePowerCores, "POWER CORES SABOTAGED");
                    }
                    else
                    {
                        ShowLevel2Toast($"POWER CORE DESTROYED ({_level2State.DestroyedPowerCoreCount}/{Level2SignalBlackoutState.RequiredPowerCores})");
                    }
                });
            }

            for (int i = 0; i < arena.Level2Interactables.Count; i++)
            {
                Level2InteractableObjectiveActor actor = arena.Level2Interactables[i];
                if (actor == null) continue;
                actor.SetInteractCallback(a => HandleLevel2Interactable(arena, a));
            }

            if (arena.Level2ExtractionLift != null)
            {
                arena.Level2ExtractionLift.SetInteractCallback(a => HandleLevel2Interactable(arena, a));
            }

            for (int i = 0; i < arena.Level2ResupplyTerminals.Count; i++)
            {
                Level2ResupplyTerminalActor term = arena.Level2ResupplyTerminals[i];
                if (term == null) continue;
                term.SetUseCallback(OnLevel2ResupplyTerminalUsed);
            }

            for (int i = 0; i < arena.Level2LaunchClamps.Count; i++)
            {
                Level2InteractableObjectiveActor clamp = arena.Level2LaunchClamps[i];
                if (clamp == null) continue;
                clamp.SetInteractCallback(a => HandleLevel2Interactable(arena, a));
            }

            if (arena.Level2Act2ResupplyTerminal != null)
            {
                arena.Level2Act2ResupplyTerminal.SetUseCallback(OnLevel2ResupplyTerminalUsed);
            }

            for (int i = 0; i < arena.Level2DestructibleProps.Count; i++)
            {
                Level2DestructiblePropActor prop = arena.Level2DestructibleProps[i];
                if (prop == null) continue;
                prop.SetDestroyedCallback(p => DetonateLevel2HazardBarrel(arena, p));
            }
        }

        private void DetonateLevel2HazardBarrel(ArenaRuntimeBootstrap arena, Level2DestructiblePropActor sourceProp)
        {
            if (sourceProp == null || !sourceProp.IsExplosive)
            {
                return;
            }

            Vector3 origin = sourceProp.transform.position;
            float radius = Mathf.Max(1f, sourceProp.BlastRadius);
            float maxDamage = Mathf.Max(0f, sourceProp.BlastDamage);

            // Damage nearby live bots with radial falloff
            System.Collections.Generic.IReadOnlyList<BotCombatant> bots = BotCombatant.ActiveBots;
            for (int i = 0; i < bots.Count; i++)
            {
                BotCombatant bot = bots[i];
                if (bot == null || !bot.IsAlive) continue;
                float dist = Vector3.Distance(origin, bot.transform.position);
                if (dist <= radius)
                {
                    float falloff = Mathf.Clamp01(1f - dist / radius);
                    bot.ApplyDamage(maxDamage * Mathf.Max(0.25f, falloff), true, false);
                }
            }

            // Damage nearby sentry turrets
            Level1SentryTurretActor[] turrets = FindObjectsByType<Level1SentryTurretActor>(FindObjectsSortMode.None);
            for (int i = 0; i < turrets.Length; i++)
            {
                Level1SentryTurretActor turret = turrets[i];
                if (turret == null || turret.IsDestroyed) continue;
                float dist = Vector3.Distance(origin, turret.transform.position);
                if (dist <= radius)
                {
                    float falloff = Mathf.Clamp01(1f - dist / radius);
                    turret.ApplyDamage(maxDamage * Mathf.Max(0.25f, falloff));
                }
            }

            // Damage nearby Power Cores
            for (int i = 0; i < arena.Level2PowerCores.Count; i++)
            {
                Level2DestructibleCoreActor core = arena.Level2PowerCores[i];
                if (core == null || core.IsDestroyed) continue;
                float dist = Vector3.Distance(origin, core.transform.position);
                if (dist <= radius)
                {
                    float falloff = Mathf.Clamp01(1f - dist / radius);
                    core.ApplyDamage(maxDamage * Mathf.Max(0.25f, falloff));
                }
            }

            // Chain-detonate / shatter nearby destructible props (guarded by !IsDestroyed)
            for (int i = 0; i < arena.Level2DestructibleProps.Count; i++)
            {
                Level2DestructiblePropActor other = arena.Level2DestructibleProps[i];
                if (other == null || other == sourceProp || other.IsDestroyed) continue;
                float dist = Vector3.Distance(origin, other.transform.position);
                if (dist <= radius)
                {
                    float falloff = Mathf.Clamp01(1f - dist / radius);
                    other.ApplyDamage(maxDamage * Mathf.Max(0.35f, falloff));
                }
            }

            // Apply reduced splash damage to local player if standing close
            if (ArenaFirstPersonController.ActivePlayerTransform != null)
            {
                float playerDist = Vector3.Distance(origin, ArenaFirstPersonController.ActivePlayerTransform.position);
                if (playerDist <= radius)
                {
                    float falloff = Mathf.Clamp01(1f - playerDist / radius);
                    ApplyLocalDamage(maxDamage * 0.4f * falloff);
                }
            }

            ShowLevel2Toast("HAZARD BARREL DETONATED");
        }

        private void HandleLevel2Interactable(ArenaRuntimeBootstrap arena, Level2InteractableObjectiveActor actor)
        {
            if (_level2State == null || actor == null)
            {
                return;
            }

            switch (actor.Kind)
            {
                case Level2InteractableKind.RelayJammer:
                    if (_level2State.CompleteRelayJammer())
                    {
                        actor.MarkCompleted();
                        OnLevel2ObjectiveCompleted(arena, Level2ObjectiveId.DisableRelayJammer, "RELAY JAMMER DISABLED");
                    }
                    break;
                case Level2InteractableKind.IntelServer:
                    if (_level2State.StartIntelUpload())
                    {
                        _level2WaveTimer = 5f;
                        arena.SpawnLevel2Wave(actor.transform.position, 3, ++_level2WaveIndex);
                        ShowLevel2Toast("INTEL UPLOAD STARTED — DEFEND 15s");
                    }
                    break;
                case Level2InteractableKind.ConvoyBeacon:
                    if (_level2State.SecureCargoConvoyBeacon())
                    {
                        actor.MarkCompleted();
                        OnLevel2ObjectiveCompleted(arena, Level2ObjectiveId.SecureCargoConvoy, "CONVOY BEACON SECURED");
                    }
                    break;
                case Level2InteractableKind.LaunchClamp:
                    if (_level2State.RecordLaunchClampOverridden())
                    {
                        actor.MarkCompleted();
                        arena.SpawnLevel2Act2Wave(new Vector3(0f, 0f, 128f), ++_level2WaveIndex);

                        if (_level2State.Phase == Level2MissionPhase.ExtractionReady)
                        {
                            if (arena.Level2OuterGateDoor != null)
                            {
                                arena.Level2OuterGateDoor.ResetSealState();
                                arena.Level2OuterGateDoor.AutoOpen = true;
                                arena.Level2OuterGateDoor.ToggleManual();
                            }

                            if (arena.Level2ExtractionLift != null)
                            {
                                arena.Level2ExtractionLift.SetInteractable(true);
                            }

                            ShowLevel2Toast("LAUNCH CLAMPS OVERRIDDEN — BOARD RESISTANCE TRANSPORT");
                        }
                        else
                        {
                            ShowLevel2Toast($"LAUNCH CLAMP OVERRIDDEN ({_level2State.OverriddenLaunchClampCount}/{Level2SignalBlackoutState.RequiredLaunchClamps})");
                        }
                    }
                    break;
                case Level2InteractableKind.ExtractionLift:
                    if (_level2State.ActivateExtractionLift())
                    {
                        actor.MarkCompleted();
                        _level2WaveIndex = 0;
                        _level2WaveTimer = 8f;
                        arena.SpawnLevel2ExtractionWave(actor.transform.position, 0);
                        ShowLevel2Toast("TRANSPORT BOARDING ACTIVE — HOLD RAMP 45s");
                    }
                    break;
            }
        }

        private void OnLevel2ObjectiveCompleted(ArenaRuntimeBootstrap arena, Level2ObjectiveId objectiveId, string title)
        {
            for (int i = 0; i < arena.Level2ResupplyTerminals.Count; i++)
            {
                Level2ResupplyTerminalActor term = arena.Level2ResupplyTerminals[i];
                if (term != null && term.LinkedObjectiveId == objectiveId)
                {
                    term.Unlock();
                }
            }

            ShowLevel2Toast($"{title} // RESUPPLY TERMINAL UNLOCKED");
            arena.SpawnLevel2Wave(arena.ArmouryCenter, 2, ++_level2WaveIndex);

            if (_level2State.Phase == Level2MissionPhase.Act2ClampOverride)
            {
                if (arena.Level2Act2BulkheadDoor != null)
                {
                    arena.Level2Act2BulkheadDoor.ResetSealState();
                    arena.Level2Act2BulkheadDoor.AutoOpen = true;
                    arena.Level2Act2BulkheadDoor.ToggleManual();
                }

                for (int i = 0; i < arena.Level2LaunchClamps.Count; i++)
                {
                    if (arena.Level2LaunchClamps[i] != null)
                    {
                        arena.Level2LaunchClamps[i].SetInteractable(true);
                    }
                }

                arena.Level2Act2ResupplyTerminal?.Unlock();
                _level2WaveTimer = 9f;
                arena.SpawnLevel2Act2Wave(new Vector3(0f, 0f, 128f), ++_level2WaveIndex);
                ShowLevel2Toast("ACT 1 COMPLETE — BULKHEAD OPEN // OVERRIDE LAUNCH CLAMPS");
            }
            else if (_level2State.Phase == Level2MissionPhase.ExtractionReady && arena.Level2ExtractionLift != null)
            {
                arena.Level2ExtractionLift.SetInteractable(true);
                ShowLevel2Toast("LAUNCH CLAMPS OVERRIDDEN — BOARD RESISTANCE TRANSPORT");
            }
        }

        private void OnLevel2ResupplyTerminalUsed(Level2ResupplyTerminalActor terminal)
        {
            RestoreLocalHealth(MaxAblativeHealth);
            if (_armouryLoadoutOverlay == null)
            {
                _armouryLoadoutOverlay = gameObject.AddComponent<ArmouryLoadoutOverlay>();
            }

            _armouryLoadoutOverlay.Show(
                new FPS.Core.Catalog.DefaultCatalogRegistry(),
                PlayerProfileStore.Load(),
                selection =>
                {
                    if (ArenaFirstPersonController.ActivePlayerTransform != null)
                    {
                        var ctrl = ArenaFirstPersonController.ActivePlayerTransform.GetComponent<ArenaFirstPersonController>();
                        ctrl?.ApplyRuntimeLoadout(
                            selection.PrimaryWeaponId,
                            selection.SidearmWeaponId,
                            selection.MeleeId,
                            selection.GrenadeId,
                            selection.TacticalId,
                            selection.SelectedAttachmentIds);
                    }
                    RestoreLocalHealth(MaxAblativeHealth);
                    ShowLevel2Toast("LOADOUT UPDATED // HEALTH & AMMO RESUPPLIED");
                });
        }

        private void ShowLevel2Toast(string message)
        {
            _level2ToastMessage = message;
            _level2ToastTimer = 4.5f;
        }

        private void TriggerLevel2OutroCutscene()
        {
            if (!_matchWeaponXpAwarded)
            {
                AwardMatchCompletionWeaponXp(won: true);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            CutsceneOverlayPlayer.Play(
                "level_2_outro.mp4",
                "SIGNAL BLACKOUT CLEARED // TRANSPORT DEPARTING",
                "Signal Blackout complete. Resistance transport departing exterior landing pad. Stand by for mission debrief.",
                startMutedForAutoplay: Application.platform == RuntimePlatform.WebGLPlayer,
                onComplete: OnLevel2OutroFinished);
        }

        private void OnLevel2OutroFinished()
        {
            if (_level2State == null || !_level2State.FinishOutroCutscene())
            {
                return;
            }

            if (_missionDebriefOverlay == null)
            {
                _missionDebriefOverlay = gameObject.AddComponent<MissionDebriefOverlay>();
            }

            float missionTime = _story != null ? _story.ElapsedSeconds : Time.timeSinceLevelLoad;
            MissionDebriefStats stats = _combatStats.BuildSnapshot(missionTime);
            _missionDebriefOverlay.Show(stats, "MISSION 02: DEBRIEF", "CONTINUE TO MISSION 03", OnLevel2DebriefContinue);
        }

        private void OnLevel2DebriefContinue()
        {
            if (_level2State == null || !_level2State.ContinueFromDebrief())
            {
                return;
            }

            _transitioningToNextLevel = true;
            PlayerPrefs.SetInt(StudioBootstrap.SelectedStoryMissionIndexPrefKey, 2);
            PlayerPrefs.Save();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            CutsceneOverlayPlayer.Play(
                "level_3_intro.mp4",
                "MISSION 03: IRON SPIRE",
                "STREET BREACH  //  INFILTRATE THE IRON SPIRE APPROACH",
                startMutedForAutoplay: Application.platform == RuntimePlatform.WebGLPlayer,
                onComplete: OnLevel3IntroFinished);
        }

        private void OnLevel3IntroFinished()
        {
            _level2State?.FinishLevel3IntroCutscene();
            SceneTransitionDirector.LoadScene(
                "MainScene",
                "MISSION 03: IRON SPIRE",
                "STREET BREACH  //  INFILTRATE THE IRON SPIRE APPROACH");
        }

        private void UpdateLevel3Mission(ArenaRuntimeBootstrap arena)
        {
            if (!_level3ActorsBound)
            {
                BindLevel3Actors(arena);
            }

            if (_level3ToastTimer > 0f)
            {
                _level3ToastTimer = Mathf.Max(0f, _level3ToastTimer - Time.deltaTime);
            }

            if (_level3State.Phase == Level3MissionPhase.Failed)
            {
                if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                {
                    _level3State.RestoreFromCheckpoint();
                    _story?.RestoreLastCheckpoint();
                    SyncLevel3GeneratorActorsFromState(arena);
                    _level3WaveElapsedSec = 0f;
                    if (_level3State.Phase == Level3MissionPhase.WaveDefense)
                    {
                        SpawnCurrentLevel3Wave(arena);
                    }
                    ShowLevel3Toast($"CHECKPOINT RESTORED — WAVE {_level3State.CurrentWave}");
                }
                return;
            }

            Transform player = ArenaFirstPersonController.ActivePlayerTransform;
            if (_level3State.Phase == Level3MissionPhase.ReachBastion && !_level3State.HasReachedBastion && player != null)
            {
                if (player.position.x >= 38f)
                {
                    _level3State.ReachBastion();
                    _story?.SaveCheckpoint("cp_wave_1_prep");
                    ShowLevel3Toast("SUBSTATION BASTION REACHED — ACTIVATE BEACON [F]");
                }
            }
            else if (_level3State.Phase == Level3MissionPhase.WaveDefense)
            {
                _level3WaveElapsedSec += Time.deltaTime;
                _level3GenPressureTimer -= Time.deltaTime;
                if (_level3GenPressureTimer <= 0f)
                {
                    _level3GenPressureTimer = 1.5f;
                    ApplyEnemyPressureToLevel3Generators(arena);
                }

                if (_level3WaveElapsedSec >= 3.0f && arena.CountLiveBotsByTeam(TeamId.Bravo) == 0)
                {
                    int clearedWave = _level3State.CurrentWave;
                    if (_level3State.CompleteCurrentWave())
                    {
                        if (_level3State.Phase == Level3MissionPhase.InterRoundModWindow)
                        {
                            string cpId = clearedWave == 1 ? "cp_wave_2_mod_window" : "cp_wave_3_mod_window";
                            _story?.AdvancePrimaryObjective(cpId);
                            arena.Level3BeaconTerminal?.SetMode(modWindowMode: true, interactable: true);
                            ShowLevel3Toast($"WAVE {clearedWave} CLEARED — MOD STATION OPEN [F]");
                        }
                        else if (_level3State.Phase == Level3MissionPhase.ConvoyGateOpen)
                        {
                            arena.Level3BeaconTerminal?.SetMode(modWindowMode: false, interactable: false, "BEACON SIGNAL LOCKED");
                            arena.Level3ConvoyGate?.UnlockAndOpen();
                            ShowLevel3Toast("WAVE 3 CLEARED — CONVOY TUNNEL GATE OPEN");
                        }
                    }
                }
            }
            else if (_level3State.Phase == Level3MissionPhase.InterRoundModWindow)
            {
                bool startedNext = _level3State.TickInterRoundWindow(Time.deltaTime);
                if (startedNext)
                {
                    _story?.ConfirmInterRoundReady();
                    arena.Level3BeaconTerminal?.SetMode(modWindowMode: false, interactable: false);
                    _level3WaveElapsedSec = 0f;
                    SpawnCurrentLevel3Wave(arena);
                    ShowLevel3Toast($"ASSAULT WAVE {_level3State.CurrentWave}/3 INBOUND");
                }
            }
        }

        private void BindLevel3Actors(ArenaRuntimeBootstrap arena)
        {
            _level3ActorsBound = true;

            for (int i = 0; i < arena.Level3Generators.Count; i++)
            {
                Level3GeneratorActor gen = arena.Level3Generators[i];
                if (gen == null) continue;
                gen.SetCallbacks(
                    onDamaged: (g, dmg) =>
                    {
                        if (_level3State == null) return;
                        _level3State.ApplyGeneratorDamage(g.GeneratorId, dmg);
                        if (!_level3State.SideObjectiveStillEligible)
                        {
                            _story?.FailSideObjective();
                        }
                    },
                    onDestroyed: g =>
                    {
                        if (_level3State == null) return;
                        _level3State.SetGeneratorHealthForSync(g.GeneratorId, 0f);
                        ShowLevel3Toast($"GENERATOR {g.GeneratorId.ToString().ToUpperInvariant()} OFFLINE");
                        if (_level3State.AreAllGeneratorsDestroyed)
                        {
                            _level3State.Fail();
                            _story?.FailMission();
                            ShowLevel3Toast("ALL GENERATORS LOST — PRESS [R] FOR CHECKPOINT");
                        }
                    });
            }

            if (arena.Level3BeaconTerminal != null)
            {
                arena.Level3BeaconTerminal.SetInteractCallback(_ => HandleLevel3BeaconInteract(arena));
            }

            if (arena.Level3ArmouryTerminal != null)
            {
                arena.Level3ArmouryTerminal.SetUseCallback(_ => OpenLevel3ModOverlay(resumeNextWaveAfter: false, arena));
            }

            if (arena.Level3ConvoyGate != null)
            {
                arena.Level3ConvoyGate.SetExitCallback(_ =>
                {
                    if (_level3State != null && _level3State.TriggerConvoyGateExit())
                    {
                        _story?.AdvancePrimaryObjective("cp_convoy_gate");
                        TriggerLevel3OutroCutscene();
                    }
                });
            }
        }

        private void HandleLevel3BeaconInteract(ArenaRuntimeBootstrap arena)
        {
            if (_level3State == null)
            {
                return;
            }

            if (_level3State.Phase == Level3MissionPhase.ReachBastion)
            {
                if (_level3State.StartDefenseWave1())
                {
                    arena.Level3BeaconTerminal?.SetMode(modWindowMode: false, interactable: false);
                    _level3WaveElapsedSec = 0f;
                    SpawnCurrentLevel3Wave(arena);
                    ShowLevel3Toast("BEACON ACTIVE — DEFEND GENERATORS (WAVE 1/3)");
                }
            }
            else if (_level3State.Phase == Level3MissionPhase.InterRoundModWindow)
            {
                OpenLevel3ModOverlay(resumeNextWaveAfter: true, arena);
            }
        }

        private void OpenLevel3ModOverlay(bool resumeNextWaveAfter, ArenaRuntimeBootstrap arena)
        {
            RestoreLocalHealth(MaxAblativeHealth);
            if (_armouryLoadoutOverlay == null)
            {
                _armouryLoadoutOverlay = gameObject.AddComponent<ArmouryLoadoutOverlay>();
            }

            _armouryLoadoutOverlay.Show(
                new FPS.Core.Catalog.DefaultCatalogRegistry(),
                PlayerProfileStore.Load(),
                selection =>
                {
                    if (ArenaFirstPersonController.ActivePlayerTransform != null)
                    {
                        var ctrl = ArenaFirstPersonController.ActivePlayerTransform.GetComponent<ArenaFirstPersonController>();
                        ctrl?.ApplyRuntimeLoadout(
                            selection.PrimaryWeaponId,
                            selection.SidearmWeaponId,
                            selection.MeleeId,
                            selection.GrenadeId,
                            selection.TacticalId,
                            selection.SelectedAttachmentIds);
                    }
                    RestoreLocalHealth(MaxAblativeHealth);
                    if (resumeNextWaveAfter && _level3State != null && _level3State.SkipInterRoundWindow())
                    {
                        _story?.ConfirmInterRoundReady();
                        arena.Level3BeaconTerminal?.SetMode(modWindowMode: false, interactable: false);
                        _level3WaveElapsedSec = 0f;
                        SpawnCurrentLevel3Wave(arena);
                        ShowLevel3Toast($"LOADOUT READY — WAVE {_level3State.CurrentWave}/3 INBOUND");
                    }
                    else
                    {
                        ShowLevel3Toast("LOADOUT UPDATED // HEALTH & AMMO RESUPPLIED");
                    }
                });
        }

        private void ApplyEnemyPressureToLevel3Generators(ArenaRuntimeBootstrap arena)
        {
            System.Collections.Generic.IReadOnlyList<BotCombatant> bots = BotCombatant.ActiveBots;
            for (int i = 0; i < bots.Count; i++)
            {
                BotCombatant bot = bots[i];
                if (bot == null || !bot.IsAlive || bot.Team != TeamId.Bravo) continue;
                for (int g = 0; g < arena.Level3Generators.Count; g++)
                {
                    Level3GeneratorActor gen = arena.Level3Generators[g];
                    if (gen == null || gen.IsDestroyed) continue;
                    if (Vector3.Distance(bot.transform.position, gen.transform.position) <= 10.5f)
                    {
                        gen.ApplyDamage(4.0f);
                    }
                }
            }
        }

        private void SpawnCurrentLevel3Wave(ArenaRuntimeBootstrap arena)
        {
            Vector3 alphaPos = arena.Level3Generators.Count > 0 && arena.Level3Generators[0] != null
                ? arena.Level3Generators[0].transform.position
                : new Vector3(73f, 0f, 36f);
            Vector3 betaPos = arena.Level3Generators.Count > 1 && arena.Level3Generators[1] != null
                ? arena.Level3Generators[1].transform.position
                : new Vector3(73f, 0f, -36f);
            arena.SpawnLevel3Wave(_level3State.CurrentWave, alphaPos, betaPos);
        }

        private void SyncLevel3GeneratorActorsFromState(ArenaRuntimeBootstrap arena)
        {
            for (int i = 0; i < arena.Level3Generators.Count; i++)
            {
                Level3GeneratorActor gen = arena.Level3Generators[i];
                if (gen == null) continue;
                gen.RestoreHealth(_level3State.GetGeneratorHealth(gen.GeneratorId));
            }
        }

        private void ShowLevel3Toast(string message)
        {
            _level3ToastMessage = message;
            _level3ToastTimer = 4.5f;
        }

        private void TriggerLevel3OutroCutscene()
        {
            if (!_matchWeaponXpAwarded)
            {
                AwardMatchCompletionWeaponXp(won: true);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            CutsceneOverlayPlayer.Play(
                "level_3_outro.mp4",
                "SUBSTATION HELD // CONVOY TUNNEL BREACHED",
                "Reinforcement signal acknowledged. Extracting through Convoy Tunnel toward allied bases.",
                startMutedForAutoplay: Application.platform == RuntimePlatform.WebGLPlayer,
                onComplete: OnLevel3OutroFinished);
        }

        private void OnLevel3OutroFinished()
        {
            if (_level3State == null || !_level3State.FinishOutroCutscene())
            {
                return;
            }

            if (_missionDebriefOverlay == null)
            {
                _missionDebriefOverlay = gameObject.AddComponent<MissionDebriefOverlay>();
            }

            float missionTime = _story != null ? _story.ElapsedSeconds : Time.timeSinceLevelLoad;
            MissionDebriefStats stats = _combatStats.BuildSnapshot(missionTime);
            _missionDebriefOverlay.Show(stats, "MISSION 03: DEBRIEF", "CONTINUE TO MISSION 04", OnLevel3DebriefContinue);
        }

        private void OnLevel3DebriefContinue()
        {
            if (_level3State == null || !_level3State.ContinueFromDebrief())
            {
                return;
            }

            _transitioningToNextLevel = true;
            PlayerPrefs.SetInt(StudioBootstrap.SelectedStoryMissionIndexPrefKey, 3);
            PlayerPrefs.Save();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            CutsceneOverlayPlayer.Play(
                "level_4_intro.mp4",
                "MISSION 04: PULSE HUNT",
                "TRACKING ALLIED SIGNALS  //  SPLIT-WING SWEEP",
                startMutedForAutoplay: Application.platform == RuntimePlatform.WebGLPlayer,
                onComplete: OnLevel4IntroFinished);
        }

        private void OnLevel4IntroFinished()
        {
            _level3State?.FinishLevel4IntroCutscene();
            SceneTransitionDirector.LoadScene(
                "MainScene",
                "MISSION 04: PULSE HUNT",
                "TRACKING ALLIED SIGNALS  //  SPLIT-WING SWEEP");
        }

        private void UpdateStoryCheckpoints(ArenaRuntimeBootstrap arena)
        {
            if (_story.Status != StoryMissionStatus.InProgress)
            {
                return;
            }

            GameObject local = GameObject.Find("Local_Player");
            if (local == null)
            {
                return;
            }

            int nextIdx = _story.PrimaryCompletedCount;
            if (nextIdx >= 0 && nextIdx < arena.StoryCheckpoints.Count)
            {
                float dist = Vector3.Distance(local.transform.position, arena.StoryCheckpoints[nextIdx]);
                if (dist <= 3.5f)
                {
                    string cpId = nextIdx < _story.ActiveMission.Checkpoints.Count
                        ? _story.ActiveMission.Checkpoints[nextIdx]
                        : $"cp_{nextIdx + 1}";
                    arena.MarkStoryCheckpointReached(nextIdx);
                    _story.AdvancePrimaryObjective(cpId);
                    _telemetry?.TrackSectorSplit(
                        _story.ActiveMission != null ? _story.ActiveMission.Id : "story_01",
                        nextIdx + 1,
                        _story.ElapsedSeconds,
                        sectorName: cpId);
                }
            }
        }

        public void RecordTraversalObstacle(LevelObstacleType obstacleType)
        {
            _story?.RecordObstacleCleared(obstacleType);
            if (_telemetry != null)
            {
                string missionId = _story != null && _story.ActiveMission != null
                    ? _story.ActiveMission.Id
                    : _mode.ToString();
                TraversalObstacleType mapped = obstacleType switch
                {
                    LevelObstacleType.LadderClimb => TraversalObstacleType.Climb,
                    LevelObstacleType.MantleLedge => TraversalObstacleType.VaultOrMantle,
                    LevelObstacleType.VaultBarricade => TraversalObstacleType.VaultOrMantle,
                    LevelObstacleType.JumpGap => TraversalObstacleType.JumpGapClear,
                    LevelObstacleType.Zipline => TraversalObstacleType.JumpGapClear,
                    LevelObstacleType.JumpPad => TraversalObstacleType.JumpGapClear,
                    _ => TraversalObstacleType.VaultOrMantle
                };
                int sectorIdx = _story != null ? Mathf.Max(1, _story.PrimaryCompletedCount + 1) : 1;
                double timestamp = _story != null ? _story.ElapsedSeconds : Time.timeSinceLevelLoadAsDouble;
                _telemetry.TrackTraversalObstacle(missionId, mapped, sectorIdx, true, timestamp);
            }
        }

        public void RecordHazardZoneHit(float damage)
        {
            _localHealth = Mathf.Max(0f, _localHealth - Mathf.Max(0f, damage));
            _story?.RecordHazardHit();
            string hazardMissionId = _story != null && _story.ActiveMission != null
                ? _story.ActiveMission.Id
                : _mode.ToString();
            int hazardSector = _story != null ? Mathf.Max(1, _story.PrimaryCompletedCount + 1) : 1;
            double hazardTime = _story != null ? _story.ElapsedSeconds : Time.timeSinceLevelLoadAsDouble;
            _telemetry?.TrackTraversalObstacle(hazardMissionId, TraversalObstacleType.HazardHit, hazardSector, false, hazardTime);
            if (_localHealth <= 0f && _respawnTimer <= 0f)
            {
                _respawnTimer = 2.0f;
            }
        }

        private void ApplyDominationPointOwnership(ArenaRuntimeBootstrap arena)
        {
            Transform localTr = ArenaFirstPersonController.ActivePlayerTransform;
            bool localAlive = localTr != null && localTr.gameObject.activeInHierarchy && _localHealth > 0f;
            var bots = BotCombatant.ActiveBots;
            float dt = Time.deltaTime;

            // B7: Box capture volume, 8s base capture time, faster with more bodies (max 2x), contested pauses, all combatants count.
            for (int i = 0; i < arena.CapturePoints.Count; i++)
            {
                Bounds volume = arena.GetCapturePointBounds(i);
                int alphaCount = 0;
                int bravoCount = 0;

                if (localAlive && volume.Contains(localTr.position))
                {
                    alphaCount++;
                }

                for (int b = 0; b < bots.Count; b++)
                {
                    BotCombatant bot = bots[b];
                    if (bot == null || !bot.IsAlive)
                    {
                        continue;
                    }

                    if (!volume.Contains(bot.transform.position))
                    {
                        continue;
                    }

                    if (bot.Team == TeamId.Alpha)
                    {
                        alphaCount++;
                    }
                    else
                    {
                        bravoCount++;
                    }
                }

                _domination.UpdatePointPresence(i, alphaCount, bravoCount, dt);
            }
        }

        /// <summary>Debug toggle only (MAPS_SPEC B8). Must default to false.</summary>
        public static bool LocalPlayerInvincible = false;
        /// <summary>Temporary testing toggle: makes the local player invincible in Story mode.</summary>
        public static bool StoryInvincibleForTesting = true;
        public const float MaxAblativeHealth = 135f;

        public float LocalHealth => _localHealth;

        public void EvaluatePlayerBoundaries(MapDefinition mapDef, Vector3 playerPosition, float deltaTimeSec)
        {
            if (mapDef == null || _localHealth <= 0f)
            {
                _softBoundaryWarningActive = false;
                _softBoundaryRemainingSec = 0f;
                return;
            }

            if (mapDef.IsBelowKillVolume(playerPosition))
            {
                _softBoundaryWarningActive = false;
                _softBoundaryRemainingSec = 0f;
                ApplyLocalDamage(9999f, attackerSlotId: -1);
                return;
            }

            if (mapDef.IsOutsideSoftBoundary(playerPosition))
            {
                if (!_softBoundaryWarningActive)
                {
                    _softBoundaryWarningActive = true;
                    _softBoundaryRemainingSec = mapDef.SoftBoundaryReturnTimeoutSec;
                }
                else
                {
                    _softBoundaryRemainingSec = Mathf.Max(0f, _softBoundaryRemainingSec - Mathf.Max(0f, deltaTimeSec));
                }

                if (_softBoundaryRemainingSec <= 0f)
                {
                    _softBoundaryWarningActive = false;
                    ApplyLocalDamage(9999f, attackerSlotId: -1);
                }
            }
            else
            {
                _softBoundaryWarningActive = false;
                _softBoundaryRemainingSec = mapDef.SoftBoundaryReturnTimeoutSec;
            }
        }

        public void CancelLocalSpawnProtection()
        {
            _localSpawnProtectionRemaining = 0f;
        }

        public void ActivateLocalSpawnProtection()
        {
            _localSpawnProtectionRemaining = RespawnRuleEngine.SpawnProtectionDurationSec;
        }

        public void RestoreLocalHealth(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            _localHealth = Mathf.Min(MaxAblativeHealth, _localHealth + amount);
        }

        public void ApplyLocalDamage(float damage)
        {
            ApplyLocalDamage(damage, attackerSlotId: -1, attackerWeaponId: null);
        }

        public void ApplyLocalDamage(float damage, int attackerSlotId, string attackerWeaponId = null)
        {
            if (LocalPlayerInvincible || (StoryInvincibleForTesting && _mode == GameMode.Story) || _localSpawnProtectionRemaining > 0f || _localHealth <= 0f)
            {
                return;
            }

            float clampedDamage = Mathf.Max(0f, damage);
            if (clampedDamage <= 0f)
            {
                return;
            }

            if (attackerSlotId >= 0)
            {
                RecordCombatDamage(attackerSlotId, 0, clampedDamage);
            }

            _localHealth = Mathf.Max(0f, _localHealth - clampedDamage);
            _damageFlashAlpha = Mathf.Max(_damageFlashAlpha, 0.45f);
            if (_localHealth <= 0f)
            {
                Transform localTr = ArenaFirstPersonController.ActivePlayerTransform;
                if (localTr != null)
                {
                    RecordDeathPosition(localTr.position);
                }

                if (attackerSlotId >= 0)
                {
                    RecordCombatElimination(attackerSlotId, 0, attackerWeaponId, isHeadshot: false);
                }

                _respawnTimer = _modeConfig.RespawnDelaySec > 0f ? _modeConfig.RespawnDelaySec : 3f;
                GameObject local = localTr != null ? localTr.gameObject : GameObject.Find("Local_Player");
                if (local != null)
                {
                    local.SetActive(false);
                }
            }
        }

        public void RecordCombatDamage(int attackerSlot, int victimSlot, float damageDealt)
        {
            if (attackerSlot < 0 || victimSlot < 0 || damageDealt <= 0f)
            {
                return;
            }

            if (_tdm != null && attackerSlot < _tdm.SlotCount && victimSlot < _tdm.SlotCount)
            {
                _tdm.RecordDamage(attackerSlot, victimSlot, damageDealt);
            }
            else if (_ffa != null && attackerSlot < _ffa.SlotCount && victimSlot < _ffa.SlotCount)
            {
                _ffa.RecordDamage(attackerSlot, victimSlot, damageDealt);
            }
            else if (_domination != null && attackerSlot < _domination.SlotCount && victimSlot < _domination.SlotCount)
            {
                _domination.RecordDamage(attackerSlot, victimSlot, damageDealt);
            }
        }

        public void RecordCombatElimination(int killerSlot, int victimSlot, string weaponId = null, bool isHeadshot = false)
        {
            string resolvedWeaponId = !string.IsNullOrEmpty(weaponId) ? weaponId : GetActiveLocalWeaponId();

            if (_tdm != null)
            {
                if (killerSlot >= 0 && killerSlot < _tdm.SlotCount && victimSlot >= 0 && victimSlot < _tdm.SlotCount)
                {
                    _tdm.RecordElimination(killerSlot, victimSlot, resolvedWeaponId, isHeadshot, false);
                }
            }
            else if (_ffa != null)
            {
                if (killerSlot >= 0 && killerSlot < _ffa.SlotCount && victimSlot >= 0 && victimSlot < _ffa.SlotCount)
                {
                    _ffa.RecordElimination(killerSlot, victimSlot);
                }
            }
            else if (_domination != null)
            {
                if (killerSlot >= 0 && killerSlot < _domination.SlotCount && victimSlot >= 0 && victimSlot < _domination.SlotCount)
                {
                    _domination.RecordElimination(killerSlot, victimSlot);
                }
            }
            else if (_story != null && killerSlot == 0)
            {
                _story.RecordEnemyEliminated(wasHeadshot: isHeadshot);
            }

            if (killerSlot == 0)
            {
                _combatStats.RecordKill();
                int xp = WeaponProgressionTrack.XpPerKill + (isHeadshot ? WeaponProgressionTrack.XpPerHeadshotKillBonus : 0);
                AwardWeaponXp(resolvedWeaponId, xp);
            }
        }

        public void RecordElimination(int killerSlot, string victimName, bool isHeadshot = false)
        {
            // B9: Resolve victim slot from BotCombatant.SlotId instead of name parsing or hard-coded slot 7.
            int victimSlot = FindVictimSlotByActiveBotName(victimName);
            if (victimSlot >= 0)
            {
                RecordCombatElimination(killerSlot, victimSlot, GetActiveLocalWeaponId(), isHeadshot);
            }
            else if (_story != null && killerSlot == 0)
            {
                _story.RecordEnemyEliminated(wasHeadshot: isHeadshot);
                _combatStats.RecordKill();
            }
        }

        public void RecordDeathPosition(Vector3 position)
        {
            float now = Time.time;
            for (int i = _recentDeaths.Count - 1; i >= 0; i--)
            {
                if (now - _recentDeaths[i].TimestampSec > RespawnRuleEngine.RecentDeathWindowSec)
                {
                    _recentDeaths.RemoveAt(i);
                }
            }

            _recentDeaths.Add(new RecentDeathEvent(new CoreVector3(position.x, position.y, position.z), now));
        }

        public Vector3 RequestRespawnPosition(int slotId, TeamId spawningTeam, Vector3 fallbackPosition)
        {
            ArenaRuntimeBootstrap arena = _cachedArena != null ? _cachedArena : UnityEngine.Object.FindFirstObjectByType<ArenaRuntimeBootstrap>();
            if (arena == null)
            {
                return fallbackPosition;
            }

            _cachedArena = arena;
            _enemyPositionsBuffer.Clear();
            _allyPositionsBuffer.Clear();
            _spawnCandidatesBuffer.Clear();
            _ownedObjectivesBuffer.Clear();

            Transform localTr = ArenaFirstPersonController.ActivePlayerTransform;
            if (localTr != null && localTr.gameObject.activeInHierarchy && _localHealth > 0f && slotId != 0)
            {
                CoreVector3 p = ToCoreVector3(localTr.position);
                if (_mode == GameMode.FreeForAll || spawningTeam != TeamId.Alpha)
                {
                    _enemyPositionsBuffer.Add(p);
                }
                else
                {
                    _allyPositionsBuffer.Add(p);
                }
            }

            var bots = BotCombatant.ActiveBots;
            for (int i = 0; i < bots.Count; i++)
            {
                BotCombatant bot = bots[i];
                if (bot == null || !bot.IsAlive || bot.SlotId == slotId)
                {
                    continue;
                }

                CoreVector3 pos = ToCoreVector3(bot.transform.position);
                if (_mode == GameMode.FreeForAll || bot.Team != spawningTeam)
                {
                    _enemyPositionsBuffer.Add(pos);
                }
                else
                {
                    _allyPositionsBuffer.Add(pos);
                }
            }

            // B11: TDM side flip when 3+ enemies hold a home zone.
            if (_mode == GameMode.TeamDeathmatch && arena.ActiveMapDefinition != null && arena.ActiveMapDefinition.HasExplicitHomeZones)
            {
                int enemiesInAlphaHome = 0;
                int enemiesInBravoHome = 0;
                for (int i = 0; i < bots.Count; i++)
                {
                    BotCombatant bot = bots[i];
                    if (bot == null || !bot.IsAlive) continue;
                    if (bot.Team == TeamId.Bravo && arena.ActiveMapDefinition.IsPointInAlphaHome(bot.transform.position))
                    {
                        enemiesInAlphaHome++;
                    }
                    else if (bot.Team == TeamId.Alpha && arena.ActiveMapDefinition.IsPointInBravoHome(bot.transform.position))
                    {
                        enemiesInBravoHome++;
                    }
                }

                if (localTr != null && localTr.gameObject.activeInHierarchy && _localHealth > 0f
                    && arena.ActiveMapDefinition.IsPointInBravoHome(localTr.position))
                {
                    enemiesInBravoHome++;
                }

                if (RespawnRuleEngine.ShouldFlipTdmSides(enemiesInAlphaHome, enemiesInBravoHome))
                {
                    _tdmSidesFlipped = !_tdmSidesFlipped;
                }
            }

            if (_mode == GameMode.Domination && _domination != null)
            {
                for (int i = 0; i < arena.CapturePoints.Count && i < _domination.Owners.Count; i++)
                {
                    if (_domination.Owners[i] == spawningTeam)
                    {
                        _ownedObjectivesBuffer.Add(ToCoreVector3(arena.CapturePoints[i]));
                    }
                }
            }

            int idx = 0;
            if (_mode == GameMode.FreeForAll && arena.FfaSpawns.Count > 0)
            {
                AppendSpawnCandidates(arena.FfaSpawns, TeamId.Alpha, isFlipZone: false, ref idx);
            }
            else
            {
                AppendSpawnCandidates(arena.AlphaSpawns, TeamId.Alpha, isFlipZone: false, ref idx);
                AppendSpawnCandidates(arena.BravoSpawns, TeamId.Bravo, isFlipZone: false, ref idx);
                AppendSpawnCandidates(arena.AlphaFlipSpawns, TeamId.Alpha, isFlipZone: true, ref idx);
                AppendSpawnCandidates(arena.BravoFlipSpawns, TeamId.Bravo, isFlipZone: true, ref idx);
            }

            if (_spawnCandidatesBuffer.Count == 0)
            {
                return fallbackPosition;
            }

            var context = new SpawnSelectionContext(
                _mode,
                spawningTeam,
                Time.time,
                _tdmSidesFlipped,
                _enemyPositionsBuffer,
                _allyPositionsBuffer,
                _recentDeaths,
                _ownedObjectivesBuffer);

            int chosenIdx = RespawnRuleEngine.SelectScoredSpawnIndex(in context, _spawnCandidatesBuffer, out _);
            if (chosenIdx >= 0 && chosenIdx < _spawnCandidatesBuffer.Count)
            {
                CoreVector3 chosen = _spawnCandidatesBuffer[chosenIdx].Position;
                return new Vector3(chosen.X, chosen.Y, chosen.Z);
            }

            return fallbackPosition;
        }

        private void AppendSpawnCandidates(
            System.Collections.Generic.IReadOnlyList<Vector3> points,
            TeamId preferredTeam,
            bool isFlipZone,
            ref int nextIndex)
        {
            if (points == null)
            {
                return;
            }

            for (int i = 0; i < points.Count; i++)
            {
                Vector3 pos = points[i];
                bool hasLos = CheckAnyEnemyLineOfSight(pos + Vector3.up * 1.35f);
                _spawnCandidatesBuffer.Add(new ScoredSpawnCandidate(
                    nextIndex++,
                    preferredTeam,
                    ToCoreVector3(pos),
                    isFlipZone,
                    hasLos));
            }
        }

        private bool CheckAnyEnemyLineOfSight(Vector3 spawnEyePos)
        {
            for (int i = 0; i < _enemyPositionsBuffer.Count; i++)
            {
                CoreVector3 enemy = _enemyPositionsBuffer[i];
                Vector3 enemyEye = new Vector3(enemy.X, enemy.Y + 1.35f, enemy.Z);
                Vector3 delta = spawnEyePos - enemyEye;
                float dist = delta.magnitude;
                if (dist <= 0.1f || dist > BotWeaponFalloff.MaxEngagementRangeMeters)
                {
                    continue;
                }

                int hitCount = Physics.RaycastNonAlloc(
                    enemyEye,
                    delta / dist,
                    _spawnLosHits,
                    dist,
                    ~0,
                    QueryTriggerInteraction.Ignore);
                bool blocked = false;
                for (int h = 0; h < hitCount; h++)
                {
                    Collider col = _spawnLosHits[h].collider;
                    if (col == null || col.isTrigger)
                    {
                        continue;
                    }
                    if (col.GetComponentInParent<BotCombatant>() != null || col.GetComponentInParent<ArenaFirstPersonController>() != null)
                    {
                        continue;
                    }
                    blocked = true;
                    break;
                }

                if (!blocked)
                {
                    return true;
                }
            }

            return false;
        }

        private static CoreVector3 ToCoreVector3(Vector3 v) => new CoreVector3(v.x, v.y, v.z);

        private static int FindVictimSlotByActiveBotName(string victimName)
        {
            if (string.IsNullOrEmpty(victimName))
            {
                return -1;
            }

            var bots = BotCombatant.ActiveBots;
            for (int i = 0; i < bots.Count; i++)
            {
                BotCombatant bot = bots[i];
                if (bot != null && string.Equals(bot.gameObject.name, victimName, StringComparison.Ordinal))
                {
                    return bot.SlotId;
                }
            }

            return -1;
        }

        public void RecordShotFired(int count = 1)
        {
            _combatStats.RecordShotFired(count);
        }

        private string GetActiveLocalWeaponId()
        {
            ArenaFirstPersonController fps = UnityEngine.Object.FindFirstObjectByType<ArenaFirstPersonController>();
            if (fps != null && fps.ActiveWeaponStats != null && !string.IsNullOrEmpty(fps.ActiveWeaponStats.WeaponId))
            {
                return fps.ActiveWeaponStats.WeaponId;
            }

            return !string.IsNullOrEmpty(_localWeaponId) ? _localWeaponId : "wpn_ar9_pulse";
        }

        private bool IsLocalPlayerFfaLeader()
        {
            if (_ffa == null || _ffa.Slots.Count == 0)
            {
                return false;
            }

            int localKills = _ffa.Slots[0].Kills;
            for (int i = 1; i < _ffa.Slots.Count; i++)
            {
                if (_ffa.Slots[i].Kills > localKills)
                {
                    return false;
                }
            }

            return true;
        }

        private void AwardMatchCompletionWeaponXp(bool won)
        {
            _matchWeaponXpAwarded = true;
            int xp = WeaponProgressionTrack.XpPerMatchCompletion + (won ? WeaponProgressionTrack.XpPerMatchWinBonus : 0);
            AwardWeaponXp(GetActiveLocalWeaponId(), xp);
        }

        private static void AwardWeaponXp(string weaponId, int xp)
        {
            if (string.IsNullOrEmpty(weaponId) || xp <= 0)
            {
                return;
            }

            PlayerProfileRecord profile = PlayerProfileStore.Load();
            profile.AddWeaponXp(weaponId, xp);
            PlayerProfileStore.Save(profile);
        }

        private void RespawnLocalPlayer()
        {
            _localHealth = 100f;
            _localSpawnProtectionRemaining = RespawnRuleEngine.SpawnProtectionDurationSec;
            GameObject local = GameObject.Find("Local_Player");
            if (local != null)
            {
                ArenaRuntimeBootstrap arena = _cachedArena != null ? _cachedArena : UnityEngine.Object.FindFirstObjectByType<ArenaRuntimeBootstrap>();
                Vector3 fallback = arena != null && arena.AlphaSpawns.Count > 0 ? arena.AlphaSpawns[0] : Vector3.zero;
                local.transform.position = RequestRespawnPosition(0, TeamId.Alpha, fallback);
                local.SetActive(true);
            }
        }

        private void CreateHud()
        {
            _hasTdmDirector = UnityEngine.Object.FindFirstObjectByType<VanguardTdmDirector>() != null;
            var canvasGo = new GameObject("ArenaMatchCanvas", typeof(Canvas), typeof(CanvasScaler));
            _fallbackCanvasGo = canvasGo;
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            _hudText = CreateText(canvasGo.transform, "ModeScoreText", new Vector2(0f, 360f), new Vector2(960f, 60f), TextAlignmentOptions.Top);
            _healthText = CreateText(canvasGo.transform, "HealthText", new Vector2(-420f, -420f), new Vector2(280f, 80f), TextAlignmentOptions.BottomLeft);
            _hitMarkerText = CreateText(canvasGo.transform, "HitMarkerText", Vector2.zero, new Vector2(80f, 80f), TextAlignmentOptions.Center);
            _hitMarkerText.text = "✕";
            _hitMarkerText.fontSize = 36f;
            _hitMarkerText.color = new Color(1f, 1f, 1f, 0f);
            CreateHealthBarAndDamageFlash(canvasGo.transform);
            _combatHudView = gameObject.AddComponent<CombatHudView>();
            _combatHudView.Build(canvasGo.transform);
            _waypointOverlay = gameObject.AddComponent<ObjectiveWaypointOverlay>();
            _waypointOverlay.Initialize(canvasGo.transform);
            if (_healthText != null) _healthText.gameObject.SetActive(false);
            if (_healthBarFill != null && _healthBarFill.transform.parent != null)
            {
                _healthBarFill.transform.parent.gameObject.SetActive(false);
            }
            if (_hasTdmDirector && _hudText != null)
            {
                _hudText.gameObject.SetActive(false);
            }
        }

        public void NotifyHitMarker(bool isHeadshot)
        {
            _combatStats.RecordShotHit(isHeadshot);
            _hitMarkerTimer = 0.16f;
            if (_hitMarkerText != null)
            {
                _hitMarkerText.color = isHeadshot
                    ? new Color(1f, 0.35f, 0.2f, 1f)
                    : new Color(1f, 1f, 1f, 0.95f);
            }
        }

        private void CreateHealthBarAndDamageFlash(Transform parent)
        {
            var flashGo = new GameObject("DamageFlashOverlay", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            flashGo.transform.SetParent(parent, false);
            RectTransform flashRect = flashGo.GetComponent<RectTransform>();
            flashRect.anchorMin = Vector2.zero;
            flashRect.anchorMax = Vector2.one;
            flashRect.offsetMin = Vector2.zero;
            flashRect.offsetMax = Vector2.zero;
            _damageFlashOverlay = flashGo.GetComponent<UnityEngine.UI.Image>();
            _damageFlashOverlay.color = new Color(0.92f, 0.08f, 0.08f, 0f);
            _damageFlashOverlay.raycastTarget = false;

            var barBgGo = new GameObject("HealthBarBg", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            barBgGo.transform.SetParent(parent, false);
            RectTransform bgRect = barBgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = bgRect.anchorMax = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = new Vector2(-420f, -460f);
            bgRect.sizeDelta = new Vector2(260f, 14f);
            var bgImg = barBgGo.GetComponent<UnityEngine.UI.Image>();
            bgImg.color = new Color(0.08f, 0.12f, 0.16f, 0.85f);
            bgImg.raycastTarget = false;

            var barFillGo = new GameObject("HealthBarFill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            barFillGo.transform.SetParent(barBgGo.transform, false);
            RectTransform fillRect = barFillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            _healthBarFill = barFillGo.GetComponent<UnityEngine.UI.Image>();
            _healthBarFill.color = new Color(0.18f, 0.88f, 0.96f, 0.95f);
            _healthBarFill.raycastTarget = false;
        }

        private TMP_Text CreateText(Transform parent, string name, Vector2 anchoredPosition, Vector2 size, TextAlignmentOptions alignment)
        {
            var textGo = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(parent, false);
            RectTransform rect = textGo.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            TMP_Text text = textGo.GetComponent<TextMeshProUGUI>();
            text.fontSize = 32f;
            text.color = Color.white;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private void UpdateHud()
        {
            int seconds = Mathf.CeilToInt(_remaining);

            if (_hudText != null && _softBoundaryWarningActive)
            {
                _hudText.text = $"RETURN TO BATTLEFIELD — {_softBoundaryRemainingSec:F1}s";
            }
            else if (_tdm != null)
            {
                _hudText.text = _mode + "  |  ALPHA " + _tdm.AlphaScore + "  " + seconds / 60 + ":" + (seconds % 60).ToString("00") + "  " + _tdm.BravoScore + " BRAVO";
            }
            else if (_ffa != null)
            {
                int leaderKills = 0;
                foreach (MatchSlotState slot in _ffa.Slots)
                {
                    leaderKills = Mathf.Max(leaderKills, slot.Kills);
                }
                _hudText.text = _mode + "  |  " + seconds / 60 + ":" + (seconds % 60).ToString("00") + "  |  LEAD " + leaderKills;
            }
            else if (_domination != null)
            {
                _hudText.text = _mode + "  |  ALPHA " + _domination.AlphaScore + "  " + seconds / 60 + ":" + (seconds % 60).ToString("00") + "  " + _domination.BravoScore + " BRAVO";
            }
            else if (_level2State != null)
            {
                string toast = _level2ToastTimer > 0f && !string.IsNullOrEmpty(_level2ToastMessage)
                    ? "\n" + _level2ToastMessage
                    : string.Empty;
                string checklist = _level2State.Phase == Level2MissionPhase.OpenOrderObjectives
                    ? _level2State.BuildOpenOrderChecklistText()
                    : _level2State.BuildAct2ChecklistText();
                _hudText.text = _level2State.GetObjectiveLabel()
                    + "  |  " + seconds / 60 + ":" + (seconds % 60).ToString("00")
                    + "\n" + checklist
                    + toast;
            }
            else if (_level3State != null)
            {
                string toast = _level3ToastTimer > 0f && !string.IsNullOrEmpty(_level3ToastMessage)
                    ? "\n" + _level3ToastMessage
                    : string.Empty;
                _hudText.text = _level3State.GetObjectiveLabel()
                    + "  |  " + seconds / 60 + ":" + (seconds % 60).ToString("00")
                    + "\n" + _level3State.BuildChecklistText()
                    + toast;
            }
            else if (_story != null)
            {
                if (_story.Status == StoryMissionStatus.Completed)
                {
                    string nextHint = _storyMissionIndex == 0 ? "  |  [N] LEVEL 2: SIGNAL BLACKOUT" : "  |  [BACKSPACE] MENU";
                    _hudText.text = "SOLO MISSION COMPLETE — " + _story.ActiveMission.Title.ToUpperInvariant()
                        + "  |  KILLS " + _story.EnemiesEliminated + nextHint;
                }
                else if (_story.Status == StoryMissionStatus.Failed)
                {
                    _hudText.text = "SOLO MISSION FAILED — TIME EXPIRED";
                }
                else
                {
                    _hudText.text = "CHECKPOINT " + _story.PrimaryCompletedCount + "/" + _story.ActiveMission.PrimaryTargetCount
                        + "  |  " + seconds / 60 + ":" + (seconds % 60).ToString("00")
                        + "  |  KILLS " + _story.EnemiesEliminated;
                }
            }

            _healthText.text = "HP " + Mathf.CeilToInt(_localHealth).ToString("000");
            if (_healthBarFill != null)
            {
                float ratio = Mathf.Clamp01(_localHealth / 100f);
                _healthBarFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
                _healthBarFill.color = ratio > 0.35f
                    ? new Color(0.18f, 0.88f, 0.96f, 0.95f)
                    : new Color(0.96f, 0.22f, 0.22f, 0.95f);
            }

            UpdateCombatHudAndWaypoints();

            if (_damageFlashOverlay != null)
            {
                _damageFlashAlpha = Mathf.Max(0f, _damageFlashAlpha - Time.deltaTime * 2.2f);
                _damageFlashOverlay.color = new Color(0.92f, 0.08f, 0.08f, _damageFlashAlpha);
            }

            if (_hitMarkerText != null && _hitMarkerTimer > 0f)
            {
                _hitMarkerTimer = Mathf.Max(0f, _hitMarkerTimer - Time.deltaTime);
                Color c = _hitMarkerText.color;
                c.a = Mathf.Clamp01(_hitMarkerTimer / 0.16f);
                _hitMarkerText.color = c;
            }

            if (_sectorHud == null)
            {
                _sectorHud = UnityEngine.Object.FindFirstObjectByType<Level1SectorHudController>();
            }
            if (_sectorHud != null)
            {
                bool showL1 = _story != null && _storyMissionIndex == 0;
                _sectorHud.SetSectorHudVisible(showL1);
                if (showL1)
                {
                    var sectors = LevelOneLayoutBlueprint.GetSectors();
                    int currentSector = Mathf.Clamp(_story.PrimaryCompletedCount + 1, 1, sectors.Count);
                    if (currentSector != _lastPresentedSector)
                    {
                        _lastPresentedSector = currentSector;
                        _sectorHud.GetOrAddObjectivePresenter().UpdateForSector(currentSector);
                    }
                }
            }
        }

        private void UpdateCombatHudAndWaypoints()
        {
            Transform playerTr = ArenaFirstPersonController.ActivePlayerTransform;
            if (playerTr != _cachedPlayerTransform)
            {
                _cachedPlayerTransform = playerTr;
                _cachedFps = playerTr != null ? playerTr.GetComponent<ArenaFirstPersonController>() : null;
                _cachedEquip = playerTr != null ? playerTr.GetComponent<ArenaEquipmentRuntime>() : null;
                _cachedTraversal = playerTr != null ? playerTr.GetComponent<ArenaTraversalController>() : null;
            }

            ArenaFirstPersonController fps = _cachedFps;
            ArenaEquipmentRuntime equip = _cachedEquip;
            ArenaTraversalController traversal = _cachedTraversal;

            if (_combatHudView != null)
            {
                float maxHp = 100f;
                float maxArmour = Mathf.Max(0f, MaxAblativeHealth - maxHp);
                float currentHp = Mathf.Clamp(_localHealth, 0f, maxHp);
                float currentArmour = Mathf.Clamp(_localHealth - maxHp, 0f, maxArmour);

                string meleeId = fps != null ? fps.EquippedMeleeId : string.Empty;
                string grenadeId = fps != null ? fps.EquippedGrenadeId : string.Empty;
                string tacticalId = fps != null ? fps.EquippedTacticalId : string.Empty;

                var snap = new CombatHudSnapshot(
                    health: currentHp,
                    maxHealth: maxHp,
                    armour: currentArmour,
                    maxArmour: maxArmour,
                    weaponName: fps != null ? fps.ActiveWeaponDisplayName : _localWeaponId,
                    currentAmmo: fps != null ? fps.CurrentAmmo : 0,
                    clipSize: fps != null ? fps.ActiveClipSize : 1,
                    isReloading: fps != null && fps.IsReloading,
                    reloadProgress: fps != null ? fps.ReloadProgress : 0f,
                    reloadRemainingSec: fps != null ? fps.ReloadRemainingSec : 0f,
                    meleeName: equip != null ? equip.GetEquipmentDisplayName(meleeId) : meleeId,
                    meleeCooldownRemaining: equip != null ? equip.MeleeCooldownRemaining : 0f,
                    meleeMaxCooldown: equip != null ? equip.MeleeMaxCooldown : 0.6f,
                    grenadeName: equip != null ? equip.GetEquipmentDisplayName(grenadeId) : grenadeId,
                    grenadeCharges: equip != null ? equip.GetRemainingCharges(grenadeId) : 0,
                    grenadeMaxCharges: equip != null ? equip.GetMaxCharges(grenadeId) : 0,
                    grenadeCooldownRemaining: equip != null ? equip.GrenadeCooldownRemaining : 0f,
                    grenadeMaxCooldown: equip != null ? equip.GrenadeMaxCooldown : 4f,
                    tacticalName: equip != null ? equip.GetEquipmentDisplayName(tacticalId) : tacticalId,
                    tacticalCharges: equip != null ? equip.GetRemainingCharges(tacticalId) : 0,
                    tacticalMaxCharges: equip != null ? equip.GetMaxCharges(tacticalId) : 0,
                    tacticalCooldownRemaining: equip != null ? equip.TacticalCooldownRemaining : 0f,
                    tacticalMaxCooldown: equip != null ? equip.TacticalMaxCooldown : 4f,
                    grappleCooldownRemaining: traversal != null ? traversal.GrappleCooldownRemaining : 0f,
                    grappleMaxCooldown: traversal != null ? traversal.GrappleMaxCooldown : 3f,
                    blinkCharges: traversal != null ? traversal.BlinkCharges : 0,
                    blinkMaxCharges: traversal != null ? traversal.BlinkMaxCharges : 0,
                    blinkRechargeRemaining: traversal != null ? traversal.BlinkRechargeRemaining : 0f,
                    blinkRechargeDuration: traversal != null ? traversal.BlinkRechargeDuration : 4.5f,
                    jetFuel: traversal != null ? traversal.JetFuel : 0f,
                    maxJetFuel: traversal != null ? traversal.MaxJetFuel : 100f);

                _combatHudView.Apply(snap);
            }

            if (_waypointOverlay == null)
            {
                return;
            }

            _waypointOverlay.SetCameraAndPlayer(fps != null ? fps.ViewCamera : Camera.main, playerTr);
            if (_cachedArena == null)
            {
                _cachedArena = UnityEngine.Object.FindFirstObjectByType<ArenaRuntimeBootstrap>();
            }
            ArenaRuntimeBootstrap arena = _cachedArena;
            if (arena == null)
            {
                return;
            }

            if (_armourySiege != null)
            {
                if (!_level1WaypointsBound)
                {
                    BindLevel1Waypoints(arena);
                }
                SyncLevel1BeaconStates(arena);
            }
            else if (_level2State != null)
            {
                if (!_level2WaypointsBound)
                {
                    BindLevel2Waypoints(arena);
                }
                SyncLevel2BeaconStates(arena);
            }
            else if (_level3State != null)
            {
                if (!_level3WaypointsBound)
                {
                    BindLevel3Waypoints(arena);
                }
                SyncLevel3BeaconStates(arena);
            }
        }

        private void BindLevel3Waypoints(ArenaRuntimeBootstrap arena)
        {
            _level3WaypointsBound = true;

            for (int i = 0; i < arena.Level3Generators.Count; i++)
            {
                Level3GeneratorActor gen = arena.Level3Generators[i];
                if (gen == null) continue;
                string label = gen.GeneratorId == Level3GeneratorId.Alpha ? "GEN ALPHA" : "GEN BETA";
                ObjectiveHighlightBeacon.AttachOrUpdate(gen.gameObject, new Color(0.16f, 0.94f, 0.96f, 0.36f), 16f);
                _waypointOverlay.RegisterObjective(
                    $"l3_gen_{gen.GeneratorId}",
                    label,
                    gen.transform,
                    new Color(0.16f, 0.94f, 0.96f, 1f),
                    () => gen != null && !gen.IsDestroyed && _level3State != null && _level3State.Phase == Level3MissionPhase.WaveDefense);
            }

            if (arena.Level3BeaconTerminal != null)
            {
                Level3BeaconTerminalActor beacon = arena.Level3BeaconTerminal;
                ObjectiveHighlightBeacon.AttachOrUpdate(beacon.gameObject, new Color(0.16f, 0.92f, 1.0f, 0.42f), 20f);
                _waypointOverlay.RegisterObjective(
                    "l3_beacon",
                    "REINFORCEMENT BEACON",
                    beacon.transform,
                    new Color(0.16f, 0.92f, 1.0f, 1f),
                    () => _level3State != null && (_level3State.Phase == Level3MissionPhase.ReachBastion || _level3State.Phase == Level3MissionPhase.InterRoundModWindow));
            }

            if (arena.Level3ConvoyGate != null)
            {
                Level3ConvoyGateActor gate = arena.Level3ConvoyGate;
                ObjectiveHighlightBeacon.AttachOrUpdate(gate.gameObject, new Color(0.18f, 0.96f, 0.54f, 0.42f), 22f);
                _waypointOverlay.RegisterObjective(
                    "l3_convoy_gate",
                    "CONVOY GATE",
                    gate.transform,
                    new Color(0.18f, 0.96f, 0.54f, 1f),
                    () => _level3State != null && _level3State.Phase == Level3MissionPhase.ConvoyGateOpen);
            }
        }

        private void SyncLevel3BeaconStates(ArenaRuntimeBootstrap arena)
        {
            bool waveActive = _level3State != null && _level3State.Phase == Level3MissionPhase.WaveDefense;
            for (int i = 0; i < arena.Level3Generators.Count; i++)
            {
                Level3GeneratorActor gen = arena.Level3Generators[i];
                if (gen == null) continue;
                gen.GetComponent<ObjectiveHighlightBeacon>()?.SetObjectiveActive(waveActive && !gen.IsDestroyed);
            }

            if (arena.Level3BeaconTerminal != null)
            {
                bool showBeacon = _level3State != null &&
                    (_level3State.Phase == Level3MissionPhase.ReachBastion || _level3State.Phase == Level3MissionPhase.InterRoundModWindow);
                arena.Level3BeaconTerminal.GetComponent<ObjectiveHighlightBeacon>()?.SetObjectiveActive(showBeacon);
            }

            if (arena.Level3ConvoyGate != null)
            {
                bool showGate = _level3State != null && _level3State.Phase == Level3MissionPhase.ConvoyGateOpen;
                arena.Level3ConvoyGate.GetComponent<ObjectiveHighlightBeacon>()?.SetObjectiveActive(showGate);
            }
        }

        private void BindLevel1Waypoints(ArenaRuntimeBootstrap arena)
        {
            _level1WaypointsBound = true;
            if (_level1ArmouryBeaconGo == null)
            {
                _level1ArmouryBeaconGo = new GameObject("L1_ArmouryObjectiveBeacon");
                _level1ArmouryBeaconGo.transform.position = arena.ArmouryCenter;
            }

            ObjectiveHighlightBeacon.AttachOrUpdate(_level1ArmouryBeaconGo, new Color(0.20f, 0.88f, 1.0f, 0.35f), 16f);
            _waypointOverlay.RegisterObjective(
                "l1_armoury",
                "ARMOURY BUNKER",
                _level1ArmouryBeaconGo.transform,
                new Color(0.20f, 0.88f, 1.0f, 1f),
                () => _armourySiege != null && _armourySiege.Phase == Level1ArmourySiegePhase.RouteToArmoury,
                arena.ArmouryCenter);

            for (int i = 0; i < arena.ArmouryDoors.Count; i++)
            {
                ArenaDoor door = arena.ArmouryDoors[i];
                if (door == null) continue;
                int doorIdx = i + 1;
                ObjectiveHighlightBeacon.AttachOrUpdate(door.gameObject, new Color(1.0f, 0.62f, 0.16f, 0.35f), 10f);
                _waypointOverlay.RegisterObjective(
                    $"l1_door_{doorIdx}",
                    $"SEAL BLAST DOOR {doorIdx}",
                    door.transform,
                    new Color(1.0f, 0.62f, 0.16f, 1f),
                    () => _armourySiege != null && _armourySiege.Phase == Level1ArmourySiegePhase.SealDoors && !door.IsSealed);
            }
        }

        private void SyncLevel1BeaconStates(ArenaRuntimeBootstrap arena)
        {
            if (_level1ArmouryBeaconGo != null)
            {
                var beacon = _level1ArmouryBeaconGo.GetComponent<ObjectiveHighlightBeacon>();
                beacon?.SetObjectiveActive(_armourySiege != null && _armourySiege.Phase == Level1ArmourySiegePhase.RouteToArmoury);
            }

            for (int i = 0; i < arena.ArmouryDoors.Count; i++)
            {
                ArenaDoor door = arena.ArmouryDoors[i];
                if (door == null) continue;
                var beacon = door.GetComponent<ObjectiveHighlightBeacon>();
                beacon?.SetObjectiveActive(_armourySiege != null && _armourySiege.Phase == Level1ArmourySiegePhase.SealDoors && !door.IsSealed);
            }
        }

        private void BindLevel2Waypoints(ArenaRuntimeBootstrap arena)
        {
            _level2WaypointsBound = true;

            for (int i = 0; i < arena.Level2PowerCores.Count; i++)
            {
                Level2DestructibleCoreActor core = arena.Level2PowerCores[i];
                if (core == null) continue;
                int idx = i + 1;
                ObjectiveHighlightBeacon.AttachOrUpdate(core.gameObject, new Color(1.0f, 0.45f, 0.12f, 0.35f), 14f);
                _waypointOverlay.RegisterObjective(
                    $"l2_core_{idx}",
                    $"POWER CORE {idx}",
                    core.transform,
                    new Color(1.0f, 0.45f, 0.12f, 1f),
                    () => core != null && !core.IsDestroyed);
            }

            for (int i = 0; i < arena.Level2Interactables.Count; i++)
            {
                Level2InteractableObjectiveActor actor = arena.Level2Interactables[i];
                if (actor == null) continue;
                string label = actor.Kind switch
                {
                    Level2InteractableKind.RelayJammer => "RELAY JAMMER",
                    Level2InteractableKind.IntelServer => "INTEL SERVER",
                    Level2InteractableKind.ConvoyBeacon => "CONVOY BEACON",
                    _ => "OBJECTIVE"
                };
                ObjectiveHighlightBeacon.AttachOrUpdate(actor.gameObject, new Color(0.20f, 0.88f, 1.0f, 0.35f), 16f);
                _waypointOverlay.RegisterObjective(
                    $"l2_obj_{actor.Kind}",
                    label,
                    actor.transform,
                    new Color(0.20f, 0.88f, 1.0f, 1f),
                    () => actor != null && !actor.IsCompleted);
            }

            if (arena.Level2ExtractionLift != null)
            {
                Level2InteractableObjectiveActor lift = arena.Level2ExtractionLift;
                ObjectiveHighlightBeacon.AttachOrUpdate(lift.gameObject, new Color(0.18f, 0.96f, 0.54f, 0.38f), 22f);
                _waypointOverlay.RegisterObjective(
                    "l2_extraction_lift",
                    "TRANSPORT RAMP",
                    lift.transform,
                    new Color(0.18f, 0.96f, 0.54f, 1f),
                    () => _level2State != null && (_level2State.Phase == Level2MissionPhase.ExtractionReady || _level2State.Phase == Level2MissionPhase.ExtractionHold));
            }

            for (int i = 0; i < arena.Level2LaunchClamps.Count; i++)
            {
                Level2InteractableObjectiveActor clamp = arena.Level2LaunchClamps[i];
                if (clamp == null) continue;
                int idx = i + 1;
                string sideLabel = i == 0 ? "LAUNCH CLAMP W" : "LAUNCH CLAMP E";
                ObjectiveHighlightBeacon.AttachOrUpdate(clamp.gameObject, new Color(1.0f, 0.62f, 0.14f, 0.38f), 22f);
                _waypointOverlay.RegisterObjective(
                    $"l2_clamp_{idx}",
                    sideLabel,
                    clamp.transform,
                    new Color(1.0f, 0.62f, 0.14f, 1f),
                    () => _level2State != null && _level2State.Phase == Level2MissionPhase.Act2ClampOverride && clamp != null && !clamp.IsCompleted);
            }

            for (int i = 0; i < arena.Level2ResupplyTerminals.Count; i++)
            {
                Level2ResupplyTerminalActor term = arena.Level2ResupplyTerminals[i];
                if (term == null) continue;
                int idx = i + 1;
                ObjectiveHighlightBeacon.AttachOrUpdate(term.gameObject, new Color(0.32f, 0.98f, 0.88f, 0.32f), 10f);
                _waypointOverlay.RegisterObjective(
                    $"l2_resupply_{idx}",
                    "RESUPPLY TERMINAL",
                    term.transform,
                    new Color(0.32f, 0.98f, 0.88f, 1f),
                    () => term != null && term.IsUnlocked);
            }

            if (arena.Level2Act2ResupplyTerminal != null)
            {
                Level2ResupplyTerminalActor act2Term = arena.Level2Act2ResupplyTerminal;
                ObjectiveHighlightBeacon.AttachOrUpdate(act2Term.gameObject, new Color(0.32f, 0.98f, 0.88f, 0.35f), 12f);
                _waypointOverlay.RegisterObjective(
                    "l2_resupply_act2",
                    "ACT 2 RESUPPLY",
                    act2Term.transform,
                    new Color(0.32f, 0.98f, 0.88f, 1f),
                    () => act2Term != null && act2Term.IsUnlocked);
            }
        }

        private void SyncLevel2BeaconStates(ArenaRuntimeBootstrap arena)
        {
            for (int i = 0; i < arena.Level2PowerCores.Count; i++)
            {
                Level2DestructibleCoreActor core = arena.Level2PowerCores[i];
                if (core == null) continue;
                core.GetComponent<ObjectiveHighlightBeacon>()?.SetObjectiveActive(!core.IsDestroyed);
            }

            for (int i = 0; i < arena.Level2Interactables.Count; i++)
            {
                Level2InteractableObjectiveActor actor = arena.Level2Interactables[i];
                if (actor == null) continue;
                actor.GetComponent<ObjectiveHighlightBeacon>()?.SetObjectiveActive(!actor.IsCompleted);
            }

            bool clampsActivePhase = _level2State != null && _level2State.Phase == Level2MissionPhase.Act2ClampOverride;
            for (int i = 0; i < arena.Level2LaunchClamps.Count; i++)
            {
                Level2InteractableObjectiveActor clamp = arena.Level2LaunchClamps[i];
                if (clamp == null) continue;
                clamp.GetComponent<ObjectiveHighlightBeacon>()?.SetObjectiveActive(clampsActivePhase && !clamp.IsCompleted);
            }

            if (arena.Level2ExtractionLift != null)
            {
                bool liftActive = _level2State != null
                    && (_level2State.Phase == Level2MissionPhase.ExtractionReady || _level2State.Phase == Level2MissionPhase.ExtractionHold);
                arena.Level2ExtractionLift.GetComponent<ObjectiveHighlightBeacon>()?.SetObjectiveActive(liftActive);
            }

            for (int i = 0; i < arena.Level2ResupplyTerminals.Count; i++)
            {
                Level2ResupplyTerminalActor term = arena.Level2ResupplyTerminals[i];
                if (term == null) continue;
                term.GetComponent<ObjectiveHighlightBeacon>()?.SetObjectiveActive(term.IsUnlocked);
            }

            if (arena.Level2Act2ResupplyTerminal != null)
            {
                arena.Level2Act2ResupplyTerminal.GetComponent<ObjectiveHighlightBeacon>()?.SetObjectiveActive(arena.Level2Act2ResupplyTerminal.IsUnlocked);
            }
        }
    }
}
