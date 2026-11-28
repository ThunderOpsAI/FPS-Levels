using System;
using System.Collections.Generic;

namespace FPS.Online.Meta
{
    public enum WeaponMasteryTier
    {
        None = 0,
        CarbonMatte = 1,
        CobaltCircuit = 2,
        GodfallGold = 3
    }

    public sealed class MatchPayoutSummary
    {
        public string MatchId { get; }
        public int XpEarned { get; }
        public int BaseScrapEarned { get; }
        public int PreviousLevel { get; }
        public int NewLevel { get; }
        public IReadOnlyList<string> NewlyUnlockedOperators { get; }

        public MatchPayoutSummary(
            string matchId,
            int xpEarned,
            int baseScrapEarned,
            int previousLevel,
            int newLevel,
            IReadOnlyList<string> newlyUnlockedOperators)
        {
            MatchId = matchId;
            XpEarned = xpEarned;
            BaseScrapEarned = baseScrapEarned;
            PreviousLevel = previousLevel;
            NewLevel = newLevel;
            NewlyUnlockedOperators = newlyUnlockedOperators;
        }
    }

    /// <summary>
    /// Pure C# meta progression ledger: Account Match XP (Lvl 1-20), Operator unlock gates,
    /// Scrap wallet & mod unlock ledger, Weapon Mastery skins (25/75/200), and ethical monetization entitlements.
    /// </summary>
    public sealed class PlayerProgressionService
    {
        public const int MinLevel = 1;
        public const int MaxLevel = 20;

        public const string OperatorVanguard = "op_vanguard";
        public const string OperatorPulse = "op_pulse";
        public const string OperatorPhantom = "op_phantom";
        public const string OperatorAegis = "op_aegis";
        public const string OperatorMercenary = "op_mercenary";
        public const string OperatorMarksman = "op_marksman";
        public const string OperatorBreacher = "op_breacher";
        public const string OperatorInfiltrator = "op_infiltrator";
        public const string OperatorArctic = "op_arctic";
        public const string OperatorCommander = "op_commander";

        public const string ProductRemoveAds = "iap_remove_ads";
        public const string ProductVanguardCosmeticPack = "iap_vanguard_cosmetic_pack";

        public const int MasteryKillsCarbonMatte = 25;
        public const int MasteryKillsCobaltCircuit = 75;
        public const int MasteryKillsGodfallGold = 200;

        public const int XpPerKill = 100;
        public const int XpPerAssist = 50;
        public const int XpBonusHeadshotOrSignature = 25;
        public const int ScrapPerKill = 15;
        public const int ScrapPerAssist = 8;

        private static readonly IReadOnlyDictionary<string, int> OperatorUnlockLevels =
            new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { OperatorVanguard, 1 },
                { OperatorPulse, 1 },
                { OperatorPhantom, 3 },
                { OperatorAegis, 5 },
                { OperatorMercenary, 6 },
                { OperatorMarksman, 7 },
                { OperatorBreacher, 9 },
                { OperatorInfiltrator, 11 },
                { OperatorArctic, 13 },
                { OperatorCommander, 15 }
            };

        private readonly HashSet<string> _unlockedMods = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _weaponKills = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly HashSet<string> _ownedProducts = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _claimedDoubleScrapMatchIds = new HashSet<string>(StringComparer.Ordinal);

        private string _pendingDoubleScrapMatchId;
        private int _pendingDoubleScrapAmount;

        public int AccountXp { get; private set; }
        public int AccountLevel { get; private set; } = MinLevel;
        public int ScrapBalance { get; private set; }

        public bool HasRemoveAds => _ownedProducts.Contains(ProductRemoveAds);
        public bool HasVanguardCosmeticPack => _ownedProducts.Contains(ProductVanguardCosmeticPack);
        public string PendingDoubleScrapMatchId => _pendingDoubleScrapMatchId;
        public int PendingDoubleScrapAmount => _pendingDoubleScrapAmount;

        public event Action<int, int> OnLevelChanged;
        public event Action<string> OnOperatorUnlocked;
        public event Action<string, string> OnModUnlocked;
        public event Action<string, WeaponMasteryTier> OnWeaponMasteryUnlocked;

        public PlayerProgressionService(int initialScrap = 0, int initialXp = 0)
        {
            if (initialScrap < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialScrap));
            }

            if (initialXp < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialXp));
            }

            ScrapBalance = initialScrap;
            AccountXp = initialXp;
            AccountLevel = ComputeLevelFromXp(AccountXp);
        }

        /// <summary>
        /// Cumulative Match XP required to reach a given account level (1..20).
        /// </summary>
        public static int GetCumulativeXpForLevel(int level)
        {
            if (level <= MinLevel)
            {
                return 0;
            }

            int clamped = Math.Min(level, MaxLevel);
            // Smooth linear-step curve: Lvl 2 = 300, Lvl 3 = 750, Lvl 4 = 1350, Lvl 5 = 2100...
            int steps = clamped - 1;
            return 150 * steps * (steps + 1);
        }

        public static int ComputeLevelFromXp(int totalXp)
        {
            int level = MinLevel;
            for (int candidate = MinLevel + 1; candidate <= MaxLevel; candidate++)
            {
                if (totalXp >= GetCumulativeXpForLevel(candidate))
                {
                    level = candidate;
                }
                else
                {
                    break;
                }
            }

            return level;
        }

        public static int GetOperatorUnlockLevel(string operatorId)
        {
            if (string.IsNullOrWhiteSpace(operatorId))
            {
                return int.MaxValue;
            }

            return OperatorUnlockLevels.TryGetValue(operatorId, out int requiredLevel)
                ? requiredLevel
                : int.MaxValue;
        }

        public bool IsOperatorUnlocked(string operatorId)
        {
            return AccountLevel >= GetOperatorUnlockLevel(operatorId);
        }

        public IReadOnlyList<string> GetUnlockedOperators()
        {
            var unlocked = new List<string>();
            foreach (KeyValuePair<string, int> kvp in OperatorUnlockLevels)
            {
                if (AccountLevel >= kvp.Value)
                {
                    unlocked.Add(kvp.Key);
                }
            }

            unlocked.Sort(StringComparer.Ordinal);
            return unlocked;
        }

        public IReadOnlyList<string> AddMatchXp(int xpAmount)
        {
            if (xpAmount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(xpAmount), "XP amount cannot be negative.");
            }

            int previousLevel = AccountLevel;
            AccountXp += xpAmount;
            int newLevel = ComputeLevelFromXp(AccountXp);
            AccountLevel = newLevel;

            var newlyUnlockedOperators = new List<string>();
            if (newLevel > previousLevel)
            {
                foreach (KeyValuePair<string, int> kvp in OperatorUnlockLevels)
                {
                    if (kvp.Value > previousLevel && kvp.Value <= newLevel)
                    {
                        newlyUnlockedOperators.Add(kvp.Key);
                        OnOperatorUnlocked?.Invoke(kvp.Key);
                    }
                }

                newlyUnlockedOperators.Sort(StringComparer.Ordinal);
                OnLevelChanged?.Invoke(previousLevel, newLevel);
            }

            return newlyUnlockedOperators;
        }

        public void AddScrap(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Scrap amount cannot be negative.");
            }

            ScrapBalance += amount;
        }

        public bool TryUnlockMod(string weaponId, string modId, int scrapCost)
        {
            if (string.IsNullOrWhiteSpace(weaponId) || string.IsNullOrWhiteSpace(modId))
            {
                throw new ArgumentException("Weapon ID and Mod ID must be non-empty.");
            }

            if (scrapCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(scrapCost), "Mod cost cannot be negative.");
            }

            string key = BuildModKey(weaponId, modId);
            if (_unlockedMods.Contains(key))
            {
                return false;
            }

            if (ScrapBalance < scrapCost)
            {
                return false;
            }

            ScrapBalance -= scrapCost;
            _unlockedMods.Add(key);
            OnModUnlocked?.Invoke(weaponId, modId);
            return true;
        }

        public bool IsModUnlocked(string weaponId, string modId)
        {
            if (string.IsNullOrWhiteSpace(weaponId) || string.IsNullOrWhiteSpace(modId))
            {
                return false;
            }

            return _unlockedMods.Contains(BuildModKey(weaponId, modId));
        }

        public IReadOnlyList<WeaponMasteryTier> RecordWeaponKills(string weaponId, int kills)
        {
            if (string.IsNullOrWhiteSpace(weaponId))
            {
                throw new ArgumentException("Weapon ID cannot be empty.", nameof(weaponId));
            }

            if (kills < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(kills), "Kills cannot be negative.");
            }

            int previousKills = GetWeaponKills(weaponId);
            WeaponMasteryTier previousTier = GetMasteryTierForKills(previousKills);

            int updatedKills = previousKills + kills;
            _weaponKills[weaponId] = updatedKills;
            WeaponMasteryTier newTier = GetMasteryTierForKills(updatedKills);

            var unlockedTiers = new List<WeaponMasteryTier>();
            if (newTier > previousTier)
            {
                for (int t = (int)previousTier + 1; t <= (int)newTier; t++)
                {
                    var tier = (WeaponMasteryTier)t;
                    unlockedTiers.Add(tier);
                    OnWeaponMasteryUnlocked?.Invoke(weaponId, tier);
                }
            }

            return unlockedTiers;
        }

        public int GetWeaponKills(string weaponId)
        {
            if (string.IsNullOrWhiteSpace(weaponId))
            {
                return 0;
            }

            return _weaponKills.TryGetValue(weaponId, out int count) ? count : 0;
        }

        public WeaponMasteryTier GetWeaponMasteryTier(string weaponId)
        {
            return GetMasteryTierForKills(GetWeaponKills(weaponId));
        }

        public static WeaponMasteryTier GetMasteryTierForKills(int kills)
        {
            if (kills >= MasteryKillsGodfallGold)
            {
                return WeaponMasteryTier.GodfallGold;
            }

            if (kills >= MasteryKillsCobaltCircuit)
            {
                return WeaponMasteryTier.CobaltCircuit;
            }

            if (kills >= MasteryKillsCarbonMatte)
            {
                return WeaponMasteryTier.CarbonMatte;
            }

            return WeaponMasteryTier.None;
        }

        public void GrantPurchaseEntitlement(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId))
            {
                throw new ArgumentException("Product ID cannot be empty.", nameof(productId));
            }

            _ownedProducts.Add(productId);
        }

        public void RestoreEntitlements(IEnumerable<string> ownedProductIds)
        {
            if (ownedProductIds == null)
            {
                return;
            }

            foreach (string productId in ownedProductIds)
            {
                if (!string.IsNullOrWhiteSpace(productId))
                {
                    _ownedProducts.Add(productId);
                }
            }
        }

        public bool IsProductOwned(string productId)
        {
            return !string.IsNullOrWhiteSpace(productId) && _ownedProducts.Contains(productId);
        }

        public MatchPayoutSummary ApplyMatchPayout(
            string matchId,
            int kills,
            int assists,
            int bonusHeadshotOrSignatureKills,
            int participationScrap = 20)
        {
            if (string.IsNullOrWhiteSpace(matchId))
            {
                throw new ArgumentException("Match ID cannot be empty.", nameof(matchId));
            }

            if (kills < 0 || assists < 0 || bonusHeadshotOrSignatureKills < 0 || participationScrap < 0)
            {
                throw new ArgumentOutOfRangeException("Payout counters cannot be negative.");
            }

            int previousLevel = AccountLevel;
            int xpEarned = (kills * XpPerKill) +
                           (assists * XpPerAssist) +
                           (bonusHeadshotOrSignatureKills * XpBonusHeadshotOrSignature);
            int baseScrapEarned = participationScrap + (kills * ScrapPerKill) + (assists * ScrapPerAssist);

            IReadOnlyList<string> unlockedOperators = AddMatchXp(xpEarned);
            AddScrap(baseScrapEarned);

            if (!_claimedDoubleScrapMatchIds.Contains(matchId) && baseScrapEarned > 0)
            {
                _pendingDoubleScrapMatchId = matchId;
                _pendingDoubleScrapAmount = baseScrapEarned;
            }

            return new MatchPayoutSummary(
                matchId,
                xpEarned,
                baseScrapEarned,
                previousLevel,
                AccountLevel,
                unlockedOperators);
        }

        /// <summary>
        /// Ethical post-match-only 2x Scrap rewarded ad claim.
        /// Rejects mid-match claims, incomplete ads, unknown match IDs, and duplicate claims.
        /// </summary>
        public int TryClaimPostMatchDoubleScrap(
            string matchId,
            bool isPostMatchSummaryScreen,
            bool rewardedAdCompleted)
        {
            if (!isPostMatchSummaryScreen || !rewardedAdCompleted)
            {
                return 0;
            }

            if (string.IsNullOrWhiteSpace(matchId) ||
                !string.Equals(_pendingDoubleScrapMatchId, matchId, StringComparison.Ordinal) ||
                _claimedDoubleScrapMatchIds.Contains(matchId) ||
                _pendingDoubleScrapAmount <= 0)
            {
                return 0;
            }

            int bonusScrap = _pendingDoubleScrapAmount;
            _claimedDoubleScrapMatchIds.Add(matchId);
            _pendingDoubleScrapMatchId = null;
            _pendingDoubleScrapAmount = 0;

            AddScrap(bonusScrap);
            return bonusScrap;
        }

        private static string BuildModKey(string weaponId, string modId)
        {
            return weaponId + "::" + modId;
        }
    }
}
