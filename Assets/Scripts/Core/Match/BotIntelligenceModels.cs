using System;
using System.Collections.Generic;

namespace FPS.Core.Match
{
    public enum BotPersonality
    {
        Flanker = 0,
        Anchor = 1,
        Rusher = 2,
        Support = 3
    }

    public enum BotDifficultyPreset
    {
        Recruit = 0,
        Standard = 1,
        Tactical = 2,
        Veteran = 3
    }

    /// <summary>
    /// Deterministic skill curve parameters driving NavMesh AI aim, reaction, cover-peeking, and utility use.
    /// </summary>
    public readonly struct BotSkillCurve
    {
        public BotDifficultyPreset Preset { get; }
        public float ReactionTimeMinSec { get; }
        public float ReactionTimeMaxSec { get; }
        public float AimAccuracyRatio { get; }
        public float HeadshotBiasRatio { get; }
        public float CoverPeekFrequency { get; }
        public float AbilityUseScoreThreshold { get; }
        public float GrenadeUseProbability { get; }
        public float RetreatHealthFraction { get; }
        public float DownedAllyAssistPriority { get; }

        public BotSkillCurve(
            BotDifficultyPreset preset,
            float reactionTimeMinSec,
            float reactionTimeMaxSec,
            float aimAccuracyRatio,
            float headshotBiasRatio,
            float coverPeekFrequency,
            float abilityUseScoreThreshold,
            float grenadeUseProbability,
            float retreatHealthFraction,
            float downedAllyAssistPriority)
        {
            Preset = preset;
            ReactionTimeMinSec = reactionTimeMinSec;
            ReactionTimeMaxSec = reactionTimeMaxSec;
            AimAccuracyRatio = aimAccuracyRatio;
            HeadshotBiasRatio = headshotBiasRatio;
            CoverPeekFrequency = coverPeekFrequency;
            AbilityUseScoreThreshold = abilityUseScoreThreshold;
            GrenadeUseProbability = grenadeUseProbability;
            RetreatHealthFraction = retreatHealthFraction;
            DownedAllyAssistPriority = downedAllyAssistPriority;
        }

        public static BotSkillCurve FromPreset(BotDifficultyPreset preset, float hiddenDifficultyScalar = 1.0f)
        {
            float scalar = Clamp(hiddenDifficultyScalar, 0.80f, 1.20f);
            float invScalar = 1.0f / scalar;

            switch (preset)
            {
                case BotDifficultyPreset.Recruit:
                    return new BotSkillCurve(
                        preset,
                        reactionTimeMinSec: 0.42f * invScalar,
                        reactionTimeMaxSec: 0.68f * invScalar,
                        aimAccuracyRatio: Clamp(0.36f * scalar, 0.20f, 0.90f),
                        headshotBiasRatio: 0.08f,
                        coverPeekFrequency: 0.35f,
                        abilityUseScoreThreshold: 0.72f,
                        grenadeUseProbability: 0.15f,
                        retreatHealthFraction: 0.25f,
                        downedAllyAssistPriority: 0.60f);

                case BotDifficultyPreset.Tactical:
                    return new BotSkillCurve(
                        preset,
                        reactionTimeMinSec: 0.22f * invScalar,
                        reactionTimeMaxSec: 0.38f * invScalar,
                        aimAccuracyRatio: Clamp(0.62f * scalar, 0.25f, 0.92f),
                        headshotBiasRatio: 0.20f,
                        coverPeekFrequency: 0.72f,
                        abilityUseScoreThreshold: 0.55f,
                        grenadeUseProbability: 0.40f,
                        retreatHealthFraction: 0.34f,
                        downedAllyAssistPriority: 0.85f);

                case BotDifficultyPreset.Veteran:
                    return new BotSkillCurve(
                        preset,
                        reactionTimeMinSec: 0.16f * invScalar,
                        reactionTimeMaxSec: 0.28f * invScalar,
                        aimAccuracyRatio: Clamp(0.76f * scalar, 0.30f, 0.94f),
                        headshotBiasRatio: 0.28f,
                        coverPeekFrequency: 0.85f,
                        abilityUseScoreThreshold: 0.45f,
                        grenadeUseProbability: 0.55f,
                        retreatHealthFraction: 0.38f,
                        downedAllyAssistPriority: 0.95f);

                default: // Standard
                    return new BotSkillCurve(
                        BotDifficultyPreset.Standard,
                        reactionTimeMinSec: 0.30f * invScalar,
                        reactionTimeMaxSec: 0.50f * invScalar,
                        aimAccuracyRatio: Clamp(0.48f * scalar, 0.25f, 0.90f),
                        headshotBiasRatio: 0.14f,
                        coverPeekFrequency: 0.55f,
                        abilityUseScoreThreshold: 0.64f,
                        grenadeUseProbability: 0.28f,
                        retreatHealthFraction: 0.30f,
                        downedAllyAssistPriority: 0.75f);
            }
        }

        public float SampleReactionTimeSec(float normalizedRandom01)
        {
            float t = Clamp(normalizedRandom01, 0f, 1f);
            return ReactionTimeMinSec + ((ReactionTimeMaxSec - ReactionTimeMinSec) * t);
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            return value > max ? max : value;
        }
    }

    /// <summary>
    /// Identity, preferred operator/weapon, and personality archetype for a match bot.
    /// </summary>
    public sealed class BotIdentityProfile
    {
        public string BotId { get; }
        public string Callsign { get; }
        public BotPersonality Personality { get; }
        public string OperatorId { get; }
        public string PrimaryWeaponId { get; }
        public float PreferredEngagementRangeMeters { get; }
        public float FlankWeight { get; }
        public float ObjectiveWeight { get; }

        public BotIdentityProfile(
            string botId,
            string callsign,
            BotPersonality personality,
            string operatorId,
            string primaryWeaponId,
            float preferredEngagementRangeMeters,
            float flankWeight,
            float objectiveWeight)
        {
            BotId = botId ?? throw new ArgumentNullException(nameof(botId));
            Callsign = callsign ?? throw new ArgumentNullException(nameof(callsign));
            Personality = personality;
            OperatorId = operatorId ?? "op_vanguard";
            PrimaryWeaponId = primaryWeaponId ?? "wpn_ar9_pulse";
            PreferredEngagementRangeMeters = preferredEngagementRangeMeters;
            FlankWeight = flankWeight;
            ObjectiveWeight = objectiveWeight;
        }
    }

    /// <summary>
    /// Builds balanced, role-varied 4-bot squad rosters so teams never clump with identical behavior.
    /// </summary>
    public static class BotRosterGenerator
    {
        private static readonly string[] Callsigns =
        {
            "Kestrel-1", "Cipher-4", "Bastion-7", "Triage-2",
            "Striker-9", "Wraith-3", "Bulwark-6", "Mender-5"
        };

        public static IReadOnlyList<BotIdentityProfile> BuildBalancedSquad(TeamId team, int seed = 0)
        {
            int offset = team == TeamId.Alpha ? 0 : 4;
            int shift = Math.Abs(seed) % 4;

            return new[]
            {
                new BotIdentityProfile(
                    $"bot_{team}_rusher",
                    Callsigns[(offset + ((0 + shift) % 4)) % Callsigns.Length],
                    BotPersonality.Rusher,
                    "op_vanguard",
                    "wpn_ar9_pulse",
                    preferredEngagementRangeMeters: 14f,
                    flankWeight: 0.45f,
                    objectiveWeight: 0.80f),
                new BotIdentityProfile(
                    $"bot_{team}_flanker",
                    Callsigns[(offset + ((1 + shift) % 4)) % Callsigns.Length],
                    BotPersonality.Flanker,
                    "op_phantom",
                    "wpn_vectork_smg",
                    preferredEngagementRangeMeters: 11f,
                    flankWeight: 0.92f,
                    objectiveWeight: 0.55f),
                new BotIdentityProfile(
                    $"bot_{team}_anchor",
                    Callsigns[(offset + ((2 + shift) % 4)) % Callsigns.Length],
                    BotPersonality.Anchor,
                    "op_aegis",
                    "wpn_breacher12_shotgun",
                    preferredEngagementRangeMeters: 16f,
                    flankWeight: 0.20f,
                    objectiveWeight: 0.95f),
                new BotIdentityProfile(
                    $"bot_{team}_support",
                    Callsigns[(offset + ((3 + shift) % 4)) % Callsigns.Length],
                    BotPersonality.Support,
                    "op_pulse",
                    "wpn_ar9_pulse",
                    preferredEngagementRangeMeters: 18f,
                    flankWeight: 0.35f,
                    objectiveWeight: 0.90f)
            };
        }
    }

    /// <summary>
    /// Hidden rolling win-rate & combat performance tracker that tunes offline bot difficulty smoothly
    /// without ever exposing an ELO number or ranked division to the player.
    /// </summary>
    public sealed class AdaptiveDifficultyTracker
    {
        public const int MaxHistoryWindow = 10;
        public const float MinScalar = 0.80f;
        public const float MaxScalar = 1.20f;

        private readonly Queue<float> _recentPerformanceScores = new Queue<float>(MaxHistoryWindow);

        public int RecordedMatches => _recentPerformanceScores.Count;

        public float CurrentHiddenScalar { get; private set; } = 1.0f;

        public void RecordMatchOutcome(bool wonMatch, int kills, int deaths, int assists)
        {
            float kdRatio = (kills + (assists * 0.5f)) / Math.Max(1.0f, deaths);
            float normalizedKd = Math.Min(2.0f, Math.Max(0.25f, kdRatio)) / 2.0f; // 0.125 .. 1.0
            float winSignal = wonMatch ? 1.0f : 0.0f;
            float composite = (winSignal * 0.65f) + (normalizedKd * 0.35f);

            while (_recentPerformanceScores.Count >= MaxHistoryWindow)
            {
                _recentPerformanceScores.Dequeue();
            }

            _recentPerformanceScores.Enqueue(composite);
            RecomputeScalar();
        }

        public BotDifficultyPreset RecommendPreset()
        {
            if (CurrentHiddenScalar <= 0.88f)
            {
                return BotDifficultyPreset.Recruit;
            }

            if (CurrentHiddenScalar >= 1.13f)
            {
                return BotDifficultyPreset.Veteran;
            }

            if (CurrentHiddenScalar >= 1.04f)
            {
                return BotDifficultyPreset.Tactical;
            }

            return BotDifficultyPreset.Standard;
        }

        public float[] ExportHistorySnapshot()
        {
            return _recentPerformanceScores.ToArray();
        }

        public void ImportHistorySnapshot(IReadOnlyList<float> scores)
        {
            _recentPerformanceScores.Clear();
            if (scores == null)
            {
                CurrentHiddenScalar = 1.0f;
                return;
            }

            int start = Math.Max(0, scores.Count - MaxHistoryWindow);
            for (int i = start; i < scores.Count; i++)
            {
                float clamped = Math.Max(0f, Math.Min(1f, scores[i]));
                _recentPerformanceScores.Enqueue(clamped);
            }

            RecomputeScalar();
        }

        private void RecomputeScalar()
        {
            if (_recentPerformanceScores.Count == 0)
            {
                CurrentHiddenScalar = 1.0f;
                return;
            }

            float sum = 0f;
            foreach (float score in _recentPerformanceScores)
            {
                sum += score;
            }

            float avg = sum / _recentPerformanceScores.Count; // 0.0 .. 1.0, neutral = 0.5
            float delta = (avg - 0.5f) * 0.40f; // -0.20 .. +0.20
            CurrentHiddenScalar = Math.Max(MinScalar, Math.Min(MaxScalar, 1.0f + delta));
        }
    }
}
