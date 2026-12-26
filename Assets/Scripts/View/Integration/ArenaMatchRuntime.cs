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
        private float _remaining;
        private float _localHealth = 100f;
        private float _respawnTimer;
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

        public GameMode Mode => _mode;
        public StoryMissionEngine StoryEngine => _story;

        private void Start()
        {
            int savedMode = PlayerPrefs.GetInt(StudioBootstrap.SelectedGameModePrefKey, (int)GameMode.TeamDeathmatch);
            _mode = (GameMode)Mathf.Clamp(savedMode, (int)GameMode.TeamDeathmatch, (int)GameMode.Story);
            GameModeConfig config = GameModeConfig.ForMode(_mode);
            matchDurationSec = config.MatchDurationSec;
            scoreLimit = config.ScoreLimit;
            _remaining = matchDurationSec;
            _localOperatorId = PlayerPrefs.GetString(StudioBootstrap.SelectedOperatorPrefKey, _localOperatorId);
            _localWeaponId = PlayerPrefs.GetString(StudioBootstrap.SelectedPrimaryWeaponPrefKey, _localWeaponId);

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
                    }
                    break;
                case GameMode.FreeForAll:
                    _ffa = new FreeForAllMatchEngine();
                    for (int i = 0; i < FreeForAllMatchEngine.TotalSlots; i++)
                    {
                        _ffa.AssignSlot(i, i == 0 ? "local_player" : "bot_" + i, i == 0 ? "PlayerOne" : "BOT-" + i,
                            i == 0 ? _localOperatorId : "op_vanguard", i == 0 ? _localWeaponId : "wpn_ar9_pulse");
                    }
                    break;
                case GameMode.Domination:
                    _domination = new DominationMatchEngine();
                    break;
                default:
                    _tdm = new TdmMatchEngine("match_offline_tdm", "arena_foundry", 8);
                    for (int i = 0; i < TdmMatchEngine.TotalSlots; i++)
                    {
                        TeamId team = i < TdmMatchEngine.SlotsPerTeam ? TeamId.Alpha : TeamId.Bravo;
                        _tdm.AssignSlot(i, team, i == 0 ? CombatantType.Human : CombatantType.Bot,
                            i == 0 ? "local_player" : "bot_" + i,
                            i == 0 ? "PlayerOne" : "BOT-" + i,
                            i == 0 ? _localOperatorId : "op_aegis",
                            i == 0 ? _localWeaponId : "wpn_ar9_pulse");
                    }
                    _tdm.StartMatch(scoreLimit, matchDurationSec);
                    break;
            }

            CreateHud();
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
            GameObject local = GameObject.Find("Local_Player");
            if (local == null)
            {
                return;
            }

            for (int i = 0; i < arena.CapturePoints.Count; i++)
            {
                float localDistance = Vector3.Distance(local.transform.position, arena.CapturePoints[i]);
                int bravoNearby = 0;

                foreach (ArenaRuntimeBootstrap.BotRuntime bot in arena.Bots)
                {
                    if (bot.Team == TeamId.Bravo && Vector3.Distance(bot.Instance.transform.position, arena.CapturePoints[i]) < 4f)
                    {
                        bravoNearby++;
                    }
                }

                if (localDistance < 4f && bravoNearby == 0)
                {
                    _domination.SetCaptureOwner(i, TeamId.Alpha);
                }
                else if (bravoNearby > 0 && localDistance >= 4f)
                {
                    _domination.SetCaptureOwner(i, TeamId.Bravo);
                }
            }
        }

        /// <summary>Temporary: local player cannot take damage. Set false to restore.</summary>
        public static bool LocalPlayerInvincible = true;
        public const float MaxAblativeHealth = 135f;

        public float LocalHealth => _localHealth;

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
            if (LocalPlayerInvincible || _localHealth <= 0f)
            {
                return;
            }

            _localHealth = Mathf.Max(0f, _localHealth - damage);
            _damageFlashAlpha = Mathf.Max(_damageFlashAlpha, 0.45f);
            if (_localHealth <= 0f)
            {
                _respawnTimer = 3f;
                GameObject local = GameObject.Find("Local_Player");
                if (local != null)
                {
                    local.SetActive(false);
                }
            }
        }

        public void RecordElimination(int killerSlot, string victimName, bool isHeadshot = false)
        {
            string activeWeaponId = GetActiveLocalWeaponId();

            if (_tdm != null)
            {
                int victimSlot = FindVictimSlot(victimName);
                if (victimSlot >= 0)
                {
                    _tdm.RecordElimination(killerSlot >= 0 ? killerSlot : 0, victimSlot, activeWeaponId, isHeadshot, false);
                }
            }
            else if (_ffa != null)
            {
                int victimSlot = -1;
                string numeric = victimName.Replace("BOT_", string.Empty);
                if (int.TryParse(numeric, out int botNumber))
                {
                    victimSlot = Mathf.Clamp(botNumber, 1, 7);
                }

                if (victimSlot >= 0)
                {
                    _ffa.RecordElimination(0, victimSlot);
                }
            }
            else if (_story != null && killerSlot == 0)
            {
                _story.RecordEnemyEliminated(wasHeadshot: isHeadshot);
            }

            if (killerSlot == 0)
            {
                int xp = WeaponProgressionTrack.XpPerKill + (isHeadshot ? WeaponProgressionTrack.XpPerHeadshotKillBonus : 0);
                AwardWeaponXp(activeWeaponId, xp);
            }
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

        private int FindVictimSlot(string victimName)
        {
            if (victimName.StartsWith("BOT_"))
            {
                string number = victimName.Substring(4);
                if (int.TryParse(number, out int n))
                {
                    return Mathf.Clamp(n + 3, 4, 7);
                }
            }
            return -1;
        }

        private void RespawnLocalPlayer()
        {
            _localHealth = 100f;
            GameObject local = GameObject.Find("Local_Player");
            if (local != null)
            {
                var arena = UnityEngine.Object.FindFirstObjectByType<ArenaRuntimeBootstrap>();
                local.transform.position = arena != null && arena.AlphaSpawns.Count > 0
                    ? arena.AlphaSpawns[UnityEngine.Random.Range(0, arena.AlphaSpawns.Count)]
                    : Vector3.zero;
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
            if (_hasTdmDirector && _hudText != null)
            {
                _hudText.gameObject.SetActive(false);
            }
        }

        public void NotifyHitMarker(bool isHeadshot)
        {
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

            if (_tdm != null)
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
    }
}
