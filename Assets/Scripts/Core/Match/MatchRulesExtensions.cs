using System;
using System.Collections.Generic;

namespace FPS.Core.Match
{
    /// <summary>
    /// Engine-independent 3D coordinate vector for pure C# spatial rules inside FPS.Core.
    /// </summary>
    public readonly struct CoreVector3
    {
        public float X { get; }
        public float Y { get; }
        public float Z { get; }

        public CoreVector3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static CoreVector3 Zero => new CoreVector3(0f, 0f, 0f);

        public static float DistanceSquared(in CoreVector3 a, in CoreVector3 b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            float dz = a.Z - b.Z;
            return (dx * dx) + (dy * dy) + (dz * dz);
        }

        public static float Distance(in CoreVector3 a, in CoreVector3 b)
        {
            return (float)Math.Sqrt(DistanceSquared(a, b));
        }
    }

    /// <summary>
    /// Candidate spawn point metadata evaluated by <see cref="RespawnRuleEngine"/>.
    /// </summary>
    public readonly struct SpawnPointCandidate
    {
        public int SpawnIndex { get; }
        public TeamId PreferredTeam { get; }
        public CoreVector3 Position { get; }
        public bool HasEnemyLineOfSight { get; }
        public float SecondsSinceLastUsed { get; }

        public SpawnPointCandidate(
            int spawnIndex,
            TeamId preferredTeam,
            CoreVector3 position,
            bool hasEnemyLineOfSight = false,
            float secondsSinceLastUsed = 10f)
        {
            SpawnIndex = spawnIndex;
            PreferredTeam = preferredTeam;
            Position = position;
            HasEnemyLineOfSight = hasEnemyLineOfSight;
            SecondsSinceLastUsed = Math.Max(0f, secondsSinceLastUsed);
        }
    }

    /// <summary>
    /// Recent death location used by the scored spawn selector to avoid respawning into fresh kill zones.
    /// </summary>
    public readonly struct RecentDeathEvent
    {
        public CoreVector3 Position { get; }
        public float TimestampSec { get; }

        public RecentDeathEvent(CoreVector3 position, float timestampSec)
        {
            Position = position;
            TimestampSec = timestampSec;
        }
    }

    /// <summary>
    /// Extended spawn candidate supporting team home zones, flip zones, LOS rejection, and reuse tracking.
    /// </summary>
    public readonly struct ScoredSpawnCandidate
    {
        public int SpawnIndex { get; }
        public TeamId PreferredTeam { get; }
        public bool IsFlipZone { get; }
        public CoreVector3 Position { get; }
        public bool HasEnemyLineOfSight { get; }
        public float SecondsSinceLastUsed { get; }

        public ScoredSpawnCandidate(
            int spawnIndex,
            TeamId preferredTeam,
            CoreVector3 position,
            bool isFlipZone = false,
            bool hasEnemyLineOfSight = false,
            float secondsSinceLastUsed = 10f)
        {
            SpawnIndex = spawnIndex;
            PreferredTeam = preferredTeam;
            IsFlipZone = isFlipZone;
            Position = position;
            HasEnemyLineOfSight = hasEnemyLineOfSight;
            SecondsSinceLastUsed = Math.Max(0f, secondsSinceLastUsed);
        }
    }

    /// <summary>
    /// Context snapshot passed into <see cref="RespawnRuleEngine.SelectScoredSpawnIndex"/>.
    /// </summary>
    public readonly struct SpawnSelectionContext
    {
        public GameMode Mode { get; }
        public TeamId SpawningTeam { get; }
        public float CurrentTimeSec { get; }
        public bool SidesFlipped { get; }
        public IReadOnlyList<CoreVector3> AliveEnemyPositions { get; }
        public IReadOnlyList<CoreVector3> AliveAllyPositions { get; }
        public IReadOnlyList<RecentDeathEvent> RecentDeaths { get; }
        public IReadOnlyList<CoreVector3> OwnedObjectivePositions { get; }

        public SpawnSelectionContext(
            GameMode mode,
            TeamId spawningTeam,
            float currentTimeSec,
            bool sidesFlipped,
            IReadOnlyList<CoreVector3> aliveEnemyPositions,
            IReadOnlyList<CoreVector3> aliveAllyPositions = null,
            IReadOnlyList<RecentDeathEvent> recentDeaths = null,
            IReadOnlyList<CoreVector3> ownedObjectivePositions = null)
        {
            Mode = mode;
            SpawningTeam = spawningTeam;
            CurrentTimeSec = currentTimeSec;
            SidesFlipped = sidesFlipped;
            AliveEnemyPositions = aliveEnemyPositions;
            AliveAllyPositions = aliveAllyPositions;
            RecentDeaths = recentDeaths;
            OwnedObjectivePositions = ownedObjectivePositions;
        }
    }

    /// <summary>
    /// Deterministic smart-spawn selection and anti-spawn-camp protection calculator.
    /// </summary>
    public static class RespawnRuleEngine
    {
        public const float BaseRespawnDelaySec = 3.0f;
        public const float SuddenDeathRespawnDelaySec = 4.0f;
        public const float BaseSpawnShieldSec = 1.5f;
        public const float SpawnProtectionDurationSec = 1.5f;
        public const float SpawnCampBonusShieldSec = 1.0f;
        public const float SpawnDangerRadiusMeters = 14.0f;
        public const float RejectionRadiusTeamMeters = 15.0f;
        public const float RejectionRadiusFfaMeters = 25.0f;
        public const float RecentDeathWindowSec = 10.0f;
        public const float RecentDeathRadiusMeters = 12.0f;
        public const float RecentDeathPenalty = 22.0f;
        public const int TdmFlipEnemyThreshold = 3;
        public const float FlipZonePreferredBonus = 10.0f;
        public const float DominationOwnedObjectiveBonus = 18.0f;
        public const float TeamPreferredBonus = 6.0f;
        public const float EnemyLineOfSightPenalty = 100.0f;
        public const float RecentReusePenalty = 12.0f;

        public static float GetRejectionRadiusMeters(GameMode mode)
        {
            return mode == GameMode.FreeForAll ? RejectionRadiusFfaMeters : RejectionRadiusTeamMeters;
        }

        public static bool ShouldFlipTdmSides(int enemiesInAlphaHome, int enemiesInBravoHome)
        {
            return enemiesInAlphaHome >= TdmFlipEnemyThreshold || enemiesInBravoHome >= TdmFlipEnemyThreshold;
        }

        public static bool IsPointRejected(
            in ScoredSpawnCandidate candidate,
            in SpawnSelectionContext context,
            out float nearestEnemyDist)
        {
            nearestEnemyDist = ComputeNearestDistance(candidate.Position, context.AliveEnemyPositions, 60f);
            float rejectRadius = GetRejectionRadiusMeters(context.Mode);

            if (candidate.HasEnemyLineOfSight)
            {
                return true;
            }

            if (context.AliveEnemyPositions != null && context.AliveEnemyPositions.Count > 0 && nearestEnemyDist < rejectRadius)
            {
                return true;
            }

            return false;
        }

        public static int SelectScoredSpawnIndex(
            in SpawnSelectionContext context,
            IReadOnlyList<ScoredSpawnCandidate> candidates,
            out bool usedFallback)
        {
            if (candidates == null || candidates.Count == 0)
            {
                throw new ArgumentException("At least one spawn candidate is required.", nameof(candidates));
            }

            bool foundValid = false;
            int bestValidIndex = candidates[0].SpawnIndex;
            float bestValidScore = float.NegativeInfinity;

            int bestFallbackIndex = candidates[0].SpawnIndex;
            float bestFallbackScore = float.NegativeInfinity;

            TeamId preferredSide = context.SidesFlipped
                ? (context.SpawningTeam == TeamId.Alpha ? TeamId.Bravo : TeamId.Alpha)
                : context.SpawningTeam;

            for (int i = 0; i < candidates.Count; i++)
            {
                ScoredSpawnCandidate candidate = candidates[i];
                bool rejected = IsPointRejected(in candidate, in context, out float nearestEnemyDist);

                // Base score: further from nearest enemy is safer (capped so objectives/deaths remain meaningful).
                float score = Math.Min(50f, nearestEnemyDist);

                if (context.Mode != GameMode.FreeForAll)
                {
                    if (candidate.PreferredTeam == preferredSide)
                    {
                        score += TeamPreferredBonus;
                        if (context.SidesFlipped && candidate.IsFlipZone)
                        {
                            score += FlipZonePreferredBonus;
                        }
                    }
                    else if (context.SidesFlipped && !candidate.IsFlipZone)
                    {
                        score -= 4.0f;
                    }
                }

                // Penalize recent deaths within 10s inside RecentDeathRadiusMeters.
                if (context.RecentDeaths != null && context.RecentDeaths.Count > 0)
                {
                    int nearbyDeaths = 0;
                    for (int d = 0; d < context.RecentDeaths.Count; d++)
                    {
                        RecentDeathEvent ev = context.RecentDeaths[d];
                        float age = context.CurrentTimeSec - ev.TimestampSec;
                        if (age >= 0f && age <= RecentDeathWindowSec)
                        {
                            float dist = CoreVector3.Distance(candidate.Position, ev.Position);
                            if (dist <= RecentDeathRadiusMeters)
                            {
                                nearbyDeaths++;
                            }
                        }
                    }

                    if (nearbyDeaths > 0)
                    {
                        score -= RecentDeathPenalty * nearbyDeaths;
                    }
                }

                // Teammate proximity preference (8-20m sweet spot; avoid stacking within 2.5m).
                if (context.Mode != GameMode.FreeForAll && context.AliveAllyPositions != null && context.AliveAllyPositions.Count > 0)
                {
                    float nearestAllyDist = ComputeNearestDistance(candidate.Position, context.AliveAllyPositions, 15f);
                    if (nearestAllyDist >= 6f && nearestAllyDist <= 20f)
                    {
                        score += 3.0f;
                    }
                    else if (nearestAllyDist < 2.5f)
                    {
                        score -= 4.0f;
                    }
                }

                // Domination: strongly weight spawns toward owned capture points.
                if (context.Mode == GameMode.Domination && context.OwnedObjectivePositions != null && context.OwnedObjectivePositions.Count > 0)
                {
                    float nearestOwnedObjDist = ComputeNearestDistance(candidate.Position, context.OwnedObjectivePositions, 100f);
                    float objWeight = Math.Max(0f, 1f - (nearestOwnedObjDist / 90f));
                    score += DominationOwnedObjectiveBonus * objWeight;
                }

                if (candidate.SecondsSinceLastUsed < 2.5f)
                {
                    score -= RecentReusePenalty;
                }

                float fallbackScore = score - (candidate.HasEnemyLineOfSight ? EnemyLineOfSightPenalty : 0f);
                if (fallbackScore > bestFallbackScore)
                {
                    bestFallbackScore = fallbackScore;
                    bestFallbackIndex = candidate.SpawnIndex;
                }

                if (!rejected && score > bestValidScore)
                {
                    foundValid = true;
                    bestValidScore = score;
                    bestValidIndex = candidate.SpawnIndex;
                }
            }

            usedFallback = !foundValid;
            return foundValid ? bestValidIndex : bestFallbackIndex;
        }

        public static float ComputeRespawnDelay(MatchPhase phase, int trailingDeficit = 0)
        {
            if (phase == MatchPhase.SuddenDeath)
            {
                return SuddenDeathRespawnDelaySec;
            }

            // Slight respawn cadence relief when heavily trailing (capped at -0.5s).
            float relief = trailingDeficit >= 8 ? 0.5f : 0f;
            return Math.Max(2.0f, BaseRespawnDelaySec - relief);
        }

        public static float ComputeSpawnShieldDuration(float nearestEnemyDistanceMeters)
        {
            if (nearestEnemyDistanceMeters < SpawnDangerRadiusMeters)
            {
                return BaseSpawnShieldSec + SpawnCampBonusShieldSec;
            }

            return BaseSpawnShieldSec;
        }

        public static int SelectBestSpawnIndex(
            TeamId spawningTeam,
            IReadOnlyList<SpawnPointCandidate> candidates,
            IReadOnlyList<CoreVector3> aliveEnemyPositions,
            IReadOnlyList<CoreVector3> aliveAllyPositions = null)
        {
            if (candidates == null || candidates.Count == 0)
            {
                throw new ArgumentException("At least one spawn candidate is required.", nameof(candidates));
            }

            int bestIndex = candidates[0].SpawnIndex;
            float bestScore = float.NegativeInfinity;

            for (int i = 0; i < candidates.Count; i++)
            {
                SpawnPointCandidate candidate = candidates[i];
                float nearestEnemyDist = ComputeNearestDistance(candidate.Position, aliveEnemyPositions, 40f);
                float nearestAllyDist = ComputeNearestDistance(candidate.Position, aliveAllyPositions, 15f);

                float score = Math.Min(45f, nearestEnemyDist);

                if (candidate.PreferredTeam == spawningTeam)
                {
                    score += TeamPreferredBonus;
                }

                if (candidate.HasEnemyLineOfSight)
                {
                    score -= EnemyLineOfSightPenalty;
                }

                if (candidate.SecondsSinceLastUsed < 2.5f)
                {
                    score -= RecentReusePenalty;
                }

                // Prefer moderate proximity to teammates (8-18m) without clumping right on top of them.
                if (aliveAllyPositions != null && aliveAllyPositions.Count > 0)
                {
                    if (nearestAllyDist >= 6f && nearestAllyDist <= 20f)
                    {
                        score += 3.0f;
                    }
                    else if (nearestAllyDist < 2.5f)
                    {
                        score -= 4.0f;
                    }
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestIndex = candidate.SpawnIndex;
                }
            }

            return bestIndex;
        }

        private static float ComputeNearestDistance(
            in CoreVector3 point,
            IReadOnlyList<CoreVector3> positions,
            float fallbackDistance)
        {
            if (positions == null || positions.Count == 0)
            {
                return fallbackDistance;
            }

            float minSq = float.PositiveInfinity;
            for (int i = 0; i < positions.Count; i++)
            {
                float dSq = CoreVector3.DistanceSquared(point, positions[i]);
                if (dSq < minSq)
                {
                    minSq = dSq;
                }
            }

            return (float)Math.Sqrt(minSq);
        }
    }

    /// <summary>
    /// Non-snowballing comeback & momentum output for a team.
    /// Grants capped utility charge rate boosts only — never flat weapon damage or HP inflation.
    /// </summary>
    public readonly struct TeamMomentumState
    {
        public TeamId Team { get; }
        public int ScoreDeficit { get; }
        public bool IsComebackActive { get; }
        public float TacticalCooldownRateMultiplier { get; }
        public float UltimateChargeRateMultiplier { get; }

        public TeamMomentumState(
            TeamId team,
            int scoreDeficit,
            bool isComebackActive,
            float tacticalCooldownRateMultiplier,
            float ultimateChargeRateMultiplier)
        {
            Team = team;
            ScoreDeficit = scoreDeficit;
            IsComebackActive = isComebackActive;
            TacticalCooldownRateMultiplier = tacticalCooldownRateMultiplier;
            UltimateChargeRateMultiplier = ultimateChargeRateMultiplier;
        }
    }

    /// <summary>
    /// Evaluates fair comeback assistance for trailing teams without altering weapon TTK.
    /// </summary>
    public static class MatchMomentumEvaluator
    {
        public const int ComebackActivationDeficit = 6;
        public const float MaxTacticalBoost = 0.20f;
        public const float MaxUltimateBoost = 0.25f;

        public static TeamMomentumState Evaluate(TeamId team, int alphaScore, int bravoScore, MatchPhase phase)
        {
            int teamScore = team == TeamId.Alpha ? alphaScore : bravoScore;
            int enemyScore = team == TeamId.Alpha ? bravoScore : alphaScore;
            int deficit = Math.Max(0, enemyScore - teamScore);

            if (phase != MatchPhase.Active || deficit < ComebackActivationDeficit)
            {
                return new TeamMomentumState(team, deficit, false, 1.0f, 1.0f);
            }

            // Linearly scale from deficit 6..14, capped strictly so comeback stays tactical, never oppressive.
            float t = Math.Min(1.0f, (deficit - ComebackActivationDeficit + 1) / 9.0f);
            float tacticalRate = 1.0f + (MaxTacticalBoost * t);
            float ultRate = 1.0f + (MaxUltimateBoost * t);

            return new TeamMomentumState(team, deficit, true, tacticalRate, ultRate);
        }
    }

    /// <summary>
    /// Non-OP tactical killstreak reward categories (utility & team intel only, no instant-kill streaks).
    /// </summary>
    public enum KillstreakRewardType
    {
        None = 0,
        TacticalCooldownRebate = 1, // 3 streak: shaves 4.0s off tactical cooldown
        SquadRadarPulse = 2,        // 5 streak: reveals enemies on squad radar for 4.0s
        ArmorResupply = 3           // 7 streak: restores full armor + 15% ultimate charge
    }

    /// <summary>
    /// Result emitted when a combatant scores an elimination in <see cref="KillstreakTracker"/>.
    /// </summary>
    public readonly struct KillstreakUpdateResult
    {
        public int SlotIndex { get; }
        public int CurrentStreak { get; }
        public int BestStreak { get; }
        public KillstreakRewardType EarnedReward { get; }
        public bool EndedVictimStreak { get; }
        public int EndedVictimStreakCount { get; }

        public KillstreakUpdateResult(
            int slotIndex,
            int currentStreak,
            int bestStreak,
            KillstreakRewardType earnedReward,
            bool endedVictimStreak,
            int endedVictimStreakCount)
        {
            SlotIndex = slotIndex;
            CurrentStreak = currentStreak;
            BestStreak = bestStreak;
            EarnedReward = earnedReward;
            EndedVictimStreak = endedVictimStreak;
            EndedVictimStreakCount = endedVictimStreakCount;
        }
    }

    /// <summary>
    /// Tracks per-slot active streaks, highest streaks, streak shutdowns, and tactical utility reward thresholds.
    /// </summary>
    public sealed class KillstreakTracker
    {
        public const int Tier1Threshold = 3;
        public const int Tier2Threshold = 5;
        public const int Tier3Threshold = 7;

        private readonly int[] _currentStreaks;
        private readonly int[] _bestStreaks;

        public KillstreakTracker(int totalSlots = TdmMatchEngine.TotalSlots)
        {
            int count = Math.Max(1, totalSlots);
            _currentStreaks = new int[count];
            _bestStreaks = new int[count];
        }

        public void ResetAll()
        {
            Array.Clear(_currentStreaks, 0, _currentStreaks.Length);
            Array.Clear(_bestStreaks, 0, _bestStreaks.Length);
        }

        public int GetCurrentStreak(int slotIndex)
        {
            ValidateSlot(slotIndex);
            return _currentStreaks[slotIndex];
        }

        public int GetBestStreak(int slotIndex)
        {
            ValidateSlot(slotIndex);
            return _bestStreaks[slotIndex];
        }

        public KillstreakUpdateResult RecordElimination(int killerSlot, int victimSlot)
        {
            ValidateSlot(killerSlot);
            ValidateSlot(victimSlot);

            int victimStreak = _currentStreaks[victimSlot];
            bool endedStreak = victimStreak >= Tier1Threshold;
            _currentStreaks[victimSlot] = 0;

            if (killerSlot == victimSlot)
            {
                return new KillstreakUpdateResult(
                    killerSlot,
                    _currentStreaks[killerSlot],
                    _bestStreaks[killerSlot],
                    KillstreakRewardType.None,
                    endedStreak,
                    victimStreak);
            }

            int streak = ++_currentStreaks[killerSlot];
            if (streak > _bestStreaks[killerSlot])
            {
                _bestStreaks[killerSlot] = streak;
            }

            KillstreakRewardType reward = ResolveRewardForStreak(streak);
            return new KillstreakUpdateResult(
                killerSlot,
                streak,
                _bestStreaks[killerSlot],
                reward,
                endedStreak,
                victimStreak);
        }

        public static KillstreakRewardType ResolveRewardForStreak(int streak)
        {
            if (streak == Tier1Threshold)
            {
                return KillstreakRewardType.TacticalCooldownRebate;
            }

            if (streak == Tier2Threshold)
            {
                return KillstreakRewardType.SquadRadarPulse;
            }

            if (streak >= Tier3Threshold && (streak - Tier3Threshold) % 4 == 0)
            {
                return KillstreakRewardType.ArmorResupply;
            }

            return KillstreakRewardType.None;
        }

        private void ValidateSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _currentStreaks.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }
        }
    }

    public enum SquadObjectiveType
    {
        HoldCentralConduit = 0,
        SquadAssistChain = 1,
        MarkedEliminations = 2,
        SupportAndMitigate = 3
    }

    /// <summary>
    /// Optional per-match squad mini-contract encouraging teamplay in 4v4 TDM.
    /// </summary>
    public sealed class SquadObjectiveState
    {
        public string Id { get; }
        public string Title { get; }
        public SquadObjectiveType Type { get; }
        public float TargetValue { get; }
        public float CurrentValue { get; private set; }
        public int BonusScrapReward { get; }
        public float BonusUltimateCharge { get; }
        public bool IsCompleted => CurrentValue >= TargetValue;

        public SquadObjectiveState(
            string id,
            string title,
            SquadObjectiveType type,
            float targetValue,
            int bonusScrapReward = 25,
            float bonusUltimateCharge = 20f)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Type = type;
            TargetValue = Math.Max(1f, targetValue);
            BonusScrapReward = Math.Max(0, bonusScrapReward);
            BonusUltimateCharge = Math.Max(0f, bonusUltimateCharge);
        }

        public bool AddProgress(float delta)
        {
            if (delta <= 0f || IsCompleted)
            {
                return false;
            }

            CurrentValue = Math.Min(TargetValue, CurrentValue + delta);
            return IsCompleted;
        }
    }

    /// <summary>
    /// Manages active per-match squad objectives for Alpha and Bravo teams.
    /// </summary>
    public sealed class SquadObjectiveTracker
    {
        private readonly Dictionary<TeamId, SquadObjectiveState> _activeByTeam =
            new Dictionary<TeamId, SquadObjectiveState>();

        public void AssignObjective(TeamId team, SquadObjectiveState objective)
        {
            _activeByTeam[team] = objective ?? throw new ArgumentNullException(nameof(objective));
        }

        public void AssignDefaultObjectives(int seed = 0)
        {
            int index = Math.Abs(seed) % 4;
            AssignObjective(TeamId.Alpha, CreateTemplate((SquadObjectiveType)index));
            AssignObjective(TeamId.Bravo, CreateTemplate((SquadObjectiveType)((index + 1) % 4)));
        }

        public SquadObjectiveState GetObjective(TeamId team)
        {
            return _activeByTeam.TryGetValue(team, out SquadObjectiveState state) ? state : null;
        }

        public bool RecordProgress(TeamId team, SquadObjectiveType type, float delta)
        {
            if (!_activeByTeam.TryGetValue(team, out SquadObjectiveState state) || state.Type != type)
            {
                return false;
            }

            return state.AddProgress(delta);
        }

        private static SquadObjectiveState CreateTemplate(SquadObjectiveType type)
        {
            switch (type)
            {
                case SquadObjectiveType.HoldCentralConduit:
                    return new SquadObjectiveState("sq_conduit", "Hold Central Conduit 20s", type, 20f, 30, 25f);
                case SquadObjectiveType.SquadAssistChain:
                    return new SquadObjectiveState("sq_assists", "Score 5 Squad Assists", type, 5f, 25, 20f);
                case SquadObjectiveType.MarkedEliminations:
                    return new SquadObjectiveState("sq_marked", "Eliminate 4 Marked Hostiles", type, 4f, 25, 20f);
                default:
                    return new SquadObjectiveState("sq_support", "Heal or Mitigate 250 Damage", type, 250f, 30, 25f);
            }
        }
    }
}
