using System;
using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Combat;
using FPS.Core.Match;
using FPS.Core.Models;
using FPS.Online.Matchmaking;
using FPS.Online.Meta;
using Studio.Core.Foundation;
using UnityEngine;
using UnityEngine.InputSystem;
using VanguardBreach.View.Art;
using VanguardBreach.View.Feel;
using VanguardBreach.View.UI;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Live integration coordinator bridging FPS.Core, FPS.Online, FPS.View.Art, FPS.View.Feel,
    /// FPS.View.UI, and existing Unity.FPS.Game / Unity.FPS.Gameplay actors and weapons.
    /// </summary>
    public sealed class VanguardTdmDirector : MonoBehaviour, IDisposable
    {
        [SerializeField] private string localOperatorId = "op_vanguard";
        [SerializeField] private string localWeaponId = "wpn_ar9_pulse";
        [SerializeField] private MasterySkinTier masterySkinTier = MasterySkinTier.CobaltCircuit;
        [SerializeField] private bool initializeOnStart = true;
        [SerializeField] private GameMode selectedGameMode = GameMode.TeamDeathmatch;
        [SerializeField] private MapLayout selectedMapLayout = MapLayout.Core;

        private DefaultCatalogRegistry _catalog;
        private TdmMatchEngine _matchEngine;
        private FreeForAllMatchEngine _freeForAllMatchEngine;
        private DominationMatchEngine _dominationMatchEngine;
        private FPS.Online.Matchmaking.BotBackfillCoordinator _backfillCoordinator;
        private PlayerProgressionService _progression;
        private MatchTelemetryBuffer _telemetry;
        private ProceduralTacticalTextures _textures;
        private Material _activeWeaponMaterial;
        private Material _activeBarrierMaterial;
        private Material _activeSilhouetteMaterial;
        private MaterialPropertyBlock _weaponPropertyBlock;
        private TdmHudRefs _hudRefs;
        private ResolvedWeaponStats _resolvedWeaponStats;

        private Renderer[] _weaponRenderers = Array.Empty<Renderer>();
        private bool _disposed;

        public DefaultCatalogRegistry Catalog => _catalog;
        public TdmMatchEngine MatchEngine => _matchEngine;
        public FPS.Online.Matchmaking.BotBackfillCoordinator BackfillCoordinator => _backfillCoordinator;
        public TdmHudRefs HudRefs => _hudRefs;
        public ProceduralTacticalTextures TacticalTextures => _textures;
        public ResolvedWeaponStats ResolvedWeaponStats => _resolvedWeaponStats;
        public Material ActiveWeaponMaterial => _activeWeaponMaterial;
        public Material ActiveBarrierMaterial => _activeBarrierMaterial;
        public Material ActiveSilhouetteMaterial => _activeSilhouetteMaterial;
        public GameMode SelectedGameMode => selectedGameMode;
        public MapLayout SelectedMapLayout => selectedMapLayout;
        public GameModeConfig SelectedGameModeConfig => GameModeConfig.ForModeAndLayout(selectedGameMode, selectedMapLayout);
        public FreeForAllMatchEngine FreeForAllMatchEngine => _freeForAllMatchEngine;
        public DominationMatchEngine DominationMatchEngine => _dominationMatchEngine;

        public void SelectGameMode(GameMode mode)
        {
            selectedGameMode = mode;
        }

        private void Start()
        {
            int savedMode = PlayerPrefs.GetInt(StudioBootstrap.SelectedGameModePrefKey, (int)GameMode.TeamDeathmatch);
            if (savedMode >= (int)GameMode.TeamDeathmatch && savedMode <= (int)GameMode.Story)
            {
                selectedGameMode = (GameMode)savedMode;
            }

            int savedLayout = PlayerPrefs.GetInt(StudioBootstrap.SelectedMapLayoutPrefKey, (int)MapLayout.Core);
            if (savedLayout >= (int)MapLayout.Core && savedLayout <= (int)MapLayout.Warfront)
            {
                selectedMapLayout = (MapLayout)savedLayout;
            }
            if (!GameModeConfig.IsLayoutSupportedForMode(selectedGameMode, selectedMapLayout))
            {
                selectedMapLayout = MapLayout.Full;
            }

            if (initializeOnStart)
            {
                string savedOperator = PlayerPrefs.GetString(StudioBootstrap.SelectedOperatorPrefKey, localOperatorId);
                string savedWeapon = PlayerPrefs.GetString(StudioBootstrap.SelectedPrimaryWeaponPrefKey, localWeaponId);
                InitializeOfflineMatch(savedOperator, savedWeapon, masterySkinTier);
                BindSceneActorsIfPresent();
            }
        }

        public void InitializeOfflineMatch(
            string operatorId = "op_vanguard",
            string primaryWeaponId = "wpn_ar9_pulse",
            MasterySkinTier skinTier = MasterySkinTier.CobaltCircuit,
            IEnumerable<string> equippedModIds = null)
        {
            localOperatorId = string.IsNullOrEmpty(operatorId) ? "op_vanguard" : operatorId;
            localWeaponId = string.IsNullOrEmpty(primaryWeaponId) ? "wpn_ar9_pulse" : primaryWeaponId;
            masterySkinTier = skinTier;

            string selectedMapId = PlayerPrefs.GetString(StudioBootstrap.SelectedMapIdPrefKey, "arena_foundry");
            if (!GameModeConfig.IsLayoutSupportedForMode(selectedGameMode, selectedMapLayout))
            {
                selectedMapLayout = MapLayout.Full;
            }
            GameModeConfig modeConfig = GameModeConfig.ForModeAndLayout(selectedGameMode, selectedMapLayout);

            _catalog = new DefaultCatalogRegistry(OperatorCatalogLoader.LoadOrDefault());
            _matchEngine = new TdmMatchEngine(
                "match_offline_" + selectedGameMode.ToString().ToLowerInvariant(),
                selectedMapId,
                selectedMapLayout);
            _freeForAllMatchEngine = selectedGameMode == GameMode.FreeForAll ? new FreeForAllMatchEngine(modeConfig) : null;
            _dominationMatchEngine = selectedGameMode == GameMode.Domination ? new DominationMatchEngine(modeConfig) : null;
            _progression = new PlayerProgressionService();
            _telemetry = new MatchTelemetryBuffer();

            if (MatchmakingQueueOverlay.PendingCoordinator != null)
            {
                _backfillCoordinator = MatchmakingQueueOverlay.PendingCoordinator;
                MatchmakingQueueOverlay.ClearPendingCoordinator();
            }
            else
            {
                _backfillCoordinator = new FPS.Online.Matchmaking.BotBackfillCoordinator();
                _backfillCoordinator.LaunchOfflineSoloVsBots(
                    "local_player",
                    "PlayerOne",
                    localOperatorId,
                    localWeaponId);
            }

            int assignCount = Math.Min(FPS.Online.Matchmaking.BotBackfillCoordinator.TotalSlots, _matchEngine.SlotCount);
            for (int i = 0; i < assignCount; i++)
            {
                FPS.Online.Matchmaking.MatchSlotState onlineSlot = _backfillCoordinator.Slots[i];
                TeamId team = onlineSlot.Team == 0 ? TeamId.Alpha : TeamId.Bravo;
                CombatantType type = onlineSlot.OccupantType == SlotOccupantType.Human
                    ? CombatantType.Human
                    : CombatantType.Bot;

                float maxHp = 100f;
                if (_catalog.TryGetOperator(onlineSlot.OperatorId, out OperatorDefinition opDef))
                {
                    maxHp = opDef.BaseMaxHealth + opDef.BaseMaxArmor;
                }

                _matchEngine.AssignSlot(
                    i,
                    team,
                    type,
                    onlineSlot.PlayerId,
                    onlineSlot.DisplayName,
                    onlineSlot.OperatorId,
                    onlineSlot.PrimaryWeaponId,
                    maxHp);
            }

            _matchEngine.StartMatch(GameModeConfig.ForModeAndLayout(GameMode.TeamDeathmatch, selectedMapLayout));

            // Resolve weapon stats + signature mod via FPS.Core
            if (_catalog.TryGetWeapon(localWeaponId, out WeaponDefinition weaponDef))
            {
                var mods = new List<WeaponAttachmentMod>();
                if (equippedModIds != null)
                {
                    foreach (string modId in equippedModIds)
                    {
                        if (_catalog.TryGetMod(modId, out WeaponAttachmentMod mod))
                        {
                            mods.Add(mod);
                        }
                    }
                }

                _resolvedWeaponStats = WeaponStatResolver.Resolve(weaponDef, mods);
            }

            // Build URP materials via Lane 1 (FPS.View.Art)
            _textures = new ProceduralTacticalTextures(256);
            _activeWeaponMaterial = WeaponMasteryMaterialBuilder.CreateWeaponMaterial(
                localOperatorId,
                masterySkinTier,
                TeamAffiliation.Alpha,
                _textures);
            _activeBarrierMaterial = WeaponMasteryMaterialBuilder.CreateHoloBarrierMaterial(
                TeamAffiliation.Alpha,
                _textures);
            _activeSilhouetteMaterial = WeaponMasteryMaterialBuilder.CreateOperatorSilhouetteMaterial(
                localOperatorId,
                TeamAffiliation.Alpha);
            _weaponPropertyBlock = new MaterialPropertyBlock();
            WeaponMasteryMaterialBuilder.ApplyWeaponPreset(
                _weaponPropertyBlock,
                localOperatorId,
                masterySkinTier,
                TeamAffiliation.Alpha);

            // Build Adaptive HUD + Feel via Lane 3 (FPS.View.Feel & FPS.View.UI)
            _hudRefs = TdmHudBuilder.BuildHud(transform);
            if (ServiceLocator.TryGet<ISaveService>(out ISaveService saveService))
            {
                _hudRefs.EditorController.SetSaveService(saveService);
                _hudRefs.EditorController.LoadActiveLayout();
            }

            // Hide touch controls on desktop unless running on an actual mobile platform.
            // Desktop browsers on touch-capable Windows PCs report Touchscreen.current != null.
            if (Application.isPlaying && !Application.isMobilePlatform && _hudRefs.SafeAreaRoot != null)
            {
                Transform touchLayer = _hudRefs.SafeAreaRoot.Find("HudControlsLayer");
                if (touchLayer != null)
                {
                    touchLayer.gameObject.SetActive(false);
                }
            }

            if (selectedGameMode == GameMode.Story && _hudRefs.KillFeedText != null)
            {
                _hudRefs.KillFeedText.transform.parent.gameObject.SetActive(false);
            }

            if (_resolvedWeaponStats != null && _hudRefs.AutoFireCoordinator != null)
            {
                _hudRefs.AutoFireCoordinator.ConfigureWeapon(
                    _resolvedWeaponStats.AutoFireMaxRangeMeters,
                    _resolvedWeaponStats.AutoFireAllowed);
                _hudRefs.AutoFireCoordinator.SetLocalAffiliation(0);
            }

            _telemetry.TrackMatchStart(
                _matchEngine.MatchId,
                _matchEngine.ArenaId,
                isOfflineBotMatch: true,
                humanCount: 1,
                botCount: 7);

            RefreshHudDisplay();
        }

        public void BindSceneActorsIfPresent()
        {
            // Legacy Unity.FPS.Gameplay actors removed; scene bindings handled by VanguardBreach controllers.
        }

        public void ApplyResolvedStatsToActiveWeapon()
        {
            // Stats are read directly from ResolvedWeaponStats by active weapon controllers.
        }

        public void RecordEliminationAndSyncHud(
            int killerSlot,
            int victimSlot,
            string weaponId,
            bool isHeadshot = false,
            bool isSignatureKill = false)
        {
            if (_matchEngine == null)
            {
                return;
            }

            KillFeedEntry entry = _matchEngine.RecordElimination(
                killerSlot,
                victimSlot,
                weaponId,
                isHeadshot,
                isSignatureKill);

            if (entry != null && _hudRefs != null && _hudRefs.CombatJuiceFeedback != null)
            {
                HitmarkerKind kind = isHeadshot ? HitmarkerKind.Headshot : HitmarkerKind.Kill;
                _hudRefs.CombatJuiceFeedback.TriggerHitmarker(kind, dispatchAudio: true);
            }

            RefreshHudDisplay();
        }

        private void Update()
        {
            if (_matchEngine == null)
            {
                return;
            }

            _matchEngine.Tick(Time.deltaTime);
            UpdateAutoFireAndWeaponShaders(Time.deltaTime);
            RefreshHudDisplay();
        }

        private void UpdateAutoFireAndWeaponShaders(float deltaTime)
        {
            if (_hudRefs == null || _hudRefs.AutoFireCoordinator == null)
            {
                return;
            }

            TargetAcquisitionInfo targetInfo = default;

            _hudRefs.AutoFireCoordinator.Tick(deltaTime, targetInfo);
        }

        public void RefreshHudDisplay()
        {
            if (_hudRefs == null || _matchEngine == null)
            {
                return;
            }

            if (_hudRefs.ScoreBarText != null)
            {
                int totalSec = Mathf.CeilToInt(_matchEngine.RemainingSeconds);
                int mins = totalSec / 60;
                int secs = totalSec % 60;
                _hudRefs.ScoreBarText.text = selectedGameMode == GameMode.Story
                    ? "SOLO CAMPAIGN  |  BREACH DRILL"
                    : $"ALPHA {_matchEngine.AlphaScore}  |  {mins:00}:{secs:00}  |  {_matchEngine.BravoScore} BRAVO";
            }

            if (_hudRefs.KillFeedText != null)
            {
                IReadOnlyList<KillFeedEntry> feed = _matchEngine.GetRecentKillFeed();
                if (feed.Count > 0)
                {
                    KillFeedEntry latest = feed[feed.Count - 1];
                    string killerName = _matchEngine.Slots[latest.KillerSlot].DisplayName;
                    string victimName = _matchEngine.Slots[latest.VictimSlot].DisplayName;
                    _hudRefs.KillFeedText.text = $"{killerName} [{latest.WeaponId}] {victimName}";
                }
            }
        }

        private void OnDestroy()
        {
            Dispose();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _textures?.Dispose();

            DestroyObjectSafe(_activeWeaponMaterial);
            DestroyObjectSafe(_activeBarrierMaterial);
            DestroyObjectSafe(_activeSilhouetteMaterial);
            _activeWeaponMaterial = null;
            _activeBarrierMaterial = null;
            _activeSilhouetteMaterial = null;
        }

        private static void DestroyObjectSafe(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }
    }
}
