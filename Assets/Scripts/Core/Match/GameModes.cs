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

    public readonly struct GameModeConfig
    {
        public GameMode Mode { get; }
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
            float matchDurationSec = 300f,
            float respawnDelaySec = 3f)
        {
            Mode = mode;
            PlayerCount = mode == GameMode.FreeForAll ? 8 : playerCount;
            TeamSize = mode == GameMode.FreeForAll ? 1 : teamSize;
            ScoreLimit = scoreLimit;
            MatchDurationSec = matchDurationSec;
            RespawnDelaySec = respawnDelaySec;
        }

        public static GameModeConfig ForMode(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.FreeForAll:
                    return new GameModeConfig(mode, playerCount: 8, teamSize: 1, scoreLimit: 30, matchDurationSec: 600f, respawnDelaySec: 3f);
                case GameMode.Domination:
                    return new GameModeConfig(mode, playerCount: 8, teamSize: 4, scoreLimit: 300, matchDurationSec: 600f, respawnDelaySec: 4f);
                case GameMode.Story:
                    return new GameModeConfig(mode, playerCount: 1, teamSize: 1, scoreLimit: 1, matchDurationSec: 240f, respawnDelaySec: 3f);
                default:
                    return new GameModeConfig(mode, playerCount: 8, teamSize: 4, scoreLimit: 40, matchDurationSec: 300f, respawnDelaySec: 3f);
            }
        }
    }

    public sealed class ArenaCatalogEntry
    {
        public string ArenaId { get; }
        public string DisplayName { get; }
        public string StorySceneName { get; }
        public string MultiplayerSceneName { get; }

        public ArenaCatalogEntry(string arenaId, string displayName, string storySceneName, string multiplayerSceneName)
        {
            ArenaId = arenaId;
            DisplayName = displayName;
            StorySceneName = storySceneName;
            MultiplayerSceneName = multiplayerSceneName;
        }
    }

    public sealed class SharedArenaCatalog
    {
        private readonly ArenaCatalogEntry[] _entries;

        public SharedArenaCatalog()
        {
            _entries = new[]
            {
                new ArenaCatalogEntry("arena_foundry", "Foundry Sector", "Story01_BreachDrill", "MainScene"),
                new ArenaCatalogEntry("arena_relay", "Relay Array", "Story02_SignalBlackout", "MainScene"),
                new ArenaCatalogEntry("arena_substation", "Substation Core", "Story03_HoldTheLine", "MainScene"),
                new ArenaCatalogEntry("arena_citadel", "Citadel Command Nexus", "Story05_VanguardBreach", "MainScene")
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

        private readonly MatchSlotState[] _slots = new MatchSlotState[TotalSlots];

        public FreeForAllMatchEngine()
        {
            for (int i = 0; i < TotalSlots; i++)
            {
                _slots[i] = new MatchSlotState(i, i % 2 == 0 ? TeamId.Alpha : TeamId.Bravo);
                _slots[i].OccupantType = CombatantType.Bot;
            }
        }

        public GameModeConfig Config => GameModeConfig.ForMode(GameMode.FreeForAll);
        public IReadOnlyList<MatchSlotState> Slots => _slots;
        public bool IsComplete { get; private set; }
        public int WinnerSlot { get; private set; } = -1;

        public void AssignSlot(int slotIndex, string playerId, string displayName, string operatorId, string weaponId)
        {
            if ((uint)slotIndex >= TotalSlots)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }

            MatchSlotState slot = _slots[slotIndex];
            slot.Team = slotIndex < 4 ? TeamId.Alpha : TeamId.Bravo;
            slot.OccupantType = slotIndex == 0 ? CombatantType.Human : CombatantType.Bot;
            slot.PlayerId = playerId;
            slot.DisplayName = displayName;
            slot.OperatorId = operatorId;
            slot.PrimaryWeaponId = weaponId;
            slot.IsAlive = true;
        }

        public void RecordElimination(int killerSlot, int victimSlot)
        {
            if (IsComplete)
            {
                return;
            }

            if ((uint)killerSlot >= TotalSlots || (uint)victimSlot >= TotalSlots || killerSlot == victimSlot)
            {
                return;
            }

            _slots[killerSlot].Kills++;
            _slots[victimSlot].Deaths++;

            if (_slots[killerSlot].Kills >= Config.ScoreLimit)
            {
                IsComplete = true;
                WinnerSlot = killerSlot;
            }
        }
    }

    public sealed class DominationMatchEngine
    {
        public const int CapturePointCount = 3;

        private readonly float[] _captureProgress = new float[CapturePointCount];
        private readonly TeamId?[] _owners = new TeamId?[CapturePointCount];

        public DominationMatchEngine()
        {
            Config = GameModeConfig.ForMode(GameMode.Domination);
        }

        public GameModeConfig Config { get; }
        public int AlphaScore { get; private set; }
        public int BravoScore { get; private set; }
        public IReadOnlyList<float> CaptureProgress => _captureProgress;
        public IReadOnlyList<TeamId?> Owners => _owners;
        public bool IsComplete { get; private set; }
        public TeamId? WinnerTeam { get; private set; }

        public void Tick(float deltaTimeSec)
        {
            if (IsComplete)
            {
                return;
            }

            if (deltaTimeSec > 0f)
            {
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
            _captureProgress[pointIndex] = 1f;
        }

        public void ClearCaptureOwner(int pointIndex)
        {
            if ((uint)pointIndex >= CapturePointCount)
            {
                throw new ArgumentOutOfRangeException(nameof(pointIndex));
            }

            _owners[pointIndex] = null;
            _captureProgress[pointIndex] = 0f;
        }
    }
}
