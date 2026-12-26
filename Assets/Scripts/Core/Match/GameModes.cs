using System;
using System.Collections.Generic;

namespace FPS.Core.Match
{
    public enum GameMode
    {
        TeamDeathmatch = 0,
        FreeForAll = 1,
        Domination = 2,
        Story = 3
    }

    public enum MapLayout
    {
        Core = 0,
        Full = 1,
        Warfront = 2
    }

    public readonly struct GameModeConfig
    {
        public GameMode Mode { get; }
        public MapLayout Layout { get; }
        public int PlayerCount { get; }
        public int TeamSize { get; }
        public int ScoreLimit { get; }
        public float MatchDurationSec { get; }
        public float RespawnDelaySec { get; }

        public GameModeConfig(
            GameMode mode,
            int playerCount = 8,
            int teamSize = 4,
            int scoreLimit = 40,
            float matchDurationSec = 360f,
            float respawnDelaySec = 3f,
            MapLayout layout = MapLayout.Core)
        {
            Mode = mode;
            Layout = layout;
            PlayerCount = Math.Max(1, playerCount);
            TeamSize = mode == GameMode.FreeForAll || mode == GameMode.Story
                ? 1
                : Math.Max(1, teamSize);
            ScoreLimit = Math.Max(1, scoreLimit);
            MatchDurationSec = Math.Max(1f, matchDurationSec);
            RespawnDelaySec = Math.Max(0.5f, respawnDelaySec);
        }

        public static bool IsLayoutSupportedForMode(GameMode mode, MapLayout layout)
        {
            if (layout == MapLayout.Warfront && (mode == GameMode.FreeForAll || mode == GameMode.Story))
            {
                return false;
            }

            return true;
        }

        public static GameModeConfig ForMode(GameMode mode)
        {
            return ForModeAndLayout(mode, MapLayout.Core);
        }

        public static GameModeConfig ForModeAndLayout(GameMode mode, MapLayout layout)
        {
            if (mode == GameMode.Story)
            {
                return new GameModeConfig(mode, playerCount: 1, teamSize: 1, scoreLimit: 1, matchDurationSec: 240f, respawnDelaySec: 3f, layout: MapLayout.Core);
            }

            switch (layout)
            {
                case MapLayout.Full:
                    switch (mode)
                    {
                        case GameMode.FreeForAll:
                            return new GameModeConfig(mode, playerCount: 12, teamSize: 1, scoreLimit: 35, matchDurationSec: 600f, respawnDelaySec: 3f, layout: MapLayout.Full);
                        case GameMode.Domination:
                            return new GameModeConfig(mode, playerCount: 12, teamSize: 6, scoreLimit: 300, matchDurationSec: 600f, respawnDelaySec: 4f, layout: MapLayout.Full);
                        default:
                            return new GameModeConfig(mode, playerCount: 12, teamSize: 6, scoreLimit: 60, matchDurationSec: 600f, respawnDelaySec: 3f, layout: MapLayout.Full);
                    }

                case MapLayout.Warfront:
                    switch (mode)
                    {
                        case GameMode.FreeForAll:
                            // Warfront is TDM/Domination only per MAPS_SPEC section 1; fall back safely to Full FFA.
                            return new GameModeConfig(mode, playerCount: 12, teamSize: 1, scoreLimit: 35, matchDurationSec: 600f, respawnDelaySec: 3f, layout: MapLayout.Full);
                        case GameMode.Domination:
                            return new GameModeConfig(mode, playerCount: 16, teamSize: 8, scoreLimit: 400, matchDurationSec: 720f, respawnDelaySec: 4f, layout: MapLayout.Warfront);
                        default:
                            return new GameModeConfig(mode, playerCount: 16, teamSize: 8, scoreLimit: 80, matchDurationSec: 720f, respawnDelaySec: 3f, layout: MapLayout.Warfront);
                    }

                default: // MapLayout.Core
                    switch (mode)
                    {
                        case GameMode.FreeForAll:
                            return new GameModeConfig(mode, playerCount: 8, teamSize: 1, scoreLimit: 30, matchDurationSec: 600f, respawnDelaySec: 3f, layout: MapLayout.Core);
                        case GameMode.Domination:
                            return new GameModeConfig(mode, playerCount: 8, teamSize: 4, scoreLimit: 300, matchDurationSec: 600f, respawnDelaySec: 4f, layout: MapLayout.Core);
                        default:
                            return new GameModeConfig(mode, playerCount: 8, teamSize: 4, scoreLimit: 40, matchDurationSec: 360f, respawnDelaySec: 3f, layout: MapLayout.Core);
                    }
            }
        }
    }

    public sealed class ArenaCatalogEntry
    {
        public string ArenaId { get; }
        public string DisplayName { get; }
        public string StorySceneName { get; }
        public string MultiplayerSceneName { get; }
        public bool IsTraining { get; }

        public ArenaCatalogEntry(
            string arenaId,
            string displayName,
            string storySceneName,
            string multiplayerSceneName,
            bool isTraining = false)
        {
            ArenaId = arenaId;
            DisplayName = displayName;
            StorySceneName = storySceneName;
            MultiplayerSceneName = multiplayerSceneName;
            IsTraining = isTraining;
        }
    }

    public sealed class SharedArenaCatalog
    {
        private readonly ArenaCatalogEntry[] _entries;

        public SharedArenaCatalog()
        {
            _entries = new[]
            {
                new ArenaCatalogEntry("arena_foundry", "Foundry Sector (Training)", "Story01_BreachDrill", "MainScene", isTraining: true),
                new ArenaCatalogEntry("arena_city_centre", "City Centre", "Story01_BreachDrill", "MP_CityCentre"),
                new ArenaCatalogEntry("arena_relay", "Relay Array", "Story02_SignalBlackout", "MP_RelayArray"),
                new ArenaCatalogEntry("arena_substation", "Substation Core", "Story03_HoldTheLine", "MP_SubstationCore"),
                new ArenaCatalogEntry("arena_citadel", "Citadel Command Nexus", "Story05_VanguardBreach", "MP_CitadelNexus")
            };
        }

        public ArenaCatalogEntry[] GetAll() => (ArenaCatalogEntry[])_entries.Clone();

        public bool TryGet(string arenaId, out ArenaCatalogEntry entry)
        {
            foreach (ArenaCatalogEntry candidate in _entries)
            {
                if (string.Equals(candidate.ArenaId, arenaId, StringComparison.OrdinalIgnoreCase))
                {
                    entry = candidate;
                    return true;
                }
            }

            entry = null;
            return false;
        }
    }

    public sealed class FreeForAllMatchEngine
    {
        public const int TotalSlots = 8;

        private readonly MatchSlotState[] _slots;
        private readonly GameModeConfig _config;

        public FreeForAllMatchEngine()
            : this(MapLayout.Core)
        {
        }

        public FreeForAllMatchEngine(MapLayout layout)
            : this(GameModeConfig.ForModeAndLayout(GameMode.FreeForAll, layout))
        {
        }

        public FreeForAllMatchEngine(GameModeConfig config)
        {
            _config = config.Mode == GameMode.FreeForAll
                ? config
                : GameModeConfig.ForModeAndLayout(GameMode.FreeForAll, config.Layout);

            int count = Math.Max(2, _config.PlayerCount);
            _slots = new MatchSlotState[count];
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i] = new MatchSlotState(i, i % 2 == 0 ? TeamId.Alpha : TeamId.Bravo);
                _slots[i].OccupantType = CombatantType.Bot;
            }
        }

        public GameModeConfig Config => _config;
        public MapLayout Layout => _config.Layout;
        public int SlotCount => _slots.Length;
        public IReadOnlyList<MatchSlotState> Slots => _slots;
        public bool IsComplete { get; private set; }
        public int WinnerSlot { get; private set; } = -1;

        public void AssignSlot(int slotIndex, string playerId, string displayName, string operatorId, string weaponId)
        {
            AssignSlot(
                slotIndex,
                slotIndex == 0 ? CombatantType.Human : CombatantType.Bot,
                playerId,
                displayName,
                operatorId,
                weaponId);
        }

        public void AssignSlot(
            int slotIndex,
            CombatantType occupantType,
            string playerId,
            string displayName,
            string operatorId,
            string weaponId)
        {
            if ((uint)slotIndex >= (uint)_slots.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }

            MatchSlotState slot = _slots[slotIndex];
            slot.Team = slotIndex < (_slots.Length / 2) ? TeamId.Alpha : TeamId.Bravo;
            slot.OccupantType = occupantType;
            slot.PlayerId = playerId ?? string.Empty;
            slot.DisplayName = displayName ?? string.Empty;
            slot.OperatorId = operatorId ?? string.Empty;
            slot.PrimaryWeaponId = weaponId ?? string.Empty;
            slot.IsAlive = true;
        }

        public void RecordDamage(int attackerSlot, int victimSlot, float damageDealt)
        {
            if (IsComplete || damageDealt <= 0f)
            {
                return;
            }

            if ((uint)attackerSlot >= (uint)_slots.Length || (uint)victimSlot >= (uint)_slots.Length || attackerSlot == victimSlot)
            {
                return;
            }

            _slots[attackerSlot].DamageDealt += damageDealt;
        }

        public void RecordElimination(int killerSlot, int victimSlot)
        {
            if (IsComplete)
            {
                return;
            }

            if ((uint)killerSlot >= (uint)_slots.Length || (uint)victimSlot >= (uint)_slots.Length || killerSlot == victimSlot)
            {
                return;
            }

            _slots[killerSlot].Kills++;
            _slots[victimSlot].Deaths++;

            if (_slots[killerSlot].Kills >= _config.ScoreLimit)
            {
                IsComplete = true;
                WinnerSlot = killerSlot;
            }
        }
    }

    public sealed class DominationMatchEngine
    {
        public const int CapturePointCount = 3;
        public const float ScoreTickIntervalSec = 2.0f;
        public const float BaseCaptureTimeSec = 8.0f;
        public const float MaxCaptureSpeedMultiplier = 2.0f;

        private readonly float[] _captureProgress = new float[CapturePointCount];
        private readonly TeamId?[] _owners = new TeamId?[CapturePointCount];
        private readonly TeamId?[] _capturingTeam = new TeamId?[CapturePointCount];
        private readonly bool[] _contested = new bool[CapturePointCount];
        private readonly MatchSlotState[] _slots;
        private float _scoreAccumulatorSec;

        public DominationMatchEngine()
            : this(MapLayout.Core)
        {
        }

        public DominationMatchEngine(MapLayout layout)
            : this(GameModeConfig.ForModeAndLayout(GameMode.Domination, layout))
        {
        }

        public DominationMatchEngine(GameModeConfig config)
        {
            Config = config.Mode == GameMode.Domination
                ? config
                : GameModeConfig.ForModeAndLayout(GameMode.Domination, config.Layout);

            int slotCount = Math.Max(2, Config.PlayerCount);
            int teamSize = Math.Max(1, Config.TeamSize);
            _slots = new MatchSlotState[slotCount];
            for (int i = 0; i < _slots.Length; i++)
            {
                TeamId team = i < teamSize ? TeamId.Alpha : TeamId.Bravo;
                _slots[i] = new MatchSlotState(i, team)
                {
                    OccupantType = CombatantType.Bot
                };
            }
        }

        public GameModeConfig Config { get; }
        public MapLayout Layout => Config.Layout;
        public int SlotCount => _slots.Length;
        public IReadOnlyList<MatchSlotState> Slots => _slots;
        public int AlphaScore { get; private set; }
        public int BravoScore { get; private set; }
        public float ScoreAccumulatorSec => _scoreAccumulatorSec;
        public IReadOnlyList<float> CaptureProgress => _captureProgress;
        public IReadOnlyList<TeamId?> Owners => _owners;
        public IReadOnlyList<TeamId?> CapturingTeam => _capturingTeam;
        public IReadOnlyList<bool> Contested => _contested;
        public bool IsComplete { get; private set; }
        public TeamId? WinnerTeam { get; private set; }

        public void AssignSlot(
            int slotIndex,
            TeamId team,
            CombatantType occupantType,
            string playerId,
            string displayName,
            string operatorId,
            string weaponId)
        {
            if ((uint)slotIndex >= (uint)_slots.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }

            MatchSlotState slot = _slots[slotIndex];
            slot.Team = team;
            slot.OccupantType = occupantType;
            slot.PlayerId = playerId ?? string.Empty;
            slot.DisplayName = displayName ?? string.Empty;
            slot.OperatorId = operatorId ?? string.Empty;
            slot.PrimaryWeaponId = weaponId ?? string.Empty;
            slot.IsAlive = true;
        }

        public void RecordDamage(int attackerSlot, int victimSlot, float damageDealt)
        {
            if (IsComplete || damageDealt <= 0f)
            {
                return;
            }

            if ((uint)attackerSlot >= (uint)_slots.Length || (uint)victimSlot >= (uint)_slots.Length || attackerSlot == victimSlot)
            {
                return;
            }

            if (_slots[attackerSlot].Team == _slots[victimSlot].Team)
            {
                return;
            }

            _slots[attackerSlot].DamageDealt += damageDealt;
        }

        public void RecordElimination(int killerSlot, int victimSlot)
        {
            if (IsComplete)
            {
                return;
            }

            if ((uint)killerSlot >= (uint)_slots.Length || (uint)victimSlot >= (uint)_slots.Length)
            {
                return;
            }

            _slots[victimSlot].Deaths++;
            if (killerSlot != victimSlot && _slots[killerSlot].Team != _slots[victimSlot].Team)
            {
                _slots[killerSlot].Kills++;
            }
        }

        public void UpdatePointPresence(int pointIndex, int alphaCount, int bravoCount, float deltaTimeSec)
        {
            if ((uint)pointIndex >= CapturePointCount)
            {
                throw new ArgumentOutOfRangeException(nameof(pointIndex));
            }

            if (IsComplete || deltaTimeSec <= 0f)
            {
                return;
            }

            int alpha = Math.Max(0, alphaCount);
            int bravo = Math.Max(0, bravoCount);

            if (alpha > 0 && bravo > 0)
            {
                _contested[pointIndex] = true;
                return;
            }

            _contested[pointIndex] = false;
            if (alpha == 0 && bravo == 0)
            {
                return;
            }

            TeamId activeTeam = alpha > 0 ? TeamId.Alpha : TeamId.Bravo;
            int bodies = alpha > 0 ? alpha : bravo;

            if (_owners[pointIndex] == activeTeam)
            {
                _capturingTeam[pointIndex] = activeTeam;
                _captureProgress[pointIndex] = 1f;
                return;
            }

            if (_capturingTeam[pointIndex] != activeTeam)
            {
                _capturingTeam[pointIndex] = activeTeam;
                _captureProgress[pointIndex] = 0f;
            }

            // 1 body = 1.0x (8.0s), 2 bodies = 1.5x (5.33s), 3+ bodies = 2.0x (4.0s cap).
            float speedMultiplier = Math.Min(MaxCaptureSpeedMultiplier, 1.0f + ((bodies - 1) * 0.5f));
            float progressDelta = (deltaTimeSec * speedMultiplier) / BaseCaptureTimeSec;
            float nextProgress = Math.Min(1f, _captureProgress[pointIndex] + progressDelta);
            _captureProgress[pointIndex] = nextProgress;

            // Neutralize enemy ownership at halfway point while capturing.
            if (_owners[pointIndex].HasValue && _owners[pointIndex] != activeTeam && nextProgress >= 0.5f)
            {
                _owners[pointIndex] = null;
            }

            if (nextProgress >= 1f)
            {
                _owners[pointIndex] = activeTeam;
            }
        }

        public void Tick(float deltaTimeSec)
        {
            if (IsComplete || deltaTimeSec <= 0f)
            {
                return;
            }

            const float tickEpsilon = 0.0001f;
            _scoreAccumulatorSec += deltaTimeSec;
            while (_scoreAccumulatorSec + tickEpsilon >= ScoreTickIntervalSec && !IsComplete)
            {
                _scoreAccumulatorSec = Math.Max(0f, _scoreAccumulatorSec - ScoreTickIntervalSec);

                for (int i = 0; i < CapturePointCount; i++)
                {
                    if (_owners[i] == TeamId.Alpha)
                    {
                        AlphaScore++;
                    }
                    else if (_owners[i] == TeamId.Bravo)
                    {
                        BravoScore++;
                    }
                }

                if (AlphaScore >= Config.ScoreLimit)
                {
                    IsComplete = true;
                    WinnerTeam = TeamId.Alpha;
                }
                else if (BravoScore >= Config.ScoreLimit)
                {
                    IsComplete = true;
                    WinnerTeam = TeamId.Bravo;
                }
            }
        }

        public void SetCaptureOwner(int pointIndex, TeamId team)
        {
            if ((uint)pointIndex >= CapturePointCount)
            {
                throw new ArgumentOutOfRangeException(nameof(pointIndex));
            }

            _owners[pointIndex] = team;
            _capturingTeam[pointIndex] = team;
            _captureProgress[pointIndex] = 1f;
            _contested[pointIndex] = false;
        }

        public void ClearCaptureOwner(int pointIndex)
        {
            if ((uint)pointIndex >= CapturePointCount)
            {
                throw new ArgumentOutOfRangeException(nameof(pointIndex));
            }

            _owners[pointIndex] = null;
            _capturingTeam[pointIndex] = null;
            _captureProgress[pointIndex] = 0f;
            _contested[pointIndex] = false;
        }
    }
}
