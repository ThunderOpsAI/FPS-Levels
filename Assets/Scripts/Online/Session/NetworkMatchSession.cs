using System;
using System.Collections.Generic;
using FPS.Online.Matchmaking;

namespace FPS.Online.Session
{
    public readonly struct NetVector3
    {
        public float X { get; }
        public float Y { get; }
        public float Z { get; }

        public NetVector3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float DistanceSquaredTo(NetVector3 other)
        {
            float dx = X - other.X;
            float dy = Y - other.Y;
            float dz = Z - other.Z;
            return (dx * dx) + (dy * dy) + (dz * dz);
        }
    }

    public enum MatchSessionPhase
    {
        WaitingToStart = 0,
        Active = 1,
        SuddenDeath = 2,
        Completed = 3
    }

    public sealed class HitClaimRequest
    {
        public long SequenceId { get; }
        public int AttackerSlot { get; }
        public int VictimSlot { get; }
        public string WeaponId { get; }
        public float RawDamage { get; }
        public bool IsHeadshot { get; }
        public bool IsSignatureKill { get; }
        public double ClientTimestampSec { get; }

        public HitClaimRequest(
            long sequenceId,
            int attackerSlot,
            int victimSlot,
            string weaponId,
            float rawDamage,
            bool isHeadshot = false,
            bool isSignatureKill = false,
            double clientTimestampSec = 0.0)
        {
            SequenceId = sequenceId;
            AttackerSlot = attackerSlot;
            VictimSlot = victimSlot;
            WeaponId = weaponId;
            RawDamage = rawDamage;
            IsHeadshot = isHeadshot;
            IsSignatureKill = isSignatureKill;
            ClientTimestampSec = clientTimestampSec;
        }
    }

    public sealed class HitConfirmationResult
    {
        public bool Accepted { get; }
        public string RejectionReason { get; }
        public long SequenceId { get; }
        public int AttackerSlot { get; }
        public int VictimSlot { get; }
        public float AppliedDamage { get; }
        public bool Killed { get; }
        public IReadOnlyList<int> AssistSlots { get; }
        public int SnapshotRevision { get; }

        public HitConfirmationResult(
            bool accepted,
            string rejectionReason,
            long sequenceId,
            int attackerSlot,
            int victimSlot,
            float appliedDamage,
            bool killed,
            IReadOnlyList<int> assistSlots,
            int snapshotRevision)
        {
            Accepted = accepted;
            RejectionReason = rejectionReason;
            SequenceId = sequenceId;
            AttackerSlot = attackerSlot;
            VictimSlot = victimSlot;
            AppliedDamage = appliedDamage;
            Killed = killed;
            AssistSlots = assistSlots;
            SnapshotRevision = snapshotRevision;
        }
    }

    public sealed class KillFeedEntry
    {
        public long SequenceId { get; }
        public double TimestampSec { get; }
        public int KillerSlot { get; }
        public string KillerName { get; }
        public int KillerTeam { get; }
        public int VictimSlot { get; }
        public string VictimName { get; }
        public int VictimTeam { get; }
        public string WeaponId { get; }
        public bool IsHeadshot { get; }
        public bool IsSignatureKill { get; }
        public int PrimaryAssistSlot { get; }

        public KillFeedEntry(
            long sequenceId,
            double timestampSec,
            int killerSlot,
            string killerName,
            int killerTeam,
            int victimSlot,
            string victimName,
            int victimTeam,
            string weaponId,
            bool isHeadshot,
            bool isSignatureKill,
            int primaryAssistSlot)
        {
            SequenceId = sequenceId;
            TimestampSec = timestampSec;
            KillerSlot = killerSlot;
            KillerName = killerName;
            KillerTeam = killerTeam;
            VictimSlot = victimSlot;
            VictimName = victimName;
            VictimTeam = victimTeam;
            WeaponId = weaponId;
            IsHeadshot = isHeadshot;
            IsSignatureKill = isSignatureKill;
            PrimaryAssistSlot = primaryAssistSlot;
        }
    }

    public sealed class ScoreboardSlotEntry
    {
        public int SlotIndex { get; }
        public int Team { get; }
        public SlotOccupantType OccupantType { get; }
        public string PlayerId { get; }
        public string DisplayName { get; }
        public int Kills { get; }
        public int Deaths { get; }
        public int Assists { get; }
        public float TotalDamage { get; }
        public bool IsAlive { get; }
        public double RespawnTimerSec { get; }
        public int SlotRevision { get; }

        public ScoreboardSlotEntry(
            int slotIndex,
            int team,
            SlotOccupantType occupantType,
            string playerId,
            string displayName,
            int kills,
            int deaths,
            int assists,
            float totalDamage,
            bool isAlive,
            double respawnTimerSec,
            int slotRevision)
        {
            SlotIndex = slotIndex;
            Team = team;
            OccupantType = occupantType;
            PlayerId = playerId;
            DisplayName = displayName;
            Kills = kills;
            Deaths = deaths;
            Assists = assists;
            TotalDamage = totalDamage;
            IsAlive = isAlive;
            RespawnTimerSec = respawnTimerSec;
            SlotRevision = slotRevision;
        }
    }

    public sealed class ScoreboardSnapshot
    {
        public int Revision { get; }
        public MatchSessionPhase Phase { get; }
        public int AlphaScore { get; }
        public int BravoScore { get; }
        public double RemainingSeconds { get; }
        public int WinningTeam { get; }
        public IReadOnlyList<ScoreboardSlotEntry> Slots { get; }

        public ScoreboardSnapshot(
            int revision,
            MatchSessionPhase phase,
            int alphaScore,
            int bravoScore,
            double remainingSeconds,
            int winningTeam,
            IReadOnlyList<ScoreboardSlotEntry> slots)
        {
            Revision = revision;
            Phase = phase;
            AlphaScore = alphaScore;
            BravoScore = bravoScore;
            RemainingSeconds = remainingSeconds;
            WinningTeam = winningTeam;
            Slots = slots;
        }
    }

    public sealed class ScoreboardDelta
    {
        public int FromRevision { get; }
        public int ToRevision { get; }
        public MatchSessionPhase Phase { get; }
        public int AlphaScore { get; }
        public int BravoScore { get; }
        public double RemainingSeconds { get; }
        public int WinningTeam { get; }
        public IReadOnlyList<ScoreboardSlotEntry> ChangedSlots { get; }

        public ScoreboardDelta(
            int fromRevision,
            int toRevision,
            MatchSessionPhase phase,
            int alphaScore,
            int bravoScore,
            double remainingSeconds,
            int winningTeam,
            IReadOnlyList<ScoreboardSlotEntry> changedSlots)
        {
            FromRevision = fromRevision;
            ToRevision = toRevision;
            Phase = phase;
            AlphaScore = alphaScore;
            BravoScore = bravoScore;
            RemainingSeconds = remainingSeconds;
            WinningTeam = winningTeam;
            ChangedSlots = changedSlots;
        }
    }

    public sealed class SpawnPointCandidate
    {
        public string SpawnId { get; }
        public int Team { get; }
        public NetVector3 Position { get; }
        public bool HasEnemyLineOfSight { get; }

        public SpawnPointCandidate(
            string spawnId,
            int team,
            NetVector3 position,
            bool hasEnemyLineOfSight = false)
        {
            SpawnId = spawnId;
            Team = team;
            Position = position;
            HasEnemyLineOfSight = hasEnemyLineOfSight;
        }
    }

    /// <summary>
    /// Host-authoritative 4v4 TDM session controller managing hit validation, scoreboard snapshots/deltas,
    /// deterministic farthest-safe-spawn selection, and kill-feed streaming.
    /// </summary>
    public sealed class NetworkMatchSession
    {
        public const int DefaultScoreLimit = 40;
        public const double DefaultMatchDurationSec = 300.0;
        public const double SuddenDeathDurationSec = 30.0;
        public const double RespawnDelaySec = 3.0;
        public const double SpawnShieldDurationSec = 1.5;
        public const double AssistWindowSec = 5.0;
        public const float AssistDamageThresholdFraction = 0.25f;
        public const float MaxSanitizedSingleHitDamage = 250f;
        public const int MaxKillFeedEntries = 16;

        private sealed class SlotRuntime
        {
            public int SlotIndex;
            public int Team;
            public SlotOccupantType OccupantType;
            public string PlayerId;
            public string DisplayName;
            public float MaxHealth = 100f;
            public float CurrentHealth = 100f;
            public int Kills;
            public int Deaths;
            public int Assists;
            public float TotalDamage;
            public bool IsAlive;
            public double RespawnTimerSec;
            public double SpawnShieldRemainingSec;
            public int SlotRevision;
            public readonly Dictionary<int, (float Damage, double LastHitSec)> RecentAttackers =
                new Dictionary<int, (float Damage, double LastHitSec)>();
        }

        private readonly SlotRuntime[] _slots = new SlotRuntime[BotBackfillCoordinator.TotalSlots];
        private readonly List<KillFeedEntry> _killFeed = new List<KillFeedEntry>();

        private long _nextKillFeedSeq = 1;
        private int _revision = 1;

        public string MatchId { get; }
        public string ArenaId { get; }
        public int ScoreLimit { get; }
        public MatchSessionPhase Phase { get; private set; } = MatchSessionPhase.WaitingToStart;
        public int AlphaScore { get; private set; }
        public int BravoScore { get; private set; }
        public double ElapsedSeconds { get; private set; }
        public double RemainingSeconds { get; private set; }
        public int WinningTeam { get; private set; } = -1;
        public int CurrentRevision => _revision;
        public IReadOnlyList<KillFeedEntry> KillFeed => _killFeed;

        public event Action<HitConfirmationResult> OnHitConfirmed;
        public event Action<KillFeedEntry> OnKillFeedEmitted;
        public event Action<int> OnSlotRespawned;
        public event Action<int> OnMatchCompleted;

        public NetworkMatchSession(
            string matchId,
            string arenaId = "arena_foundry",
            int scoreLimit = DefaultScoreLimit,
            double matchDurationSec = DefaultMatchDurationSec)
        {
            MatchId = string.IsNullOrWhiteSpace(matchId) ? "match_0001" : matchId;
            ArenaId = string.IsNullOrWhiteSpace(arenaId) ? "arena_foundry" : arenaId;
            ScoreLimit = scoreLimit > 0 ? scoreLimit : DefaultScoreLimit;
            RemainingSeconds = matchDurationSec > 0.0 ? matchDurationSec : DefaultMatchDurationSec;

            for (int i = 0; i < BotBackfillCoordinator.TotalSlots; i++)
            {
                int team = i < BotBackfillCoordinator.SlotsPerTeam
                    ? BotBackfillCoordinator.TeamAlpha
                    : BotBackfillCoordinator.TeamBravo;
                _slots[i] = new SlotRuntime
                {
                    SlotIndex = i,
                    Team = team,
                    SlotRevision = 1
                };
            }
        }

        public void SyncSlotsFromCoordinator(BotBackfillCoordinator coordinator)
        {
            if (coordinator == null)
            {
                throw new ArgumentNullException(nameof(coordinator));
            }

            IReadOnlyList<MatchSlotState> source = coordinator.Slots;
            for (int i = 0; i < BotBackfillCoordinator.TotalSlots; i++)
            {
                MatchSlotState src = source[i];
                SlotRuntime dst = _slots[i];

                bool occupantChanged = dst.OccupantType != src.OccupantType ||
                                       !string.Equals(dst.PlayerId, src.PlayerId, StringComparison.Ordinal);

                dst.OccupantType = src.OccupantType;
                dst.PlayerId = src.PlayerId;
                dst.DisplayName = src.DisplayName;

                if (occupantChanged)
                {
                    dst.CurrentHealth = dst.MaxHealth;
                    dst.IsAlive = src.OccupantType != SlotOccupantType.Empty;
                    dst.RespawnTimerSec = 0.0;
                    dst.SpawnShieldRemainingSec = dst.IsAlive ? SpawnShieldDurationSec : 0.0;
                    dst.RecentAttackers.Clear();
                    BumpSlotRevision(dst);
                }
            }
        }

        public void StartMatch()
        {
            if (Phase != MatchSessionPhase.WaitingToStart)
            {
                return;
            }

            Phase = MatchSessionPhase.Active;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].OccupantType != SlotOccupantType.Empty)
                {
                    _slots[i].IsAlive = true;
                    _slots[i].CurrentHealth = _slots[i].MaxHealth;
                    _slots[i].RespawnTimerSec = 0.0;
                    _slots[i].SpawnShieldRemainingSec = SpawnShieldDurationSec;
                    BumpSlotRevision(_slots[i]);
                }
            }

            _revision++;
        }

        public void ConfigureSlotHealth(int slotIndex, float maxHealth)
        {
            ValidateSlotIndex(slotIndex);
            if (maxHealth <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxHealth));
            }

            _slots[slotIndex].MaxHealth = maxHealth;
            if (_slots[slotIndex].IsAlive)
            {
                _slots[slotIndex].CurrentHealth = maxHealth;
            }
        }

        public HitConfirmationResult ProcessHitClaim(HitClaimRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (Phase != MatchSessionPhase.Active && Phase != MatchSessionPhase.SuddenDeath)
            {
                return RejectHit(request, "MatchNotActive");
            }

            if (!IsValidSlot(request.AttackerSlot) || !IsValidSlot(request.VictimSlot))
            {
                return RejectHit(request, "InvalidSlot");
            }

            if (request.AttackerSlot == request.VictimSlot)
            {
                return RejectHit(request, "SelfDamageNotAllowed");
            }

            SlotRuntime attacker = _slots[request.AttackerSlot];
            SlotRuntime victim = _slots[request.VictimSlot];

            if (attacker.OccupantType == SlotOccupantType.Empty || victim.OccupantType == SlotOccupantType.Empty)
            {
                return RejectHit(request, "EmptySlot");
            }

            if (attacker.Team == victim.Team)
            {
                return RejectHit(request, "FriendlyFireBlocked");
            }

            if (!attacker.IsAlive || !victim.IsAlive)
            {
                return RejectHit(request, "CombatantNotAlive");
            }

            if (request.RawDamage <= 0f)
            {
                return RejectHit(request, "NonPositiveDamage");
            }

            // Firing cancels attacker's spawn invulnerability immediately per SPEC.md 2.1.
            if (attacker.SpawnShieldRemainingSec > 0.0)
            {
                attacker.SpawnShieldRemainingSec = 0.0;
            }

            if (victim.SpawnShieldRemainingSec > 0.0)
            {
                return RejectHit(request, "VictimSpawnShieldActive");
            }

            float clampedDamage = Math.Min(request.RawDamage, MaxSanitizedSingleHitDamage);
            float appliedDamage = Math.Min(clampedDamage, victim.CurrentHealth);

            victim.CurrentHealth -= appliedDamage;
            attacker.TotalDamage += appliedDamage;

            if (victim.RecentAttackers.TryGetValue(attacker.SlotIndex, out var prev))
            {
                victim.RecentAttackers[attacker.SlotIndex] = (prev.Damage + appliedDamage, ElapsedSeconds);
            }
            else
            {
                victim.RecentAttackers[attacker.SlotIndex] = (appliedDamage, ElapsedSeconds);
            }

            bool killed = victim.CurrentHealth <= 0.001f;
            var assistSlots = new List<int>();

            if (killed)
            {
                victim.CurrentHealth = 0f;
                victim.IsAlive = false;
                victim.RespawnTimerSec = RespawnDelaySec;
                victim.Deaths++;
                attacker.Kills++;

                float assistMinDamage = victim.MaxHealth * AssistDamageThresholdFraction;
                foreach (KeyValuePair<int, (float Damage, double LastHitSec)> kvp in victim.RecentAttackers)
                {
                    if (kvp.Key == attacker.SlotIndex)
                    {
                        continue;
                    }

                    if ((ElapsedSeconds - kvp.Value.LastHitSec) <= AssistWindowSec &&
                        kvp.Value.Damage >= assistMinDamage)
                    {
                        assistSlots.Add(kvp.Key);
                        _slots[kvp.Key].Assists++;
                        BumpSlotRevision(_slots[kvp.Key]);
                    }
                }

                assistSlots.Sort();
                victim.RecentAttackers.Clear();

                if (attacker.Team == BotBackfillCoordinator.TeamAlpha)
                {
                    AlphaScore++;
                }
                else
                {
                    BravoScore++;
                }

                var entry = new KillFeedEntry(
                    _nextKillFeedSeq++,
                    ElapsedSeconds,
                    attacker.SlotIndex,
                    attacker.DisplayName,
                    attacker.Team,
                    victim.SlotIndex,
                    victim.DisplayName,
                    victim.Team,
                    request.WeaponId ?? string.Empty,
                    request.IsHeadshot,
                    request.IsSignatureKill,
                    assistSlots.Count > 0 ? assistSlots[0] : -1);

                AppendKillFeed(entry);
                OnKillFeedEmitted?.Invoke(entry);
            }

            BumpSlotRevision(attacker);
            BumpSlotRevision(victim);
            _revision++;

            if (killed)
            {
                EvaluateWinConditionOnKill(attacker.Team);
            }

            var result = new HitConfirmationResult(
                true,
                null,
                request.SequenceId,
                request.AttackerSlot,
                request.VictimSlot,
                appliedDamage,
                killed,
                assistSlots,
                _revision);

            OnHitConfirmed?.Invoke(result);
            return result;
        }

        public void Tick(double deltaTimeSec)
        {
            if (deltaTimeSec < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTimeSec), "Delta time cannot be negative.");
            }

            if (Phase != MatchSessionPhase.Active && Phase != MatchSessionPhase.SuddenDeath)
            {
                return;
            }

            ElapsedSeconds += deltaTimeSec;
            RemainingSeconds = Math.Max(0.0, RemainingSeconds - deltaTimeSec);

            bool anySlotChanged = false;
            for (int i = 0; i < _slots.Length; i++)
            {
                SlotRuntime slot = _slots[i];
                if (slot.OccupantType == SlotOccupantType.Empty)
                {
                    continue;
                }

                if (slot.IsAlive)
                {
                    if (slot.SpawnShieldRemainingSec > 0.0)
                    {
                        slot.SpawnShieldRemainingSec = Math.Max(0.0, slot.SpawnShieldRemainingSec - deltaTimeSec);
                    }
                }
                else
                {
                    slot.RespawnTimerSec = Math.Max(0.0, slot.RespawnTimerSec - deltaTimeSec);
                    if (slot.RespawnTimerSec <= 0.0)
                    {
                        slot.IsAlive = true;
                        slot.CurrentHealth = slot.MaxHealth;
                        slot.SpawnShieldRemainingSec = SpawnShieldDurationSec;
                        BumpSlotRevision(slot);
                        anySlotChanged = true;
                        OnSlotRespawned?.Invoke(slot.SlotIndex);
                    }
                }
            }

            if (RemainingSeconds <= 0.0)
            {
                if (Phase == MatchSessionPhase.Active)
                {
                    if (AlphaScore != BravoScore)
                    {
                        CompleteMatch(AlphaScore > BravoScore ? BotBackfillCoordinator.TeamAlpha : BotBackfillCoordinator.TeamBravo);
                        return;
                    }

                    Phase = MatchSessionPhase.SuddenDeath;
                    RemainingSeconds = SuddenDeathDurationSec;
                    _revision++;
                }
                else if (Phase == MatchSessionPhase.SuddenDeath)
                {
                    int winner = ResolveSuddenDeathTiebreak();
                    CompleteMatch(winner);
                    return;
                }
            }

            if (anySlotChanged)
            {
                _revision++;
            }
        }

        public ScoreboardSnapshot BuildScoreboardSnapshot()
        {
            var entries = new List<ScoreboardSlotEntry>(_slots.Length);
            for (int i = 0; i < _slots.Length; i++)
            {
                entries.Add(ToScoreboardEntry(_slots[i]));
            }

            return new ScoreboardSnapshot(
                _revision,
                Phase,
                AlphaScore,
                BravoScore,
                RemainingSeconds,
                WinningTeam,
                entries);
        }

        public ScoreboardDelta ComputeDeltaSince(int clientRevision)
        {
            var changed = new List<ScoreboardSlotEntry>();
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].SlotRevision > clientRevision)
                {
                    changed.Add(ToScoreboardEntry(_slots[i]));
                }
            }

            return new ScoreboardDelta(
                clientRevision,
                _revision,
                Phase,
                AlphaScore,
                BravoScore,
                RemainingSeconds,
                WinningTeam,
                changed);
        }

        public IReadOnlyList<KillFeedEntry> GetKillFeedSince(long lastSequenceId)
        {
            var results = new List<KillFeedEntry>();
            for (int i = 0; i < _killFeed.Count; i++)
            {
                if (_killFeed[i].SequenceId > lastSequenceId)
                {
                    results.Add(_killFeed[i]);
                }
            }

            return results;
        }

        /// <summary>
        /// Deterministic farthest-safe-spawn selector evaluating hostile LOS and minimum distance to alive enemies.
        /// </summary>
        public SpawnPointCandidate SelectFarthestSafeSpawn(
            int slotIndex,
            IReadOnlyList<SpawnPointCandidate> candidates,
            IReadOnlyDictionary<int, NetVector3> activeSlotPositions)
        {
            ValidateSlotIndex(slotIndex);
            if (candidates == null || candidates.Count == 0)
            {
                throw new ArgumentException("Spawn candidates cannot be null or empty.", nameof(candidates));
            }

            int friendlyTeam = _slots[slotIndex].Team;
            var teamCandidates = new List<SpawnPointCandidate>();
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].Team == friendlyTeam || candidates[i].Team < 0)
                {
                    teamCandidates.Add(candidates[i]);
                }
            }

            IReadOnlyList<SpawnPointCandidate> pool = teamCandidates.Count > 0 ? teamCandidates : candidates;

            var enemyPositions = new List<NetVector3>();
            if (activeSlotPositions != null)
            {
                for (int i = 0; i < _slots.Length; i++)
                {
                    SlotRuntime other = _slots[i];
                    if (other.OccupantType == SlotOccupantType.Empty ||
                        other.Team == friendlyTeam ||
                        !other.IsAlive)
                    {
                        continue;
                    }

                    if (activeSlotPositions.TryGetValue(other.SlotIndex, out NetVector3 pos))
                    {
                        enemyPositions.Add(pos);
                    }
                }
            }

            SpawnPointCandidate best = null;
            float bestMinDistSq = -1f;

            for (int i = 0; i < pool.Count; i++)
            {
                SpawnPointCandidate candidate = pool[i];
                float minEnemyDistSq = float.MaxValue;
                for (int e = 0; e < enemyPositions.Count; e++)
                {
                    float distSq = candidate.Position.DistanceSquaredTo(enemyPositions[e]);
                    if (distSq < minEnemyDistSq)
                    {
                        minEnemyDistSq = distSq;
                    }
                }

                if (best == null)
                {
                    best = candidate;
                    bestMinDistSq = minEnemyDistSq;
                    continue;
                }

                // Strictly prefer spawns without hostile line-of-sight.
                if (best.HasEnemyLineOfSight && !candidate.HasEnemyLineOfSight)
                {
                    best = candidate;
                    bestMinDistSq = minEnemyDistSq;
                    continue;
                }

                if (!best.HasEnemyLineOfSight && candidate.HasEnemyLineOfSight)
                {
                    continue;
                }

                if (minEnemyDistSq > bestMinDistSq + 0.001f)
                {
                    best = candidate;
                    bestMinDistSq = minEnemyDistSq;
                }
                else if (Math.Abs(minEnemyDistSq - bestMinDistSq) <= 0.001f &&
                         string.CompareOrdinal(candidate.SpawnId, best.SpawnId) < 0)
                {
                    best = candidate;
                    bestMinDistSq = minEnemyDistSq;
                }
            }

            return best;
        }

        private HitConfirmationResult RejectHit(HitClaimRequest request, string reason)
        {
            var rejected = new HitConfirmationResult(
                false,
                reason,
                request.SequenceId,
                request.AttackerSlot,
                request.VictimSlot,
                0f,
                false,
                Array.Empty<int>(),
                _revision);
            OnHitConfirmed?.Invoke(rejected);
            return rejected;
        }

        private void EvaluateWinConditionOnKill(int killerTeam)
        {
            if (Phase == MatchSessionPhase.SuddenDeath)
            {
                CompleteMatch(killerTeam);
                return;
            }

            if (AlphaScore >= ScoreLimit)
            {
                CompleteMatch(BotBackfillCoordinator.TeamAlpha);
            }
            else if (BravoScore >= ScoreLimit)
            {
                CompleteMatch(BotBackfillCoordinator.TeamBravo);
            }
        }

        private int ResolveSuddenDeathTiebreak()
        {
            int alphaAssists = 0;
            int bravoAssists = 0;
            float alphaDamage = 0f;
            float bravoDamage = 0f;

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].Team == BotBackfillCoordinator.TeamAlpha)
                {
                    alphaAssists += _slots[i].Assists;
                    alphaDamage += _slots[i].TotalDamage;
                }
                else
                {
                    bravoAssists += _slots[i].Assists;
                    bravoDamage += _slots[i].TotalDamage;
                }
            }

            if (alphaAssists != bravoAssists)
            {
                return alphaAssists > bravoAssists
                    ? BotBackfillCoordinator.TeamAlpha
                    : BotBackfillCoordinator.TeamBravo;
            }

            return alphaDamage >= bravoDamage
                ? BotBackfillCoordinator.TeamAlpha
                : BotBackfillCoordinator.TeamBravo;
        }

        private void CompleteMatch(int winningTeam)
        {
            Phase = MatchSessionPhase.Completed;
            WinningTeam = winningTeam;
            _revision++;
            OnMatchCompleted?.Invoke(winningTeam);
        }

        private void AppendKillFeed(KillFeedEntry entry)
        {
            _killFeed.Add(entry);
            if (_killFeed.Count > MaxKillFeedEntries)
            {
                _killFeed.RemoveAt(0);
            }
        }

        private void BumpSlotRevision(SlotRuntime slot)
        {
            slot.SlotRevision = _revision + 1;
        }

        private static ScoreboardSlotEntry ToScoreboardEntry(SlotRuntime s)
        {
            return new ScoreboardSlotEntry(
                s.SlotIndex,
                s.Team,
                s.OccupantType,
                s.PlayerId,
                s.DisplayName,
                s.Kills,
                s.Deaths,
                s.Assists,
                s.TotalDamage,
                s.IsAlive,
                s.RespawnTimerSec,
                s.SlotRevision);
        }

        private static bool IsValidSlot(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < BotBackfillCoordinator.TotalSlots;
        }

        private static void ValidateSlotIndex(int slotIndex)
        {
            if (!IsValidSlot(slotIndex))
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex), "Slot index must be within 0..7.");
            }
        }
    }
}
