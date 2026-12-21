using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using FPS.Core.Catalog;
using FPS.Core.Models;

namespace FPS.Core.Meta
{
    public enum ChallengeCadence
    {
        Daily = 0,
        WeeklyOperator = 1
    }

    public enum ChallengeMetricType
    {
        Eliminations = 0,
        Assists = 1,
        MatchesCompleted = 2,
        StoryMissionsCompleted = 3,
        TacticalAbilitiesUsed = 4,
        DamageMitigatedOrHealed = 5,
        MarkedOrHeadshotKills = 6
    }

    public sealed class ChallengeRecord
    {
        public string Id { get; }
        public string Title { get; }
        public ChallengeCadence Cadence { get; }
        public ChallengeMetricType Metric { get; }
        public string RequiredOperatorId { get; }
        public int TargetAmount { get; }
        public int CurrentAmount { get; private set; }
        public int XpReward { get; }
        public int ScrapReward { get; }
        public bool IsClaimed { get; private set; }
        public bool IsCompleted => CurrentAmount >= TargetAmount;

        public ChallengeRecord(
            string id,
            string title,
            ChallengeCadence cadence,
            ChallengeMetricType metric,
            int targetAmount,
            int xpReward,
            int scrapReward,
            string requiredOperatorId = "",
            int currentAmount = 0,
            bool isClaimed = false)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Cadence = cadence;
            Metric = metric;
            RequiredOperatorId = requiredOperatorId ?? string.Empty;
            TargetAmount = Math.Max(1, targetAmount);
            XpReward = Math.Max(0, xpReward);
            ScrapReward = Math.Max(0, scrapReward);
            CurrentAmount = Math.Max(0, Math.Min(TargetAmount, currentAmount));
            IsClaimed = isClaimed;
        }

        public bool AddProgress(int delta, string activeOperatorId = "")
        {
            if (delta <= 0 || IsCompleted) return false;
            if (!string.IsNullOrEmpty(RequiredOperatorId) &&
                !string.Equals(RequiredOperatorId, activeOperatorId, StringComparison.Ordinal))
            {
                return false;
            }

            CurrentAmount = Math.Min(TargetAmount, CurrentAmount + delta);
            return IsCompleted;
        }

        public bool TryClaim(out int xpAwarded, out int scrapAwarded)
        {
            if (!IsCompleted || IsClaimed)
            {
                xpAwarded = 0;
                scrapAwarded = 0;
                return false;
            }

            IsClaimed = true;
            xpAwarded = XpReward;
            scrapAwarded = ScrapReward;
            return true;
        }
    }

    /// <summary>
    /// Deterministic UTC day/week challenge generator and tracker for Daily Missions and Weekly Operator Challenges.
    /// </summary>
    public sealed class DailyWeeklyChallengeService
    {
        private readonly List<ChallengeRecord> _activeChallenges = new List<ChallengeRecord>();

        public int ActiveDayKey { get; private set; }
        public int ActiveWeekKey { get; private set; }
        public IReadOnlyList<ChallengeRecord> ActiveChallenges => _activeChallenges;

        public void EnsureRefreshedForUtc(DateTime utcNow)
        {
            int dayKey = (utcNow.Year * 1000) + utcNow.DayOfYear;
            int weekKey = (utcNow.Year * 100) + ((utcNow.DayOfYear - 1) / 7);

            bool refreshDaily = dayKey != ActiveDayKey;
            bool refreshWeekly = weekKey != ActiveWeekKey;
            if (!refreshDaily && !refreshWeekly && _activeChallenges.Count > 0)
            {
                return;
            }

            if (refreshDaily)
            {
                _activeChallenges.RemoveAll(c => c.Cadence == ChallengeCadence.Daily);
                ActiveDayKey = dayKey;
                AddDailySet(dayKey);
            }

            if (refreshWeekly)
            {
                _activeChallenges.RemoveAll(c => c.Cadence == ChallengeCadence.WeeklyOperator);
                ActiveWeekKey = weekKey;
                AddWeeklyOperatorSet(weekKey);
            }
        }

        public void RecordProgress(ChallengeMetricType metric, int delta, string activeOperatorId = "")
        {
            if (delta <= 0) return;
            for (int i = 0; i < _activeChallenges.Count; i++)
            {
                if (_activeChallenges[i].Metric == metric)
                {
                    _activeChallenges[i].AddProgress(delta, activeOperatorId);
                }
            }
        }

        public bool TryClaimChallenge(string challengeId, out int xpAwarded, out int scrapAwarded)
        {
            for (int i = 0; i < _activeChallenges.Count; i++)
            {
                if (string.Equals(_activeChallenges[i].Id, challengeId, StringComparison.Ordinal))
                {
                    return _activeChallenges[i].TryClaim(out xpAwarded, out scrapAwarded);
                }
            }

            xpAwarded = 0;
            scrapAwarded = 0;
            return false;
        }

        private void AddDailySet(int dayKey)
        {
            int rot = Math.Abs(dayKey) % 3;
            _activeChallenges.Add(new ChallengeRecord(
                $"daily_{dayKey}_elims",
                "Score 15 Eliminations in TDM or Story",
                ChallengeCadence.Daily,
                ChallengeMetricType.Eliminations,
                15, 150, 45));

            _activeChallenges.Add(new ChallengeRecord(
                $"daily_{dayKey}_teamplay",
                rot == 0 ? "Earn 6 Squad Assists" : "Activate Tactical Abilities 8 Times",
                ChallengeCadence.Daily,
                rot == 0 ? ChallengeMetricType.Assists : ChallengeMetricType.TacticalAbilitiesUsed,
                rot == 0 ? 6 : 8, 125, 40));

            _activeChallenges.Add(new ChallengeRecord(
                $"daily_{dayKey}_complete",
                rot == 2 ? "Complete 1 Story Mission" : "Complete 2 Matches",
                ChallengeCadence.Daily,
                rot == 2 ? ChallengeMetricType.StoryMissionsCompleted : ChallengeMetricType.MatchesCompleted,
                rot == 2 ? 1 : 2, 175, 55));
        }

        private void AddWeeklyOperatorSet(int weekKey)
        {
            string[] ops = { "op_vanguard", "op_phantom", "op_aegis", "op_pulse" };
            int idx = Math.Abs(weekKey) % ops.Length;

            _activeChallenges.Add(new ChallengeRecord(
                $"weekly_{weekKey}_vanguard",
                "Vanguard: Score 30 Eliminations",
                ChallengeCadence.WeeklyOperator,
                ChallengeMetricType.Eliminations,
                30, 350, 120,
                requiredOperatorId: ops[idx]));

            _activeChallenges.Add(new ChallengeRecord(
                $"weekly_{weekKey}_recon",
                "Phantom: Score 15 Marked or Headshot Kills",
                ChallengeCadence.WeeklyOperator,
                ChallengeMetricType.MarkedOrHeadshotKills,
                15, 350, 120,
                requiredOperatorId: "op_phantom"));

            _activeChallenges.Add(new ChallengeRecord(
                $"weekly_{weekKey}_support",
                "Aegis or Pulse: Mitigate or Heal 800 Damage",
                ChallengeCadence.WeeklyOperator,
                ChallengeMetricType.DamageMitigatedOrHealed,
                800, 400, 140,
                requiredOperatorId: (weekKey % 2 == 0) ? "op_aegis" : "op_pulse"));
        }
    }

    public enum CosmeticBannerSource
    {
        Starter = 0,
        StoryStandard = 1,
        StoryHardMode = 2,
        OperatorMastery = 3
    }

    public sealed class CosmeticBannerDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public CosmeticBannerSource Source { get; }
        public string AccentColorHex { get; }

        public CosmeticBannerDefinition(string id, string displayName, CosmeticBannerSource source, string accentColorHex)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            Source = source;
            AccentColorHex = accentColorHex ?? "#FFFFFF";
        }
    }

    /// <summary>
    /// Strictly cosmetic operator banners and story emblems (zero gameplay stat modifications).
    /// </summary>
    public static class CosmeticBannerCatalog
    {
        private static readonly CosmeticBannerDefinition[] AllBanners =
        {
            new CosmeticBannerDefinition("banner_starter_vanguard", "Vanguard Recruit", CosmeticBannerSource.Starter, "#2D9CDB"),
            new CosmeticBannerDefinition("banner_story_01_breach", "Foundry Escort", CosmeticBannerSource.StoryStandard, "#2D9CDB"),
            new CosmeticBannerDefinition("banner_story_01_hard", "Breach Drill Veteran", CosmeticBannerSource.StoryHardMode, "#F59E0B"),
            new CosmeticBannerDefinition("banner_story_02_blackout", "Ghost Protocol", CosmeticBannerSource.StoryStandard, "#8B5CF6"),
            new CosmeticBannerDefinition("banner_story_02_hard", "Zero-Alarm Phantom", CosmeticBannerSource.StoryHardMode, "#C084FC"),
            new CosmeticBannerDefinition("banner_story_03_bastion", "Substation Anchor", CosmeticBannerSource.StoryStandard, "#F59E0B"),
            new CosmeticBannerDefinition("banner_story_03_hard", "Unbroken Bastion", CosmeticBannerSource.StoryHardMode, "#FBBF24"),
            new CosmeticBannerDefinition("banner_story_04_triage", "Bio-Trace Medic", CosmeticBannerSource.StoryStandard, "#10B981"),
            new CosmeticBannerDefinition("banner_story_04_hard", "Elite Tracker", CosmeticBannerSource.StoryHardMode, "#34D399"),
            new CosmeticBannerDefinition("banner_story_05_vanguard", "Citadel Breaker", CosmeticBannerSource.StoryStandard, "#EAB308"),
            new CosmeticBannerDefinition("banner_story_05_hard", "Apex Vanguard", CosmeticBannerSource.StoryHardMode, "#EF4444"),
            new CosmeticBannerDefinition("banner_mastery_op_vanguard", "Vanguard Ace Frame", CosmeticBannerSource.OperatorMastery, "#38BDF8"),
            new CosmeticBannerDefinition("banner_mastery_op_phantom", "Phantom Shade Frame", CosmeticBannerSource.OperatorMastery, "#A78BFA"),
            new CosmeticBannerDefinition("banner_mastery_op_aegis", "Aegis Iron Frame", CosmeticBannerSource.OperatorMastery, "#F59E0B"),
            new CosmeticBannerDefinition("banner_mastery_op_pulse", "Pulse Halo Frame", CosmeticBannerSource.OperatorMastery, "#10B981")
        };

        public static IReadOnlyList<CosmeticBannerDefinition> GetAll() => AllBanners;

        public static bool Contains(string bannerId)
        {
            if (string.IsNullOrEmpty(bannerId)) return false;
            for (int i = 0; i < AllBanners.Length; i++)
            {
                if (string.Equals(AllBanners[i].Id, bannerId, StringComparison.Ordinal)) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Per-operator mastery track (Tiers 1-5) unlocking purely cosmetic titles and operator banners.
    /// </summary>
    public static class OperatorMasteryTrack
    {
        private static readonly int[] TierThresholds = { 0, 250, 750, 1500, 3000, 5000 };

        public static int GetMasteryTier(int operatorXp)
        {
            int xp = Math.Max(0, operatorXp);
            int tier = 0;
            for (int i = 1; i < TierThresholds.Length; i++)
            {
                if (xp >= TierThresholds[i]) tier = i;
            }
            return tier;
        }

        public static string GetCosmeticUnlockAtTier(string operatorId, int tier)
        {
            if (tier >= 3 && !string.IsNullOrEmpty(operatorId))
            {
                return $"banner_mastery_{operatorId}";
            }

            return string.Empty;
        }
    }

    public readonly struct StreakAndFirstWinBonus
    {
        public bool GrantedFirstWinOfDay { get; }
        public int CurrentMissionStreak { get; }
        public int BonusXp { get; }
        public int BonusScrap { get; }

        public StreakAndFirstWinBonus(bool grantedFirstWinOfDay, int currentMissionStreak, int bonusXp, int bonusScrap)
        {
            GrantedFirstWinOfDay = grantedFirstWinOfDay;
            CurrentMissionStreak = currentMissionStreak;
            BonusXp = bonusXp;
            BonusScrap = bonusScrap;
        }
    }

    /// <summary>
    /// Deterministic daily first-win bonus and capped mission/match completion streak tracker.
    /// </summary>
    public static class FirstWinAndStreakCalculator
    {
        public const int FirstWinBonusXp = 150;
        public const int FirstWinBonusScrap = 50;
        public const int MaxCountedStreak = 5;
        public const int ScrapPerStreakStep = 10;
        public const int XpPerStreakStep = 25;

        public static StreakAndFirstWinBonus EvaluateAndApply(
            PlayerProfileRecord profile,
            bool wonOrCompleted,
            DateTime utcNow)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));

            int todayKey = (utcNow.Year * 1000) + utcNow.DayOfYear;
            bool grantedFirstWin = false;
            int bonusXp = 0;
            int bonusScrap = 0;

            if (wonOrCompleted)
            {
                profile.CurrentMissionStreak = Math.Min(99, profile.CurrentMissionStreak + 1);
                if (profile.CurrentMissionStreak > profile.BestMissionStreak)
                {
                    profile.BestMissionStreak = profile.CurrentMissionStreak;
                }

                if (profile.LastFirstWinDayKey != todayKey)
                {
                    profile.LastFirstWinDayKey = todayKey;
                    grantedFirstWin = true;
                    bonusXp += FirstWinBonusXp;
                    bonusScrap += FirstWinBonusScrap;
                }

                int effectiveStreakSteps = Math.Min(MaxCountedStreak, Math.Max(0, profile.CurrentMissionStreak - 1));
                bonusXp += effectiveStreakSteps * XpPerStreakStep;
                bonusScrap += effectiveStreakSteps * ScrapPerStreakStep;
            }
            else
            {
                profile.CurrentMissionStreak = 0;
            }

            return new StreakAndFirstWinBonus(grantedFirstWin, profile.CurrentMissionStreak, bonusXp, bonusScrap);
        }
    }

    /// <summary>
    /// Versioned, cloud-sync-ready player profile record persisted via ISaveService.
    /// </summary>
    public sealed class PlayerProfileRecord
    {
        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public string PlayerId { get; set; } = "local_player";
        public long LastUpdatedUtcTicks { get; set; }
        public int AccountXp { get; set; }
        public int ScrapBalance { get; set; }
        public string EquippedOperatorId { get; set; } = "op_vanguard";
        public string EquippedBannerId { get; set; } = "banner_starter_vanguard";
        public string EquippedPrimaryWeaponId { get; set; } = "wpn_ar9_pulse";
        public string EquippedSidearmWeaponId { get; set; } = "wpn_magnum_sidearm";
        public string EquippedMeleeId { get; set; } = "mel_arc_tomahawk";
        public string EquippedGrenadeId { get; set; } = "gren_splitcore_bloom";
        public string EquippedTacticalId { get; set; } = "tac_viper_lattice";
        public int LastFirstWinDayKey { get; set; }
        public int CurrentMissionStreak { get; set; }
        public int BestMissionStreak { get; set; }

        public HashSet<string> CompletedStoryMissions { get; } = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> UnlockedHardModeMissions { get; } = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> CompletedHardModeMissions { get; } = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> UnlockedCosmeticBanners { get; } = new HashSet<string>(StringComparer.Ordinal)
        {
            "banner_starter_vanguard"
        };
        public Dictionary<string, int> OperatorMasteryXp { get; } = new Dictionary<string, int>(StringComparer.Ordinal);
        public Dictionary<string, int> WeaponXp { get; } = new Dictionary<string, int>(StringComparer.Ordinal);
        public Dictionary<string, Dictionary<ModSlotType, string>> EquippedWeaponMods { get; } =
            new Dictionary<string, Dictionary<ModSlotType, string>>(StringComparer.Ordinal);
        public List<float> HiddenDifficultyHistory { get; } = new List<float>();

        public int GetWeaponXp(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId)) return 0;
            return WeaponXp.TryGetValue(weaponId, out int xp) ? Math.Max(0, xp) : 0;
        }

        public void AddWeaponXp(string weaponId, int deltaXp)
        {
            if (string.IsNullOrEmpty(weaponId) || deltaXp <= 0) return;
            WeaponXp.TryGetValue(weaponId, out int current);
            WeaponXp[weaponId] = Math.Max(0, current) + deltaXp;
        }

        public string GetEquippedMod(string weaponId, ModSlotType slot)
        {
            if (string.IsNullOrEmpty(weaponId)) return string.Empty;
            if (!EquippedWeaponMods.TryGetValue(weaponId, out Dictionary<ModSlotType, string> slots))
            {
                return string.Empty;
            }

            return slots.TryGetValue(slot, out string modId) ? modId : string.Empty;
        }

        public void SetEquippedMod(string weaponId, ModSlotType slot, string modId)
        {
            if (string.IsNullOrEmpty(weaponId)) return;
            if (!EquippedWeaponMods.TryGetValue(weaponId, out Dictionary<ModSlotType, string> slots))
            {
                if (string.IsNullOrEmpty(modId)) return;
                slots = new Dictionary<ModSlotType, string>();
                EquippedWeaponMods[weaponId] = slots;
            }

            if (string.IsNullOrEmpty(modId))
            {
                slots.Remove(slot);
            }
            else
            {
                slots[slot] = modId;
            }
        }

        public IReadOnlyList<WeaponAttachmentMod> ResolveEquippedMods(
            string weaponId,
            DefaultCatalogRegistry catalog,
            bool requireUnlocked = true)
        {
            var resolved = new List<WeaponAttachmentMod>(4);
            if (string.IsNullOrEmpty(weaponId) || catalog == null)
            {
                return resolved;
            }

            if (!EquippedWeaponMods.TryGetValue(weaponId, out Dictionary<ModSlotType, string> slots))
            {
                return resolved;
            }

            int weaponXp = GetWeaponXp(weaponId);
            foreach (KeyValuePair<ModSlotType, string> kv in slots)
            {
                if (string.IsNullOrEmpty(kv.Value)) continue;
                if (!catalog.TryGetMod(kv.Value, out WeaponAttachmentMod mod)) continue;
                if (mod.Slot != kv.Key) continue;
                if (!string.IsNullOrEmpty(mod.WeaponId) &&
                    !string.Equals(mod.WeaponId, weaponId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (requireUnlocked && !WeaponProgressionTrack.IsModUnlocked(mod.Id, weaponXp))
                {
                    continue;
                }

                resolved.Add(mod);
            }

            return resolved;
        }

        public bool IsHardModeUnlocked(string missionId)
        {
            return !string.IsNullOrEmpty(missionId) && UnlockedHardModeMissions.Contains(missionId);
        }

        public void RecordStoryCompletion(string missionId, bool wasHardMode, string unlockedBannerId)
        {
            if (string.IsNullOrEmpty(missionId)) return;

            CompletedStoryMissions.Add(missionId);
            UnlockedHardModeMissions.Add(missionId);

            if (wasHardMode)
            {
                CompletedHardModeMissions.Add(missionId);
            }

            if (!string.IsNullOrEmpty(unlockedBannerId))
            {
                UnlockedCosmeticBanners.Add(unlockedBannerId);
            }
        }

        public void AddOperatorMasteryXp(string operatorId, int deltaXp)
        {
            if (string.IsNullOrEmpty(operatorId) || deltaXp <= 0) return;
            OperatorMasteryXp.TryGetValue(operatorId, out int current);
            int next = current + deltaXp;
            OperatorMasteryXp[operatorId] = next;

            string unlockBanner = OperatorMasteryTrack.GetCosmeticUnlockAtTier(operatorId, OperatorMasteryTrack.GetMasteryTier(next));
            if (!string.IsNullOrEmpty(unlockBanner))
            {
                UnlockedCosmeticBanners.Add(unlockBanner);
            }
        }
    }

    /// <summary>
    /// Zero-dependency IL2CPP-safe JSON serializer and conflict-safe cloud merge helper for <see cref="PlayerProfileRecord"/>.
    /// </summary>
    public static class PlayerProfileSerializer
    {
        public static string ToJson(PlayerProfileRecord profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));

            var sb = new StringBuilder(512);
            sb.Append('{');
            sb.Append("\"schemaVersion\":").Append(profile.SchemaVersion).Append(',');
            sb.Append("\"playerId\":").Append(Escape(profile.PlayerId)).Append(',');
            sb.Append("\"lastUpdatedUtcTicks\":").Append(profile.LastUpdatedUtcTicks.ToString(CultureInfo.InvariantCulture)).Append(',');
            sb.Append("\"accountXp\":").Append(profile.AccountXp).Append(',');
            sb.Append("\"scrapBalance\":").Append(profile.ScrapBalance).Append(',');
            sb.Append("\"equippedOperatorId\":").Append(Escape(profile.EquippedOperatorId)).Append(',');
            sb.Append("\"equippedBannerId\":").Append(Escape(profile.EquippedBannerId)).Append(',');
            sb.Append("\"equippedPrimaryWeaponId\":").Append(Escape(profile.EquippedPrimaryWeaponId)).Append(',');
            sb.Append("\"equippedSidearmWeaponId\":").Append(Escape(profile.EquippedSidearmWeaponId)).Append(',');
            sb.Append("\"equippedMeleeId\":").Append(Escape(profile.EquippedMeleeId)).Append(',');
            sb.Append("\"equippedGrenadeId\":").Append(Escape(profile.EquippedGrenadeId)).Append(',');
            sb.Append("\"equippedTacticalId\":").Append(Escape(profile.EquippedTacticalId)).Append(',');
            sb.Append("\"lastFirstWinDayKey\":").Append(profile.LastFirstWinDayKey).Append(',');
            sb.Append("\"currentMissionStreak\":").Append(profile.CurrentMissionStreak).Append(',');
            sb.Append("\"bestMissionStreak\":").Append(profile.BestMissionStreak).Append(',');

            sb.Append("\"completedStoryMissions\":"); AppendStringSet(sb, profile.CompletedStoryMissions); sb.Append(',');
            sb.Append("\"unlockedHardModeMissions\":"); AppendStringSet(sb, profile.UnlockedHardModeMissions); sb.Append(',');
            sb.Append("\"completedHardModeMissions\":"); AppendStringSet(sb, profile.CompletedHardModeMissions); sb.Append(',');
            sb.Append("\"unlockedCosmeticBanners\":"); AppendStringSet(sb, profile.UnlockedCosmeticBanners); sb.Append(',');

            sb.Append("\"operatorMasteryXp\":{");
            bool first = true;
            foreach (KeyValuePair<string, int> kv in profile.OperatorMasteryXp)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append(Escape(kv.Key)).Append(':').Append(kv.Value);
            }
            sb.Append("},");

            sb.Append("\"weaponXp\":{");
            bool firstWeaponXp = true;
            foreach (KeyValuePair<string, int> kv in profile.WeaponXp)
            {
                if (!firstWeaponXp) sb.Append(',');
                firstWeaponXp = false;
                sb.Append(Escape(kv.Key)).Append(':').Append(kv.Value);
            }
            sb.Append("},");

            sb.Append("\"equippedWeaponMods\":{");
            bool firstWeaponMods = true;
            foreach (KeyValuePair<string, Dictionary<ModSlotType, string>> weaponKv in profile.EquippedWeaponMods)
            {
                if (weaponKv.Value == null || weaponKv.Value.Count == 0) continue;
                if (!firstWeaponMods) sb.Append(',');
                firstWeaponMods = false;
                sb.Append(Escape(weaponKv.Key)).Append(":{");
                bool firstSlot = true;
                foreach (KeyValuePair<ModSlotType, string> slotKv in weaponKv.Value)
                {
                    if (string.IsNullOrEmpty(slotKv.Value)) continue;
                    if (!firstSlot) sb.Append(',');
                    firstSlot = false;
                    sb.Append(Escape(slotKv.Key.ToString())).Append(':').Append(Escape(slotKv.Value));
                }
                sb.Append('}');
            }
            sb.Append("},");

            sb.Append("\"hiddenDifficultyHistory\":[");
            for (int i = 0; i < profile.HiddenDifficultyHistory.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(profile.HiddenDifficultyHistory[i].ToString("0.###", CultureInfo.InvariantCulture));
            }
            sb.Append("]}");
            return sb.ToString();
        }

        public static PlayerProfileRecord FromJson(string json)
        {
            Dictionary<string, object> obj = SimpleJsonParser.ParseObject(json);
            var record = new PlayerProfileRecord
            {
                SchemaVersion = ReadInt(obj, "schemaVersion", PlayerProfileRecord.CurrentSchemaVersion),
                PlayerId = ReadString(obj, "playerId", "local_player"),
                LastUpdatedUtcTicks = ReadLong(obj, "lastUpdatedUtcTicks", 0L),
                AccountXp = ReadInt(obj, "accountXp", 0),
                ScrapBalance = ReadInt(obj, "scrapBalance", 0),
                EquippedOperatorId = ReadString(obj, "equippedOperatorId", "op_vanguard"),
                EquippedBannerId = ReadString(obj, "equippedBannerId", "banner_starter_vanguard"),
                EquippedPrimaryWeaponId = ReadString(obj, "equippedPrimaryWeaponId", "wpn_ar9_pulse"),
                EquippedSidearmWeaponId = ReadString(obj, "equippedSidearmWeaponId", "wpn_magnum_sidearm"),
                EquippedMeleeId = ReadString(obj, "equippedMeleeId", "mel_arc_tomahawk"),
                EquippedGrenadeId = ReadString(obj, "equippedGrenadeId", "gren_splitcore_bloom"),
                EquippedTacticalId = ReadString(obj, "equippedTacticalId", "tac_viper_lattice"),
                LastFirstWinDayKey = ReadInt(obj, "lastFirstWinDayKey", 0),
                CurrentMissionStreak = ReadInt(obj, "currentMissionStreak", 0),
                BestMissionStreak = ReadInt(obj, "bestMissionStreak", 0)
            };

            ReadStringSet(obj, "completedStoryMissions", record.CompletedStoryMissions);
            ReadStringSet(obj, "unlockedHardModeMissions", record.UnlockedHardModeMissions);
            ReadStringSet(obj, "completedHardModeMissions", record.CompletedHardModeMissions);
            ReadStringSet(obj, "unlockedCosmeticBanners", record.UnlockedCosmeticBanners);

            if (obj.TryGetValue("operatorMasteryXp", out object rawMap) && rawMap is Dictionary<string, object> map)
            {
                foreach (KeyValuePair<string, object> kv in map)
                {
                    if (kv.Value is double d)
                    {
                        record.OperatorMasteryXp[kv.Key] = (int)Math.Round(d);
                    }
                }
            }

            if (obj.TryGetValue("weaponXp", out object rawWeaponXp) && rawWeaponXp is Dictionary<string, object> weaponXpMap)
            {
                foreach (KeyValuePair<string, object> kv in weaponXpMap)
                {
                    if (kv.Value is double d)
                    {
                        record.WeaponXp[kv.Key] = Math.Max(0, (int)Math.Round(d));
                    }
                }
            }

            if (obj.TryGetValue("equippedWeaponMods", out object rawWeaponMods) && rawWeaponMods is Dictionary<string, object> weaponModsMap)
            {
                foreach (KeyValuePair<string, object> weaponKv in weaponModsMap)
                {
                    if (weaponKv.Value is Dictionary<string, object> slotMap)
                    {
                        foreach (KeyValuePair<string, object> slotKv in slotMap)
                        {
                            if (Enum.TryParse(slotKv.Key, true, out ModSlotType slotType) &&
                                slotKv.Value is string modId &&
                                !string.IsNullOrEmpty(modId))
                            {
                                record.SetEquippedMod(weaponKv.Key, slotType, modId);
                            }
                        }
                    }
                }
            }

            if (obj.TryGetValue("hiddenDifficultyHistory", out object rawHist) && rawHist is List<object> hist)
            {
                for (int i = 0; i < hist.Count; i++)
                {
                    if (hist[i] is double d) record.HiddenDifficultyHistory.Add((float)d);
                }
            }

            return record;
        }

        /// <summary>
        /// Deterministic monotonic merge for offline-to-cloud reconciliation: never loses completed missions,
        /// unlocked banners, hard-mode unlocks, or higher mastery/XP progress.
        /// </summary>
        public static PlayerProfileRecord MergeCloudAndLocal(PlayerProfileRecord local, PlayerProfileRecord remote)
        {
            if (local == null) return remote ?? new PlayerProfileRecord();
            if (remote == null) return local;

            PlayerProfileRecord newer = local.LastUpdatedUtcTicks >= remote.LastUpdatedUtcTicks ? local : remote;
            var merged = new PlayerProfileRecord
            {
                SchemaVersion = Math.Max(local.SchemaVersion, remote.SchemaVersion),
                PlayerId = string.IsNullOrEmpty(newer.PlayerId) ? "local_player" : newer.PlayerId,
                LastUpdatedUtcTicks = Math.Max(local.LastUpdatedUtcTicks, remote.LastUpdatedUtcTicks),
                AccountXp = Math.Max(local.AccountXp, remote.AccountXp),
                ScrapBalance = Math.Max(local.ScrapBalance, remote.ScrapBalance),
                EquippedOperatorId = newer.EquippedOperatorId,
                EquippedBannerId = newer.EquippedBannerId,
                EquippedPrimaryWeaponId = string.IsNullOrEmpty(newer.EquippedPrimaryWeaponId) ? "wpn_ar9_pulse" : newer.EquippedPrimaryWeaponId,
                EquippedSidearmWeaponId = string.IsNullOrEmpty(newer.EquippedSidearmWeaponId) ? "wpn_magnum_sidearm" : newer.EquippedSidearmWeaponId,
                EquippedMeleeId = string.IsNullOrEmpty(newer.EquippedMeleeId) ? "mel_arc_tomahawk" : newer.EquippedMeleeId,
                EquippedGrenadeId = string.IsNullOrEmpty(newer.EquippedGrenadeId) ? "gren_splitcore_bloom" : newer.EquippedGrenadeId,
                EquippedTacticalId = string.IsNullOrEmpty(newer.EquippedTacticalId) ? "tac_viper_lattice" : newer.EquippedTacticalId,
                LastFirstWinDayKey = Math.Max(local.LastFirstWinDayKey, remote.LastFirstWinDayKey),
                CurrentMissionStreak = newer.CurrentMissionStreak,
                BestMissionStreak = Math.Max(local.BestMissionStreak, remote.BestMissionStreak)
            };

            UnionInto(merged.CompletedStoryMissions, local.CompletedStoryMissions, remote.CompletedStoryMissions);
            UnionInto(merged.UnlockedHardModeMissions, local.UnlockedHardModeMissions, remote.UnlockedHardModeMissions);
            UnionInto(merged.CompletedHardModeMissions, local.CompletedHardModeMissions, remote.CompletedHardModeMissions);
            UnionInto(merged.UnlockedCosmeticBanners, local.UnlockedCosmeticBanners, remote.UnlockedCosmeticBanners);

            foreach (KeyValuePair<string, int> kv in local.OperatorMasteryXp)
            {
                merged.OperatorMasteryXp[kv.Key] = kv.Value;
            }

            foreach (KeyValuePair<string, int> kv in remote.OperatorMasteryXp)
            {
                merged.OperatorMasteryXp.TryGetValue(kv.Key, out int existing);
                merged.OperatorMasteryXp[kv.Key] = Math.Max(existing, kv.Value);
            }

            foreach (KeyValuePair<string, int> kv in local.WeaponXp)
            {
                merged.WeaponXp[kv.Key] = Math.Max(0, kv.Value);
            }

            foreach (KeyValuePair<string, int> kv in remote.WeaponXp)
            {
                merged.WeaponXp.TryGetValue(kv.Key, out int existing);
                merged.WeaponXp[kv.Key] = Math.Max(existing, Math.Max(0, kv.Value));
            }

            PlayerProfileRecord older = ReferenceEquals(newer, local) ? remote : local;
            CopyEquippedModsInto(older, merged);
            CopyEquippedModsInto(newer, merged);

            merged.HiddenDifficultyHistory.AddRange(newer.HiddenDifficultyHistory);
            return merged;
        }

        private static void CopyEquippedModsInto(PlayerProfileRecord source, PlayerProfileRecord dest)
        {
            foreach (KeyValuePair<string, Dictionary<ModSlotType, string>> weaponKv in source.EquippedWeaponMods)
            {
                if (weaponKv.Value == null) continue;
                foreach (KeyValuePair<ModSlotType, string> slotKv in weaponKv.Value)
                {
                    if (!string.IsNullOrEmpty(slotKv.Value))
                    {
                        dest.SetEquippedMod(weaponKv.Key, slotKv.Key, slotKv.Value);
                    }
                }
            }
        }

        private static void UnionInto(HashSet<string> target, HashSet<string> a, HashSet<string> b)
        {
            foreach (string s in a) target.Add(s);
            foreach (string s in b) target.Add(s);
        }

        private static void AppendStringSet(StringBuilder sb, HashSet<string> set)
        {
            sb.Append('[');
            bool first = true;
            foreach (string s in set)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append(Escape(s));
            }
            sb.Append(']');
        }

        private static void ReadStringSet(Dictionary<string, object> obj, string key, HashSet<string> dest)
        {
            if (obj.TryGetValue(key, out object raw) && raw is List<object> list)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] is string s && !string.IsNullOrEmpty(s)) dest.Add(s);
                }
            }
        }

        private static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "\"\"";
            return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        private static string ReadString(Dictionary<string, object> obj, string key, string def)
            => obj.TryGetValue(key, out object v) && v is string s ? s : def;

        private static int ReadInt(Dictionary<string, object> obj, string key, int def)
            => obj.TryGetValue(key, out object v) && v is double d ? (int)Math.Round(d) : def;

        private static long ReadLong(Dictionary<string, object> obj, string key, long def)
            => obj.TryGetValue(key, out object v) && v is double d ? (long)Math.Round(d) : def;
    }
}
