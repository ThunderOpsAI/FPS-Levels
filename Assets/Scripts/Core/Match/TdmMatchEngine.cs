using System;
using System.Collections.Generic;

namespace FPS.Core.Match
{
    public enum TeamId
    {
        Alpha = 0,
        Bravo = 1
    }

    public enum CombatantType
    {
        Human = 0,
        Bot = 1
    }

    public enum MatchPhase
    {
        WaitingForPlayers = 0,
        Active = 1,
        SuddenDeath = 2,
        Completed = 3
    }

    /// <summary>
    /// Mutable per-slot scoreboard and respawn tracking for a 4v4 TDM match.
    /// </summary>
    public sealed class MatchSlotState
    {
        public int SlotIndex { get; }
        public TeamId Team { get; set; }
        public CombatantType OccupantType { get; set; }
        public string PlayerId { get; set; }
        public string DisplayName { get; set; }
        public string OperatorId { get; set; }
        public string PrimaryWeaponId { get; set; }
        public float MaxHealth { get; set; }
        public int Kills { get; set; }
        public int Deaths { get; set; }
        public int Assists { get; set; }
        public int HeadshotOrSignatureKills { get; set; }
        public float DamageDealt { get; set; }
        public bool IsAlive { get; set; }
        public float RespawnTimerSec { get; set; }

        public MatchSlotState(int slotIndex, TeamId team)
        {
            SlotIndex = slotIndex;
            Team = team;
            OccupantType = CombatantType.Bot;
            PlayerId = string.Empty;
            DisplayName = string.Empty;
            OperatorId = string.Empty;
            PrimaryWeaponId = string.Empty;
            MaxHealth = 100f;
            IsAlive = true;
            RespawnTimerSec = 0f;
        }
    }

    /// <summary>
    /// Immutable kill feed event stored in the match ring buffer.
    /// </summary>
    public sealed class KillFeedEntry
    {
        public float TimestampSec { get; }
        public int KillerSlot { get; }
        public int VictimSlot { get; }
        public string WeaponId { get; }
        public bool IsHeadshot { get; }
        public bool IsSignatureKill { get; }
        public IReadOnlyList<int> AssistSlots { get; }

        public KillFeedEntry(
            float timestampSec,
            int killerSlot,
            int victimSlot,
            string weaponId,
            bool isHeadshot,
            bool isSignatureKill,
            IReadOnlyList<int> assistSlots)
        {
            TimestampSec = timestampSec;
            KillerSlot = killerSlot;
            VictimSlot = victimSlot;
            WeaponId = weaponId ?? string.Empty;
            IsHeadshot = isHeadshot;
            IsSignatureKill = isSignatureKill;
            AssistSlots = assistSlots ?? Array.Empty<int>();
        }
    }

    /// <summary>
    /// Post-match XP and Scrap reward summary for a single participant.
    /// </summary>
    public sealed class MatchRewardPayout
    {
        public int SlotIndex { get; }
        public string PlayerId { get; }
        public bool WonMatch { get; }
        public int CombatXp { get; }
        public int WinBonusXp { get; }
        public int TotalXp => CombatXp + WinBonusXp;
        public int CombatScrap { get; }
        public int WinBonusScrap { get; }
        public int TotalScrap => CombatScrap + WinBonusScrap;

        public MatchRewardPayout(
            int slotIndex,
            string playerId,
            bool wonMatch,
            int combatXp,
            int winBonusXp,
            int combatScrap,
            int winBonusScrap)
        {
            SlotIndex = slotIndex;
            PlayerId = playerId ?? string.Empty;
            WonMatch = wonMatch;
            CombatXp = combatXp;
            WinBonusXp = winBonusXp;
            CombatScrap = combatScrap;
            WinBonusScrap = winBonusScrap;
        }
    }

    /// <summary>
    /// Deterministic 4v4 TDM match state machine with 40-kill limit, 300s clock,
    /// Sudden Death tiebreaker, 3.0s respawn timers, 5s/25% assist credit, kill feed ring buffer,
    /// and Match XP / Scrap payout computation.
    /// </summary>
    public sealed class TdmMatchEngine
    {
        public const int TotalSlots = 8;
        public const int SlotsPerTeam = 4;
        public const int DefaultScoreLimit = 40;
        public const float DefaultMatchDurationSec = 300.0f;
        public const float DefaultSuddenDeathDurationSec = 30.0f;
        public const float DefaultRespawnDelaySec = 3.0f;
        public const float DefaultAssistWindowSec = 5.0f;
        public const float DefaultAssistDamageThresholdRatio = 0.25f;
        public const int DefaultKillFeedCapacity = 8;

        public const int XpPerElimination = 100;
        public const int ScrapPerElimination = 15;
        public const int XpPerAssist = 50;
        public const int ScrapPerAssist = 8;
        public const int BonusXpPerHeadshotOrSignatureKill = 25;
        public const int WinBonusXpAmount = 100;
        public const int ParticipationBonusXpAmount = 25;
        public const int WinBonusScrapAmount = 20;
        public const int ParticipationBonusScrapAmount = 10;

        private struct DamageContribution
        {
            public int AttackerSlot;
            public float Amount;
            public float TimestampSec;
        }

        private readonly MatchSlotState[] _slots;
        private readonly List<DamageContribution>[] _damageLedgers;
        private readonly Queue<KillFeedEntry> _killFeedRing = new Queue<KillFeedEntry>(DefaultKillFeedCapacity);
        private readonly List<int> _lastRespawnedSlots = new List<int>();

        public string MatchId { get; }
        public string ArenaId { get; }
        public MapLayout Layout { get; }
        public int SlotCount => _slots.Length;
        public int TeamSize => _slots.Length / 2;
        public MatchPhase Phase { get; private set; }
        public int ScoreLimit { get; private set; }
        public int AlphaScore { get; private set; }
        public int BravoScore { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public float RemainingSeconds { get; private set; }
        public TeamId? WinnerTeam { get; private set; }
        public int KillFeedCapacity { get; }
        public IReadOnlyList<MatchSlotState> Slots => _slots;
        public IReadOnlyList<int> LastTickRespawnedSlots => _lastRespawnedSlots;

        public TdmMatchEngine(
            string matchId = "match_local",
            string arenaId = "arena_foundry",
            int killFeedCapacity = DefaultKillFeedCapacity)
            : this(matchId, arenaId, MapLayout.Core, killFeedCapacity)
        {
        }

        public TdmMatchEngine(
            string matchId,
            string arenaId,
            MapLayout layout,
            int killFeedCapacity = DefaultKillFeedCapacity)
        {
            MatchId = matchId ?? "match_local";
            ArenaId = arenaId ?? "arena_foundry";
            Layout = layout;
            KillFeedCapacity = Math.Max(1, killFeedCapacity);
            GameModeConfig cfg = GameModeConfig.ForModeAndLayout(GameMode.TeamDeathmatch, layout);
            int slotCount = Math.Max(2, cfg.PlayerCount);
            int teamSize = Math.Max(1, cfg.TeamSize);

            _slots = new MatchSlotState[slotCount];
            _damageLedgers = new List<DamageContribution>[slotCount];

            Phase = MatchPhase.WaitingForPlayers;
            ScoreLimit = cfg.ScoreLimit;

            for (int i = 0; i < _slots.Length; i++)
            {
                TeamId team = i < teamSize ? TeamId.Alpha : TeamId.Bravo;
                _slots[i] = new MatchSlotState(i, team);
                _damageLedgers[i] = new List<DamageContribution>();
            }
        }

        public void AssignSlot(
            int slotIndex,
            TeamId team,
            CombatantType occupantType,
            string playerId,
            string displayName,
            string operatorId,
            string primaryWeaponId,
            float maxHealth = 100f)
        {
            ValidateSlotIndex(slotIndex);

            MatchSlotState slot = _slots[slotIndex];
            slot.Team = team;
            slot.OccupantType = occupantType;
            slot.PlayerId = playerId ?? string.Empty;
            slot.DisplayName = displayName ?? string.Empty;
            slot.OperatorId = operatorId ?? string.Empty;
            slot.PrimaryWeaponId = primaryWeaponId ?? string.Empty;
            slot.MaxHealth = Math.Max(1f, maxHealth);
            slot.IsAlive = true;
            slot.RespawnTimerSec = 0f;
        }

        public void StartMatch(GameModeConfig config)
        {
            StartMatch(config.ScoreLimit, config.MatchDurationSec);
        }

        public void StartMatch(
            int scoreLimit = DefaultScoreLimit,
            float matchDurationSec = DefaultMatchDurationSec)
        {
            ScoreLimit = Math.Max(1, scoreLimit);
            AlphaScore = 0;
            BravoScore = 0;
            ElapsedSeconds = 0f;
            RemainingSeconds = Math.Max(1f, matchDurationSec);
            WinnerTeam = null;
            Phase = MatchPhase.Active;
            _killFeedRing.Clear();
            _lastRespawnedSlots.Clear();

            for (int i = 0; i < _slots.Length; i++)
            {
                MatchSlotState slot = _slots[i];
                slot.Kills = 0;
                slot.Deaths = 0;
                slot.Assists = 0;
                slot.HeadshotOrSignatureKills = 0;
                slot.DamageDealt = 0f;
                slot.IsAlive = true;
                slot.RespawnTimerSec = 0f;
                _damageLedgers[i].Clear();
            }
        }

        public void RecordDamage(int attackerSlot, int victimSlot, float damageDealt)
        {
            if (Phase != MatchPhase.Active && Phase != MatchPhase.SuddenDeath)
            {
                return;
            }

            if (damageDealt <= 0f)
            {
                return;
            }

            ValidateSlotIndex(attackerSlot);
            ValidateSlotIndex(victimSlot);

            if (attackerSlot == victimSlot)
            {
                return;
            }

            MatchSlotState attacker = _slots[attackerSlot];
            MatchSlotState victim = _slots[victimSlot];
            if (!victim.IsAlive || attacker.Team == victim.Team)
            {
                return;
            }

            attacker.DamageDealt += damageDealt;
            _damageLedgers[victimSlot].Add(new DamageContribution
            {
                AttackerSlot = attackerSlot,
                Amount = damageDealt,
                TimestampSec = ElapsedSeconds
            });
        }

        public KillFeedEntry RecordElimination(
            int killerSlot,
            int victimSlot,
            string weaponId,
            bool isHeadshot = false,
            bool isSignatureKill = false)
        {
            if (Phase != MatchPhase.Active && Phase != MatchPhase.SuddenDeath)
            {
                return null;
            }

            ValidateSlotIndex(killerSlot);
            ValidateSlotIndex(victimSlot);

            MatchSlotState victim = _slots[victimSlot];
            if (!victim.IsAlive)
            {
                return null;
            }

            MatchSlotState killer = _slots[killerSlot];

            victim.Deaths += 1;
            victim.IsAlive = false;
            victim.RespawnTimerSec = DefaultRespawnDelaySec;

            var assistSlots = new List<int>();
            bool validOpposingKill = killerSlot != victimSlot && killer.Team != victim.Team;

            if (validOpposingKill)
            {
                killer.Kills += 1;
                if (isHeadshot || isSignatureKill)
                {
                    killer.HeadshotOrSignatureKills += 1;
                }

                if (killer.Team == TeamId.Alpha)
                {
                    AlphaScore += 1;
                }
                else
                {
                    BravoScore += 1;
                }

                EvaluateAssists(killerSlot, victimSlot, killer.Team, assistSlots);
            }

            _damageLedgers[victimSlot].Clear();

            var entry = new KillFeedEntry(
                ElapsedSeconds,
                killerSlot,
                victimSlot,
                weaponId,
                isHeadshot,
                isSignatureKill,
                assistSlots);
            EnqueueKillFeed(entry);

            if (validOpposingKill)
            {
                if (Phase == MatchPhase.SuddenDeath)
                {
                    Phase = MatchPhase.Completed;
                    WinnerTeam = killer.Team;
                }
                else if (AlphaScore >= ScoreLimit)
                {
                    Phase = MatchPhase.Completed;
                    WinnerTeam = TeamId.Alpha;
                }
                else if (BravoScore >= ScoreLimit)
                {
                    Phase = MatchPhase.Completed;
                    WinnerTeam = TeamId.Bravo;
                }
            }

            return entry;
        }

        public void Tick(float deltaTimeSec)
        {
            _lastRespawnedSlots.Clear();

            if (deltaTimeSec <= 0f)
            {
                return;
            }

            if (Phase != MatchPhase.Active && Phase != MatchPhase.SuddenDeath)
            {
                return;
            }

            ElapsedSeconds += deltaTimeSec;
            RemainingSeconds = Math.Max(0f, RemainingSeconds - deltaTimeSec);

            for (int i = 0; i < _slots.Length; i++)
            {
                MatchSlotState slot = _slots[i];
                if (!slot.IsAlive && slot.RespawnTimerSec > 0f)
                {
                    slot.RespawnTimerSec = Math.Max(0f, slot.RespawnTimerSec - deltaTimeSec);
                    if (slot.RespawnTimerSec <= 0f)
                    {
                        slot.IsAlive = true;
                        _lastRespawnedSlots.Add(slot.SlotIndex);
                    }
                }
            }

            if (RemainingSeconds <= 0f)
            {
                if (Phase == MatchPhase.Active)
                {
                    if (AlphaScore > BravoScore)
                    {
                        Phase = MatchPhase.Completed;
                        WinnerTeam = TeamId.Alpha;
                    }
                    else if (BravoScore > AlphaScore)
                    {
                        Phase = MatchPhase.Completed;
                        WinnerTeam = TeamId.Bravo;
                    }
                    else
                    {
                        Phase = MatchPhase.SuddenDeath;
                        RemainingSeconds = DefaultSuddenDeathDurationSec;
                    }
                }
                else if (Phase == MatchPhase.SuddenDeath)
                {
                    Phase = MatchPhase.Completed;
                    WinnerTeam = ResolveSuddenDeathTiebreaker();
                }
            }
        }

        public IReadOnlyList<KillFeedEntry> GetRecentKillFeed()
        {
            return _killFeedRing.ToArray();
        }

        public MatchRewardPayout CalculateRewardPayout(int slotIndex)
        {
            ValidateSlotIndex(slotIndex);

            MatchSlotState slot = _slots[slotIndex];
            bool won = WinnerTeam.HasValue && WinnerTeam.Value == slot.Team;

            int combatXp =
                (slot.Kills * XpPerElimination) +
                (slot.Assists * XpPerAssist) +
                (slot.HeadshotOrSignatureKills * BonusXpPerHeadshotOrSignatureKill);

            int winBonusXp = Phase == MatchPhase.Completed
                ? (won ? WinBonusXpAmount : ParticipationBonusXpAmount)
                : 0;

            int combatScrap =
                (slot.Kills * ScrapPerElimination) +
                (slot.Assists * ScrapPerAssist);

            int winBonusScrap = Phase == MatchPhase.Completed
                ? (won ? WinBonusScrapAmount : ParticipationBonusScrapAmount)
                : 0;

            return new MatchRewardPayout(
                slot.SlotIndex,
                slot.PlayerId,
                won,
                combatXp,
                winBonusXp,
                combatScrap,
                winBonusScrap);
        }

        private void EvaluateAssists(int killerSlot, int victimSlot, TeamId killerTeam, List<int> outAssistSlots)
        {
            float windowStart = ElapsedSeconds - DefaultAssistWindowSec;
            float threshold = _slots[victimSlot].MaxHealth * DefaultAssistDamageThresholdRatio;
            var totalsByAttacker = new Dictionary<int, float>();

            foreach (DamageContribution contribution in _damageLedgers[victimSlot])
            {
                if (contribution.TimestampSec < windowStart || contribution.AttackerSlot == killerSlot)
                {
                    continue;
                }

                if (_slots[contribution.AttackerSlot].Team != killerTeam)
                {
                    continue;
                }

                totalsByAttacker.TryGetValue(contribution.AttackerSlot, out float current);
                totalsByAttacker[contribution.AttackerSlot] = current + contribution.Amount;
            }

            foreach (KeyValuePair<int, float> kvp in totalsByAttacker)
            {
                if (kvp.Value >= threshold)
                {
                    _slots[kvp.Key].Assists += 1;
                    outAssistSlots.Add(kvp.Key);
                }
            }
        }

        private void EnqueueKillFeed(KillFeedEntry entry)
        {
            while (_killFeedRing.Count >= KillFeedCapacity)
            {
                _killFeedRing.Dequeue();
            }

            _killFeedRing.Enqueue(entry);
        }

        private TeamId? ResolveSuddenDeathTiebreaker()
        {
            if (AlphaScore != BravoScore)
            {
                return AlphaScore > BravoScore ? TeamId.Alpha : TeamId.Bravo;
            }

            int alphaAssists = 0;
            int bravoAssists = 0;
            float alphaDamage = 0f;
            float bravoDamage = 0f;

            for (int i = 0; i < _slots.Length; i++)
            {
                MatchSlotState slot = _slots[i];
                if (slot.Team == TeamId.Alpha)
                {
                    alphaAssists += slot.Assists;
                    alphaDamage += slot.DamageDealt;
                }
                else
                {
                    bravoAssists += slot.Assists;
                    bravoDamage += slot.DamageDealt;
                }
            }

            if (alphaAssists != bravoAssists)
            {
                return alphaAssists > bravoAssists ? TeamId.Alpha : TeamId.Bravo;
            }

            if (Math.Abs(alphaDamage - bravoDamage) > 0.001f)
            {
                return alphaDamage > bravoDamage ? TeamId.Alpha : TeamId.Bravo;
            }

            return null;
        }

        private void ValidateSlotIndex(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Length)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(slotIndex),
                    slotIndex,
                    $"Slot index must be in [0, {_slots.Length - 1}].");
            }
        }
    }
}
