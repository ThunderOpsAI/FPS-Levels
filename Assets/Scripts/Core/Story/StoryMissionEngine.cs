using System;
using System.Collections.Generic;
using System.IO;
using FPS.Core.Catalog;

namespace FPS.Core.Story
{
    public enum StoryMissionArchetype
    {
        EscortDataCarrier = 0,
        StealthSabotage = 1,
        GeneratorWaveDefense = 2,
        SplitArenaTracking = 3,
        MultiPhaseFinale = 4
    }

    public enum StoryDifficulty
    {
        Standard = 0,
        Hard = 1
    }

    public enum StoryMissionStatus
    {
        NotStarted = 0,
        InProgress = 1,
        InterRoundModSelect = 2,
        TimedEscape = 3,
        Completed = 4,
        Failed = 5
    }

    public sealed class StoryMissionDefinition
    {
        public string Id { get; }
        public int MissionNumber { get; }
        public string Title { get; }
        public StoryMissionArchetype Archetype { get; }
        public string SceneName { get; }
        public string Briefing { get; }
        public string RecommendedOperatorId { get; }
        public string RecommendedWeaponId { get; }
        public string PrimaryObjectiveTitle { get; }
        public int PrimaryTargetCount { get; }
        public string SideObjectiveId { get; }
        public string SideObjectiveTitle { get; }
        public int SideObjectiveScrapReward { get; }
        public int BaseCompletionXp { get; }
        public int BaseCompletionScrap { get; }
        public int HardModeScrapBonus { get; }
        public float HardModeEnemyDamageMultiplier { get; }
        public float HardModeEnemyHealthMultiplier { get; }
        public string CosmeticRewardBannerId { get; }
        public string HardModeBannerId { get; }
        public IReadOnlyList<string> Checkpoints { get; }

        public StoryMissionDefinition(
            string id,
            int missionNumber,
            string title,
            StoryMissionArchetype archetype,
            string sceneName,
            string briefing,
            string recommendedOperatorId,
            string recommendedWeaponId,
            string primaryObjectiveTitle,
            int primaryTargetCount,
            string sideObjectiveId,
            string sideObjectiveTitle,
            int sideObjectiveScrapReward,
            int baseCompletionXp,
            int baseCompletionScrap,
            int hardModeScrapBonus,
            float hardModeEnemyDamageMultiplier,
            float hardModeEnemyHealthMultiplier,
            string cosmeticRewardBannerId,
            string hardModeBannerId,
            IReadOnlyList<string> checkpoints)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            MissionNumber = missionNumber;
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Archetype = archetype;
            SceneName = sceneName ?? string.Empty;
            Briefing = briefing ?? string.Empty;
            RecommendedOperatorId = recommendedOperatorId ?? "op_vanguard";
            RecommendedWeaponId = recommendedWeaponId ?? "wpn_ar9_pulse";
            PrimaryObjectiveTitle = primaryObjectiveTitle ?? string.Empty;
            PrimaryTargetCount = Math.Max(1, primaryTargetCount);
            SideObjectiveId = sideObjectiveId ?? string.Empty;
            SideObjectiveTitle = sideObjectiveTitle ?? string.Empty;
            SideObjectiveScrapReward = Math.Max(0, sideObjectiveScrapReward);
            BaseCompletionXp = Math.Max(0, baseCompletionXp);
            BaseCompletionScrap = Math.Max(0, baseCompletionScrap);
            HardModeScrapBonus = Math.Max(0, hardModeScrapBonus);
            HardModeEnemyDamageMultiplier = Math.Max(1.0f, hardModeEnemyDamageMultiplier);
            HardModeEnemyHealthMultiplier = Math.Max(1.0f, hardModeEnemyHealthMultiplier);
            CosmeticRewardBannerId = cosmeticRewardBannerId ?? string.Empty;
            HardModeBannerId = hardModeBannerId ?? string.Empty;
            Checkpoints = checkpoints ?? Array.Empty<string>();
        }
    }

    public readonly struct StoryCheckpointSnapshot
    {
        public string CheckpointId { get; }
        public int PrimaryCompletedCount { get; }
        public float ElapsedSeconds { get; }
        public bool SideObjectiveStillEligible { get; }
        public int AlarmsTriggered { get; }
        public int CurrentWave { get; }
        public int ObstaclesCleared { get; }
        public int ClimbsCompleted { get; }
        public int VaultsCompleted { get; }
        public int JumpGapsCleared { get; }
        public int ZiplinesUsed { get; }
        public int JumpPadsUsed { get; }
        public int HazardHitsTaken { get; }

        public StoryCheckpointSnapshot(
            string checkpointId,
            int primaryCompletedCount,
            float elapsedSeconds,
            bool sideObjectiveStillEligible,
            int alarmsTriggered,
            int currentWave)
            : this(checkpointId, primaryCompletedCount, elapsedSeconds, sideObjectiveStillEligible, alarmsTriggered, currentWave,
                0, 0, 0, 0, 0, 0, 0)
        {
        }

        public StoryCheckpointSnapshot(
            string checkpointId,
            int primaryCompletedCount,
            float elapsedSeconds,
            bool sideObjectiveStillEligible,
            int alarmsTriggered,
            int currentWave,
            int obstaclesCleared,
            int climbsCompleted,
            int vaultsCompleted,
            int jumpGapsCleared,
            int ziplinesUsed,
            int jumpPadsUsed,
            int hazardHitsTaken)
        {
            CheckpointId = checkpointId ?? string.Empty;
            PrimaryCompletedCount = primaryCompletedCount;
            ElapsedSeconds = elapsedSeconds;
            SideObjectiveStillEligible = sideObjectiveStillEligible;
            AlarmsTriggered = alarmsTriggered;
            CurrentWave = currentWave;
            ObstaclesCleared = obstaclesCleared;
            ClimbsCompleted = climbsCompleted;
            VaultsCompleted = vaultsCompleted;
            JumpGapsCleared = jumpGapsCleared;
            ZiplinesUsed = ziplinesUsed;
            JumpPadsUsed = jumpPadsUsed;
            HazardHitsTaken = hazardHitsTaken;
        }
    }

    public sealed class StoryMissionSummary
    {
        public string MissionId { get; }
        public StoryDifficulty Difficulty { get; }
        public bool Succeeded { get; }
        public bool SideObjectiveCompleted { get; }
        public float ElapsedSeconds { get; }
        public int EnemiesEliminated { get; }
        public int Headshots { get; }
        public int TotalXpAwarded { get; }
        public int TotalScrapAwarded { get; }
        public string UnlockedCosmeticBannerId { get; }
        public bool UnlockedHardMode { get; }

        public StoryMissionSummary(
            string missionId,
            StoryDifficulty difficulty,
            bool succeeded,
            bool sideObjectiveCompleted,
            float elapsedSeconds,
            int enemiesEliminated,
            int headshots,
            int totalXpAwarded,
            int totalScrapAwarded,
            string unlockedCosmeticBannerId,
            bool unlockedHardMode)
        {
            MissionId = missionId ?? string.Empty;
            Difficulty = difficulty;
            Succeeded = succeeded;
            SideObjectiveCompleted = sideObjectiveCompleted;
            ElapsedSeconds = elapsedSeconds;
            EnemiesEliminated = enemiesEliminated;
            Headshots = headshots;
            TotalXpAwarded = totalXpAwarded;
            TotalScrapAwarded = totalScrapAwarded;
            UnlockedCosmeticBannerId = unlockedCosmeticBannerId ?? string.Empty;
            UnlockedHardMode = unlockedHardMode;
        }
    }

    /// <summary>
    /// Pure C# data-driven registry for the 5-level offline Story Campaign.
    /// </summary>
    public sealed class StoryMissionRegistry
    {
        public const string DefaultCatalogRelativePath = "Catalogs/missions.json";

        private readonly List<StoryMissionDefinition> _ordered;
        private readonly Dictionary<string, StoryMissionDefinition> _byId;

        public int Count => _ordered.Count;

        public StoryMissionRegistry(IEnumerable<StoryMissionDefinition> missions)
        {
            if (missions == null) throw new ArgumentNullException(nameof(missions));
            _ordered = new List<StoryMissionDefinition>();
            _byId = new Dictionary<string, StoryMissionDefinition>(StringComparer.Ordinal);

            foreach (StoryMissionDefinition m in missions)
            {
                if (m == null) throw new ArgumentException("Mission entry cannot be null.", nameof(missions));
                if (_byId.ContainsKey(m.Id)) throw new ArgumentException($"Duplicate mission id '{m.Id}'.", nameof(missions));
                _byId.Add(m.Id, m);
                _ordered.Add(m);
            }
        }

        public IReadOnlyList<StoryMissionDefinition> GetAll() => _ordered;

        public bool TryGet(string missionId, out StoryMissionDefinition definition)
        {
            if (string.IsNullOrEmpty(missionId))
            {
                definition = null;
                return false;
            }

            return _byId.TryGetValue(missionId, out definition);
        }

        public static StoryMissionRegistry LoadFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path cannot be empty.", nameof(filePath));
            }

            return FromJson(File.ReadAllText(filePath));
        }

        public static StoryMissionRegistry FromJson(string json)
        {
            Dictionary<string, object> root = SimpleJsonParser.ParseObject(json);
            if (!root.TryGetValue("missions", out object rawMissions) || !(rawMissions is List<object> entries))
            {
                throw new FormatException("Mission catalog JSON must contain a 'missions' array.");
            }

            var list = new List<StoryMissionDefinition>(entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                if (!(entries[i] is Dictionary<string, object> obj))
                {
                    throw new FormatException($"Mission entry at index {i} must be an object.");
                }

                string id = ReadString(obj, "id", $"mission_{i}");
                int num = ReadInt(obj, "missionNumber", i + 1);
                string title = ReadString(obj, "title", id);
                string archStr = ReadString(obj, "archetype", nameof(StoryMissionArchetype.EscortDataCarrier));
                if (!Enum.TryParse(archStr, true, out StoryMissionArchetype arch))
                {
                    throw new FormatException($"Unknown StoryMissionArchetype '{archStr}' in mission '{id}'.");
                }

                var checkpoints = new List<string>();
                if (obj.TryGetValue("checkpoints", out object rawCp) && rawCp is List<object> cpList)
                {
                    for (int c = 0; c < cpList.Count; c++)
                    {
                        if (cpList[c] is string s && !string.IsNullOrWhiteSpace(s))
                        {
                            checkpoints.Add(s);
                        }
                    }
                }

                list.Add(new StoryMissionDefinition(
                    id: id,
                    missionNumber: num,
                    title: title,
                    archetype: arch,
                    sceneName: ReadString(obj, "sceneName", string.Empty),
                    briefing: ReadString(obj, "briefing", string.Empty),
                    recommendedOperatorId: ReadString(obj, "recommendedOperatorId", "op_vanguard"),
                    recommendedWeaponId: ReadString(obj, "recommendedWeaponId", "wpn_ar9_pulse"),
                    primaryObjectiveTitle: ReadString(obj, "primaryObjectiveTitle", string.Empty),
                    primaryTargetCount: ReadInt(obj, "primaryTargetCount", 3),
                    sideObjectiveId: ReadString(obj, "sideObjectiveId", string.Empty),
                    sideObjectiveTitle: ReadString(obj, "sideObjectiveTitle", string.Empty),
                    sideObjectiveScrapReward: ReadInt(obj, "sideObjectiveScrapReward", 45),
                    baseCompletionXp: ReadInt(obj, "baseCompletionXp", 250),
                    baseCompletionScrap: ReadInt(obj, "baseCompletionScrap", 90),
                    hardModeScrapBonus: ReadInt(obj, "hardModeScrapBonus", 60),
                    hardModeEnemyDamageMultiplier: ReadFloat(obj, "hardModeEnemyDamageMultiplier", 1.35f),
                    hardModeEnemyHealthMultiplier: ReadFloat(obj, "hardModeEnemyHealthMultiplier", 1.25f),
                    cosmeticRewardBannerId: ReadString(obj, "cosmeticRewardBannerId", string.Empty),
                    hardModeBannerId: ReadString(obj, "hardModeBannerId", string.Empty),
                    checkpoints: checkpoints));
            }

            return new StoryMissionRegistry(list);
        }

        public static StoryMissionRegistry CreateDefault()
        {
            return new StoryMissionRegistry(new[]
            {
                new StoryMissionDefinition(
                    "story_01_breach_drill", 1, "Breach Drill", StoryMissionArchetype.EscortDataCarrier,
                    "Story01_BreachDrill",
                    "Escort the autonomous Data Carrier across the 144m Foundry Sector 4 complex, navigating entry trenches, cargo yards, climb towers, conduit bridges, and reactor catwalks while neutralizing ambush squads.",
                    "op_vanguard", "wpn_ar9_pulse",
                    "Escort Data Carrier to Extraction Dock (6 Checkpoints)", 6,
                    "side_01_no_stall", "Keep Data Carrier moving with 0 stalls and clear under 360s", 45,
                    250, 90, 60, 1.35f, 1.25f,
                    "banner_story_01_breach", "banner_story_01_hard",
                    new[] { "cp_entry_trench", "cp_cargo_yard", "cp_climb_tower", "cp_conduit_bridge", "cp_reactor_catwalk", "cp_extraction_dock" }),

                new StoryMissionDefinition(
                    "story_02_signal_blackout", 2, "Signal Blackout", StoryMissionArchetype.StealthSabotage,
                    "Story02_SignalBlackout",
                    "Infiltrate Relay Array 09 as Phantom. Sabotage all 3 uplink transceivers before lockdown reinforcements seal the rooftop.",
                    "op_phantom", "wpn_vectork_smg",
                    "Sabotage 3 Signal Uplink Nodes", 3,
                    "side_02_ghost_clear", "Complete mission with 0 security alarms triggered", 55,
                    300, 110, 75, 1.40f, 1.25f,
                    "banner_story_02_blackout", "banner_story_02_hard",
                    new[] { "cp_perimeter_vent", "cp_server_atrium", "cp_uplink_roof" }),

                new StoryMissionDefinition(
                    "story_03_hold_the_line", 3, "Hold the Line", StoryMissionArchetype.GeneratorWaveDefense,
                    "Story03_HoldTheLine",
                    "Anchor the Substation Core as Aegis. Defend both power generators across 3 escalating assault waves using inter-round Mod Stations.",
                    "op_aegis", "wpn_breacher12_shotgun",
                    "Survive 3 Assault Waves with >= 1 Generator Intact", 3,
                    "side_03_generator_integrity", "Keep both generators above 60% integrity", 65,
                    350, 125, 85, 1.45f, 1.35f,
                    "banner_story_03_bastion", "banner_story_03_hard",
                    new[] { "cp_wave_1_prep", "cp_wave_2_mod_window", "cp_wave_3_mod_window" }),

                new StoryMissionDefinition(
                    "story_04_pulse_hunt", 4, "Pulse Hunt", StoryMissionArchetype.SplitArenaTracking,
                    "Story04_PulseHunt",
                    "Lead the split-wing sweep as Pulse. Track the cloaked Roaming Elite across East and West wings using tactical scans and neutralize it.",
                    "op_pulse", "wpn_longbow_rail",
                    "Scan 3 Bio-Traces and Neutralize the Roaming Elite", 4,
                    "side_04_no_ally_down", "Finish the hunt with zero squadmates downed", 70,
                    400, 140, 95, 1.45f, 1.40f,
                    "banner_story_04_triage", "banner_story_04_hard",
                    new[] { "cp_wing_junction", "cp_bio_trace_lock", "cp_elite_showdown" }),

                new StoryMissionDefinition(
                    "story_05_vanguard_breach", 5, "Vanguard Breach", StoryMissionArchetype.MultiPhaseFinale,
                    "Story05_VanguardBreach",
                    "Storm the Citadel Command Nexus: capture the Command Core, defeat the Boss Operator Bot, and escape before the 60s reactor purge.",
                    "op_vanguard", "wpn_ar9_pulse",
                    "Capture Core -> Defeat Boss Operator -> Escape in 60s", 3,
                    "side_05_fast_escape", "Reach extraction shuttle with at least 20s remaining", 90,
                    550, 180, 120, 1.55f, 1.50f,
                    "banner_story_05_vanguard", "banner_story_05_hard",
                    new[] { "cp_command_capture", "cp_boss_arena", "cp_escape_run" })
            });
        }

        private static string ReadString(Dictionary<string, object> obj, string key, string def)
            => obj.TryGetValue(key, out object v) && v is string s ? s : def;

        private static int ReadInt(Dictionary<string, object> obj, string key, int def)
            => obj.TryGetValue(key, out object v) && v is double d ? (int)Math.Round(d) : def;

        private static float ReadFloat(Dictionary<string, object> obj, string key, float def)
            => obj.TryGetValue(key, out object v) && v is double d ? (float)d : def;
    }

    /// <summary>
    /// Deterministic pure-C# state machine for running any of the 5 offline Story Campaign missions,
    /// supporting primary & side objectives, checkpoints, retry/replay, Hard Mode, stealth alarms,
    /// inter-round Mod Station windows, and Mission 5's 60-second timed escape sequence.
    /// </summary>
    public sealed class StoryMissionEngine
    {
        public const float DefaultEscapeTimerSec = 60.0f;
        public const float DefaultInterRoundModWindowSec = 20.0f;
        public const float Level1EscortParTimeSec = 360.0f;

        private readonly HashSet<string> _clearedObstacleIds = new HashSet<string>(StringComparer.Ordinal);

        public StoryMissionDefinition ActiveMission { get; private set; }
        public StoryDifficulty Difficulty { get; private set; }
        public StoryMissionStatus Status { get; private set; }
        public int PrimaryCompletedCount { get; private set; }
        public bool SideObjectiveStillEligible { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public float EscapeCountdownRemainingSec { get; private set; }
        public float InterRoundModWindowRemainingSec { get; private set; }
        public int AlarmsTriggered { get; private set; }
        public int CurrentWave { get; private set; }
        public int EnemiesEliminated { get; private set; }
        public int Headshots { get; private set; }
        public int ObstaclesCleared { get; private set; }
        public int ClimbsCompleted { get; private set; }
        public int VaultsCompleted { get; private set; }
        public int JumpGapsCleared { get; private set; }
        public int ZiplinesUsed { get; private set; }
        public int JumpPadsUsed { get; private set; }
        public int HazardHitsTaken { get; private set; }
        public StoryCheckpointSnapshot? LastCheckpoint { get; private set; }

        public float EnemyDamageMultiplier =>
            ActiveMission != null && Difficulty == StoryDifficulty.Hard
                ? ActiveMission.HardModeEnemyDamageMultiplier
                : 1.0f;

        public float EnemyHealthMultiplier =>
            ActiveMission != null && Difficulty == StoryDifficulty.Hard
                ? ActiveMission.HardModeEnemyHealthMultiplier
                : 1.0f;

        public void StartMission(StoryMissionDefinition mission, StoryDifficulty difficulty = StoryDifficulty.Standard)
        {
            ActiveMission = mission ?? throw new ArgumentNullException(nameof(mission));
            Difficulty = difficulty;
            Status = StoryMissionStatus.InProgress;
            PrimaryCompletedCount = 0;
            SideObjectiveStillEligible = true;
            ElapsedSeconds = 0f;
            EscapeCountdownRemainingSec = 0f;
            InterRoundModWindowRemainingSec = 0f;
            AlarmsTriggered = 0;
            CurrentWave = mission.Archetype == StoryMissionArchetype.GeneratorWaveDefense ? 1 : 0;
            EnemiesEliminated = 0;
            Headshots = 0;
            ObstaclesCleared = 0;
            ClimbsCompleted = 0;
            VaultsCompleted = 0;
            JumpGapsCleared = 0;
            ZiplinesUsed = 0;
            JumpPadsUsed = 0;
            HazardHitsTaken = 0;
            _clearedObstacleIds.Clear();

            string initialCheckpoint = mission.Checkpoints.Count > 0 ? mission.Checkpoints[0] : "cp_start";
            SaveCheckpoint(initialCheckpoint);
        }

        public void RecordObstacleCleared(LevelObstacleType obstacleType, string obstacleId = null)
        {
            if (!IsActivePlayState()) return;
            if (!string.IsNullOrEmpty(obstacleId) && !_clearedObstacleIds.Add(obstacleId))
            {
                return;
            }

            ObstaclesCleared++;
            switch (obstacleType)
            {
                case LevelObstacleType.LadderClimb:
                case LevelObstacleType.MantleLedge:
                    ClimbsCompleted++;
                    break;
                case LevelObstacleType.VaultBarricade:
                    VaultsCompleted++;
                    break;
                case LevelObstacleType.JumpGap:
                    JumpGapsCleared++;
                    break;
                case LevelObstacleType.Zipline:
                    ZiplinesUsed++;
                    break;
                case LevelObstacleType.JumpPad:
                    JumpPadsUsed++;
                    break;
            }
        }

        public void RecordHazardHit(string obstacleId = null)
        {
            if (!IsActivePlayState()) return;
            HazardHitsTaken++;
        }

        public void RecordEnemyEliminated(bool wasHeadshot)
        {
            if (!IsActivePlayState()) return;
            EnemiesEliminated++;
            if (wasHeadshot) Headshots++;
        }

        public void TriggerStealthAlarm()
        {
            if (!IsActivePlayState()) return;
            AlarmsTriggered++;
            if (ActiveMission.Archetype == StoryMissionArchetype.StealthSabotage)
            {
                SideObjectiveStillEligible = false;
            }
        }

        public void FailSideObjective()
        {
            SideObjectiveStillEligible = false;
        }

        public void SaveCheckpoint(string checkpointId)
        {
            if (ActiveMission == null) return;
            LastCheckpoint = new StoryCheckpointSnapshot(
                checkpointId,
                PrimaryCompletedCount,
                ElapsedSeconds,
                SideObjectiveStillEligible,
                AlarmsTriggered,
                CurrentWave,
                ObstaclesCleared,
                ClimbsCompleted,
                VaultsCompleted,
                JumpGapsCleared,
                ZiplinesUsed,
                JumpPadsUsed,
                HazardHitsTaken);
        }

        public bool RestoreLastCheckpoint()
        {
            if (ActiveMission == null || !LastCheckpoint.HasValue)
            {
                return false;
            }

            StoryCheckpointSnapshot cp = LastCheckpoint.Value;
            PrimaryCompletedCount = cp.PrimaryCompletedCount;
            ElapsedSeconds = cp.ElapsedSeconds;
            SideObjectiveStillEligible = cp.SideObjectiveStillEligible;
            AlarmsTriggered = cp.AlarmsTriggered;
            CurrentWave = cp.CurrentWave;
            ObstaclesCleared = cp.ObstaclesCleared;
            ClimbsCompleted = cp.ClimbsCompleted;
            VaultsCompleted = cp.VaultsCompleted;
            JumpGapsCleared = cp.JumpGapsCleared;
            ZiplinesUsed = cp.ZiplinesUsed;
            JumpPadsUsed = cp.JumpPadsUsed;
            HazardHitsTaken = cp.HazardHitsTaken;
            EscapeCountdownRemainingSec = 0f;
            InterRoundModWindowRemainingSec = 0f;
            Status = StoryMissionStatus.InProgress;
            return true;
        }

        public void AdvancePrimaryObjective(string reachedCheckpointId = null)
        {
            if (!IsActivePlayState() || ActiveMission == null)
            {
                return;
            }

            PrimaryCompletedCount = Math.Min(ActiveMission.PrimaryTargetCount, PrimaryCompletedCount + 1);

            if (!string.IsNullOrEmpty(reachedCheckpointId))
            {
                SaveCheckpoint(reachedCheckpointId);
            }

            // Mission 3: open inter-round Mod Station selection between waves 1->2 and 2->3.
            if (ActiveMission.Archetype == StoryMissionArchetype.GeneratorWaveDefense &&
                PrimaryCompletedCount < ActiveMission.PrimaryTargetCount)
            {
                CurrentWave = PrimaryCompletedCount + 1;
                Status = StoryMissionStatus.InterRoundModSelect;
                InterRoundModWindowRemainingSec = DefaultInterRoundModWindowSec;
                return;
            }

            // Mission 5: after Phase 2 (Boss defeated), begin 60s timed escape.
            if (ActiveMission.Archetype == StoryMissionArchetype.MultiPhaseFinale &&
                PrimaryCompletedCount == ActiveMission.PrimaryTargetCount - 1)
            {
                Status = StoryMissionStatus.TimedEscape;
                EscapeCountdownRemainingSec = DefaultEscapeTimerSec;
                return;
            }

            if (PrimaryCompletedCount >= ActiveMission.PrimaryTargetCount)
            {
                EvaluateFinalSideObjectiveConditions();
                Status = StoryMissionStatus.Completed;
            }
        }

        public void ConfirmInterRoundReady()
        {
            if (Status == StoryMissionStatus.InterRoundModSelect)
            {
                InterRoundModWindowRemainingSec = 0f;
                Status = StoryMissionStatus.InProgress;
            }
        }

        public void FailMission()
        {
            if (IsActivePlayState())
            {
                Status = StoryMissionStatus.Failed;
            }
        }

        public void Tick(float deltaTimeSec)
        {
            if (deltaTimeSec <= 0f || !IsActivePlayState())
            {
                return;
            }

            ElapsedSeconds += deltaTimeSec;

            if (Status == StoryMissionStatus.InterRoundModSelect)
            {
                InterRoundModWindowRemainingSec = Math.Max(0f, InterRoundModWindowRemainingSec - deltaTimeSec);
                if (InterRoundModWindowRemainingSec <= 0f)
                {
                    Status = StoryMissionStatus.InProgress;
                }
            }
            else if (Status == StoryMissionStatus.TimedEscape)
            {
                EscapeCountdownRemainingSec = Math.Max(0f, EscapeCountdownRemainingSec - deltaTimeSec);
                if (EscapeCountdownRemainingSec <= 0f)
                {
                    Status = StoryMissionStatus.Failed;
                }
            }
        }

        public StoryMissionSummary BuildSummary(bool wasFirstStandardCompletion = false)
        {
            if (ActiveMission == null)
            {
                throw new InvalidOperationException("No active mission.");
            }

            bool succeeded = Status == StoryMissionStatus.Completed;
            bool sideCompleted = succeeded && SideObjectiveStillEligible;

            int xp = succeeded
                ? ActiveMission.BaseCompletionXp + (Difficulty == StoryDifficulty.Hard ? 100 : 0)
                : Math.Max(25, ActiveMission.BaseCompletionXp / 5);

            int scrap = 0;
            if (succeeded)
            {
                scrap += ActiveMission.BaseCompletionScrap;
                if (sideCompleted) scrap += ActiveMission.SideObjectiveScrapReward;
                if (Difficulty == StoryDifficulty.Hard) scrap += ActiveMission.HardModeScrapBonus;
            }

            string banner = string.Empty;
            if (succeeded)
            {
                banner = Difficulty == StoryDifficulty.Hard
                    ? ActiveMission.HardModeBannerId
                    : ActiveMission.CosmeticRewardBannerId;
            }

            bool unlockedHard = succeeded && Difficulty == StoryDifficulty.Standard && wasFirstStandardCompletion;

            return new StoryMissionSummary(
                ActiveMission.Id,
                Difficulty,
                succeeded,
                sideCompleted,
                ElapsedSeconds,
                EnemiesEliminated,
                Headshots,
                xp,
                scrap,
                banner,
                unlockedHard);
        }

        private void EvaluateFinalSideObjectiveConditions()
        {
            if (ActiveMission == null) return;

            if (ActiveMission.Archetype == StoryMissionArchetype.EscortDataCarrier && ElapsedSeconds > Level1EscortParTimeSec)
            {
                SideObjectiveStillEligible = false;
            }
            else if (ActiveMission.Archetype == StoryMissionArchetype.MultiPhaseFinale && EscapeCountdownRemainingSec < 20f)
            {
                SideObjectiveStillEligible = false;
            }
        }

        private bool IsActivePlayState()
        {
            return Status == StoryMissionStatus.InProgress ||
                   Status == StoryMissionStatus.InterRoundModSelect ||
                   Status == StoryMissionStatus.TimedEscape;
        }
    }
}
