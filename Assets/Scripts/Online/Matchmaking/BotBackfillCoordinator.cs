using System;
using System.Collections.Generic;

namespace FPS.Online.Matchmaking
{
    public enum SlotOccupantType
    {
        Empty = 0,
        Human = 1,
        Bot = 2
    }

    public enum HotSwapOutcome
    {
        RejectedMatchFull = 0,
        SwappedImmediately = 1,
        QueuedForRespawn = 2
    }

    public sealed class MatchSlotState
    {
        public int SlotIndex { get; }
        public int Team { get; }
        public SlotOccupantType OccupantType { get; internal set; }
        public string PlayerId { get; internal set; }
        public string DisplayName { get; internal set; }
        public string OperatorId { get; internal set; }
        public string PrimaryWeaponId { get; internal set; }
        public bool IsAlive { get; internal set; }
        public bool IsInCombat { get; internal set; }

        public string PendingHotSwapHumanId { get; internal set; }
        public string PendingHotSwapDisplayName { get; internal set; }
        public string PendingHotSwapOperatorId { get; internal set; }
        public string PendingHotSwapWeaponId { get; internal set; }

        public bool HasPendingHotSwap => !string.IsNullOrEmpty(PendingHotSwapHumanId);

        public MatchSlotState(int slotIndex, int team)
        {
            SlotIndex = slotIndex;
            Team = team;
            OccupantType = SlotOccupantType.Empty;
        }

        public MatchSlotState Clone()
        {
            return new MatchSlotState(SlotIndex, Team)
            {
                OccupantType = OccupantType,
                PlayerId = PlayerId,
                DisplayName = DisplayName,
                OperatorId = OperatorId,
                PrimaryWeaponId = PrimaryWeaponId,
                IsAlive = IsAlive,
                IsInCombat = IsInCombat,
                PendingHotSwapHumanId = PendingHotSwapHumanId,
                PendingHotSwapDisplayName = PendingHotSwapDisplayName,
                PendingHotSwapOperatorId = PendingHotSwapOperatorId,
                PendingHotSwapWeaponId = PendingHotSwapWeaponId
            };
        }
    }

    /// <summary>
    /// Coordinates 8 TDM slots (0..3 Alpha, 4..7 Bravo), 10s queue bot backfill,
    /// immediate disconnect-to-bot takeover, human mid-match hot-swap, and offline solo launch.
    /// </summary>
    public sealed class BotBackfillCoordinator
    {
        public const int TeamAlpha = 0;
        public const int TeamBravo = 1;
        public const int SlotsPerTeam = 4;
        public const int TotalSlots = 8;
        public const double DefaultQueueTimeoutSec = 10.0;

        private static readonly string[] BotCallsigns =
        {
            "Rook", "Vex", "Kestrel", "Brim",
            "Nyx", "Talon", "Cipher", "Bastion"
        };

        private static readonly string[] BotOperators =
        {
            "op_vanguard", "op_pulse", "op_phantom", "op_aegis"
        };

        private static readonly string[] BotWeapons =
        {
            "wpn_ar9_pulse", "wpn_vectork_smg", "wpn_breacher12_shotgun", "wpn_longbow_rail"
        };

        private readonly MatchSlotState[] _slots = new MatchSlotState[TotalSlots];
        private int _botSequence = 1;

        public double QueueTimeoutSec { get; private set; } = DefaultQueueTimeoutSec;
        public double QueueElapsedSec { get; private set; }
        public bool IsMatchStarted { get; private set; }
        public bool IsOfflineSolo { get; private set; }
        public bool BotBackfillTriggered { get; private set; }

        public IReadOnlyList<MatchSlotState> Slots => _slots;

        public event Action<MatchSlotState> OnSlotUpdated;
        public event Action<int> OnBotBackfillTriggered;
        public event Action<int, string, string> OnHumanHotSwapped;

        public BotBackfillCoordinator()
        {
            ResetSlots();
        }

        public void StartQueue(double queueTimeoutSec = DefaultQueueTimeoutSec)
        {
            if (queueTimeoutSec <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(queueTimeoutSec), "Queue timeout must be positive.");
            }

            ResetSlots();
            QueueTimeoutSec = queueTimeoutSec;
            QueueElapsedSec = 0.0;
            IsMatchStarted = false;
            IsOfflineSolo = false;
            BotBackfillTriggered = false;
        }

        public void LaunchOfflineSoloVsBots(
            string humanPlayerId,
            string displayName,
            string operatorId = "op_vanguard",
            string primaryWeaponId = "wpn_ar9_pulse")
        {
            if (string.IsNullOrWhiteSpace(humanPlayerId))
            {
                throw new ArgumentException("Human player ID cannot be null or empty.", nameof(humanPlayerId));
            }

            StartQueue(DefaultQueueTimeoutSec);
            IsOfflineSolo = true;
            AssignHumanToSlot(0, humanPlayerId, displayName, operatorId, primaryWeaponId);
            FillEmptySlotsWithBots();
            IsMatchStarted = true;
        }

        public int TryJoinHumanInQueue(
            string playerId,
            string displayName,
            string operatorId = "op_vanguard",
            string primaryWeaponId = "wpn_ar9_pulse",
            int? preferredTeam = null)
        {
            if (string.IsNullOrWhiteSpace(playerId))
            {
                throw new ArgumentException("Player ID cannot be null or empty.", nameof(playerId));
            }

            int existingSlot = FindSlotByPlayerId(playerId);
            if (existingSlot >= 0)
            {
                return existingSlot;
            }

            int targetTeam = ChooseBalancedTeamForJoin(preferredTeam);
            int slotIndex = FindFirstEmptySlot(targetTeam);
            if (slotIndex < 0)
            {
                int otherTeam = targetTeam == TeamAlpha ? TeamBravo : TeamAlpha;
                slotIndex = FindFirstEmptySlot(otherTeam);
            }

            if (slotIndex < 0)
            {
                return -1;
            }

            AssignHumanToSlot(slotIndex, playerId, displayName, operatorId, primaryWeaponId);

            if (GetTotalOccupiedCount() == TotalSlots)
            {
                IsMatchStarted = true;
            }

            return slotIndex;
        }

        /// <summary>
        /// Advances matchmaking queue clock. At QueueTimeoutSec (default 10s), fills all empty slots with AI Bots.
        /// Returns the number of bots spawned on this tick.
        /// </summary>
        public int TickQueue(double deltaTimeSec)
        {
            if (deltaTimeSec < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTimeSec), "Delta time cannot be negative.");
            }

            if (IsMatchStarted)
            {
                return 0;
            }

            QueueElapsedSec += deltaTimeSec;
            if (QueueElapsedSec + 1e-9 < QueueTimeoutSec)
            {
                return 0;
            }

            int botsAdded = FillEmptySlotsWithBots();
            IsMatchStarted = true;
            return botsAdded;
        }

        /// <summary>
        /// Replaces a disconnected human immediately with a team-matched AI Bot so the match remains 4v4.
        /// Returns the slot index taken over by a Bot, or -1 if the player was not found.
        /// </summary>
        public int OnHumanDisconnected(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId))
            {
                return -1;
            }

            // Clear any queued hot-swap for the disconnected player first.
            for (int i = 0; i < TotalSlots; i++)
            {
                if (string.Equals(_slots[i].PendingHotSwapHumanId, playerId, StringComparison.Ordinal))
                {
                    ClearPendingHotSwap(_slots[i]);
                }
            }

            int slotIndex = FindSlotByPlayerId(playerId);
            if (slotIndex < 0 || _slots[slotIndex].OccupantType != SlotOccupantType.Human)
            {
                return -1;
            }

            if (IsMatchStarted)
            {
                AssignBotToSlot(slotIndex);
            }
            else
            {
                ClearSlot(slotIndex);
            }

            return slotIndex;
        }

        /// <summary>
        /// Attempts to hot-swap a human into a live match by replacing a Bot slot on the team that preserves parity.
        /// </summary>
        public HotSwapOutcome TryHotSwapHumanIntoMatch(
            string playerId,
            string displayName,
            out int assignedSlotIndex)
        {
            return TryHotSwapHumanIntoMatch(
                playerId,
                displayName,
                "op_vanguard",
                "wpn_ar9_pulse",
                out assignedSlotIndex);
        }

        /// <summary>
        /// Attempts to hot-swap a human into a live match by replacing a Bot slot on the team that preserves parity.
        /// </summary>
        public HotSwapOutcome TryHotSwapHumanIntoMatch(
            string playerId,
            string displayName,
            string operatorId,
            string primaryWeaponId,
            out int assignedSlotIndex)
        {
            assignedSlotIndex = -1;

            if (string.IsNullOrWhiteSpace(playerId))
            {
                throw new ArgumentException("Player ID cannot be null or empty.", nameof(playerId));
            }

            int existing = FindSlotByPlayerId(playerId);
            if (existing >= 0)
            {
                assignedSlotIndex = existing;
                return HotSwapOutcome.SwappedImmediately;
            }

            // Check if already queued for a hot-swap.
            for (int i = 0; i < TotalSlots; i++)
            {
                if (string.Equals(_slots[i].PendingHotSwapHumanId, playerId, StringComparison.Ordinal))
                {
                    assignedSlotIndex = i;
                    return HotSwapOutcome.QueuedForRespawn;
                }
            }

            // Prefer empty slot first if match has an unoccupied slot.
            int balancedTeam = ChooseBalancedTeamForHotSwap();
            if (balancedTeam < 0)
            {
                return HotSwapOutcome.RejectedMatchFull;
            }

            int emptySlot = FindFirstEmptySlot(balancedTeam);
            if (emptySlot >= 0)
            {
                AssignHumanToSlot(emptySlot, playerId, displayName, operatorId, primaryWeaponId);
                assignedSlotIndex = emptySlot;
                return HotSwapOutcome.SwappedImmediately;
            }

            // Pick a Bot slot on balancedTeam: prefer dead/out-of-combat bot for immediate swap.
            int immediateBotSlot = FindImmediateHotSwapBotSlot(balancedTeam);
            if (immediateBotSlot >= 0)
            {
                string replacedBotId = _slots[immediateBotSlot].PlayerId;
                AssignHumanToSlot(immediateBotSlot, playerId, displayName, operatorId, primaryWeaponId);
                assignedSlotIndex = immediateBotSlot;
                OnHumanHotSwapped?.Invoke(immediateBotSlot, replacedBotId, playerId);
                return HotSwapOutcome.SwappedImmediately;
            }

            // Otherwise queue on an active in-combat bot without an existing pending swap.
            int queuedBotSlot = FindQueueableBotSlot(balancedTeam);
            if (queuedBotSlot < 0)
            {
                return HotSwapOutcome.RejectedMatchFull;
            }

            MatchSlotState slot = _slots[queuedBotSlot];
            slot.PendingHotSwapHumanId = playerId;
            slot.PendingHotSwapDisplayName = string.IsNullOrWhiteSpace(displayName) ? playerId : displayName;
            slot.PendingHotSwapOperatorId = string.IsNullOrWhiteSpace(operatorId) ? "op_vanguard" : operatorId;
            slot.PendingHotSwapWeaponId = string.IsNullOrWhiteSpace(primaryWeaponId) ? "wpn_ar9_pulse" : primaryWeaponId;
            assignedSlotIndex = queuedBotSlot;
            OnSlotUpdated?.Invoke(slot.Clone());
            return HotSwapOutcome.QueuedForRespawn;
        }

        /// <summary>
        /// Updates a slot's alive/combat state and executes any pending human hot-swap when safe (dead or out of combat).
        /// Returns true if a hot-swap occurred on this slot.
        /// </summary>
        public bool UpdateSlotCombatState(int slotIndex, bool isAlive, bool isInCombat)
        {
            ValidateSlotIndex(slotIndex);

            MatchSlotState slot = _slots[slotIndex];
            slot.IsAlive = isAlive;
            slot.IsInCombat = isAlive && isInCombat;

            if (slot.OccupantType == SlotOccupantType.Bot &&
                slot.HasPendingHotSwap &&
                (!slot.IsAlive || !slot.IsInCombat))
            {
                string replacedBotId = slot.PlayerId;
                string humanId = slot.PendingHotSwapHumanId;
                string humanName = slot.PendingHotSwapDisplayName;
                string opId = slot.PendingHotSwapOperatorId;
                string weaponId = slot.PendingHotSwapWeaponId;

                ClearPendingHotSwap(slot);
                AssignHumanToSlot(slotIndex, humanId, humanName, opId, weaponId);
                OnHumanHotSwapped?.Invoke(slotIndex, replacedBotId, humanId);
                return true;
            }

            return false;
        }

        public int GetTeamHumanCount(int team)
        {
            return CountTeamOccupants(team, SlotOccupantType.Human);
        }

        public int GetTeamBotCount(int team)
        {
            return CountTeamOccupants(team, SlotOccupantType.Bot);
        }

        public int GetTeamOccupiedCount(int team)
        {
            int start = team == TeamAlpha ? 0 : SlotsPerTeam;
            int count = 0;
            for (int i = start; i < start + SlotsPerTeam; i++)
            {
                if (_slots[i].OccupantType != SlotOccupantType.Empty)
                {
                    count++;
                }
            }

            return count;
        }

        public int GetTotalOccupiedCount()
        {
            int count = 0;
            for (int i = 0; i < TotalSlots; i++)
            {
                if (_slots[i].OccupantType != SlotOccupantType.Empty)
                {
                    count++;
                }
            }

            return count;
        }

        public bool IsFull4v4()
        {
            return GetTeamOccupiedCount(TeamAlpha) == SlotsPerTeam &&
                   GetTeamOccupiedCount(TeamBravo) == SlotsPerTeam;
        }

        public int FindSlotByPlayerId(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId))
            {
                return -1;
            }

            for (int i = 0; i < TotalSlots; i++)
            {
                if (_slots[i].OccupantType != SlotOccupantType.Empty &&
                    string.Equals(_slots[i].PlayerId, playerId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        private int FillEmptySlotsWithBots()
        {
            int botsAdded = 0;
            for (int i = 0; i < TotalSlots; i++)
            {
                if (_slots[i].OccupantType == SlotOccupantType.Empty)
                {
                    AssignBotToSlot(i);
                    botsAdded++;
                }
            }

            if (botsAdded > 0)
            {
                BotBackfillTriggered = true;
                OnBotBackfillTriggered?.Invoke(botsAdded);
            }

            return botsAdded;
        }

        private int ChooseBalancedTeamForJoin(int? preferredTeam)
        {
            int alphaOccupied = GetTeamOccupiedCount(TeamAlpha);
            int bravoOccupied = GetTeamOccupiedCount(TeamBravo);

            if (alphaOccupied != bravoOccupied)
            {
                return alphaOccupied < bravoOccupied ? TeamAlpha : TeamBravo;
            }

            if (preferredTeam.HasValue &&
                (preferredTeam.Value == TeamAlpha || preferredTeam.Value == TeamBravo) &&
                GetTeamOccupiedCount(preferredTeam.Value) < SlotsPerTeam)
            {
                return preferredTeam.Value;
            }

            return TeamAlpha;
        }

        private int ChooseBalancedTeamForHotSwap()
        {
            bool alphaCanAccept = CanTeamAcceptHotSwap(TeamAlpha);
            bool bravoCanAccept = CanTeamAcceptHotSwap(TeamBravo);

            if (!alphaCanAccept && !bravoCanAccept)
            {
                return -1;
            }

            if (alphaCanAccept && !bravoCanAccept)
            {
                return TeamAlpha;
            }

            if (!alphaCanAccept)
            {
                return TeamBravo;
            }

            int alphaHumans = GetEffectiveHumanCount(TeamAlpha);
            int bravoHumans = GetEffectiveHumanCount(TeamBravo);
            return alphaHumans <= bravoHumans ? TeamAlpha : TeamBravo;
        }

        private bool CanTeamAcceptHotSwap(int team)
        {
            int start = team == TeamAlpha ? 0 : SlotsPerTeam;
            for (int i = start; i < start + SlotsPerTeam; i++)
            {
                if (_slots[i].OccupantType == SlotOccupantType.Empty)
                {
                    return true;
                }

                if (_slots[i].OccupantType == SlotOccupantType.Bot && !_slots[i].HasPendingHotSwap)
                {
                    return true;
                }
            }

            return false;
        }

        private int GetEffectiveHumanCount(int team)
        {
            int start = team == TeamAlpha ? 0 : SlotsPerTeam;
            int count = 0;
            for (int i = start; i < start + SlotsPerTeam; i++)
            {
                if (_slots[i].OccupantType == SlotOccupantType.Human || _slots[i].HasPendingHotSwap)
                {
                    count++;
                }
            }

            return count;
        }

        private int FindFirstEmptySlot(int team)
        {
            int start = team == TeamAlpha ? 0 : SlotsPerTeam;
            for (int i = start; i < start + SlotsPerTeam; i++)
            {
                if (_slots[i].OccupantType == SlotOccupantType.Empty)
                {
                    return i;
                }
            }

            return -1;
        }

        private int FindImmediateHotSwapBotSlot(int team)
        {
            int start = team == TeamAlpha ? 0 : SlotsPerTeam;
            // First priority: dead bot without pending swap.
            for (int i = start; i < start + SlotsPerTeam; i++)
            {
                MatchSlotState s = _slots[i];
                if (s.OccupantType == SlotOccupantType.Bot && !s.HasPendingHotSwap && !s.IsAlive)
                {
                    return i;
                }
            }

            // Second priority: alive bot out of combat without pending swap.
            for (int i = start; i < start + SlotsPerTeam; i++)
            {
                MatchSlotState s = _slots[i];
                if (s.OccupantType == SlotOccupantType.Bot && !s.HasPendingHotSwap && !s.IsInCombat)
                {
                    return i;
                }
            }

            return -1;
        }

        private int FindQueueableBotSlot(int team)
        {
            int start = team == TeamAlpha ? 0 : SlotsPerTeam;
            for (int i = start; i < start + SlotsPerTeam; i++)
            {
                MatchSlotState s = _slots[i];
                if (s.OccupantType == SlotOccupantType.Bot && !s.HasPendingHotSwap)
                {
                    return i;
                }
            }

            return -1;
        }

        private void AssignHumanToSlot(
            int slotIndex,
            string playerId,
            string displayName,
            string operatorId,
            string primaryWeaponId)
        {
            MatchSlotState slot = _slots[slotIndex];
            slot.OccupantType = SlotOccupantType.Human;
            slot.PlayerId = playerId;
            slot.DisplayName = string.IsNullOrWhiteSpace(displayName) ? playerId : displayName;
            slot.OperatorId = string.IsNullOrWhiteSpace(operatorId) ? "op_vanguard" : operatorId;
            slot.PrimaryWeaponId = string.IsNullOrWhiteSpace(primaryWeaponId) ? "wpn_ar9_pulse" : primaryWeaponId;
            slot.IsAlive = true;
            slot.IsInCombat = false;
            ClearPendingHotSwap(slot);
            OnSlotUpdated?.Invoke(slot.Clone());
        }

        private void AssignBotToSlot(int slotIndex)
        {
            MatchSlotState slot = _slots[slotIndex];
            int seq = _botSequence++;
            string teamLabel = slot.Team == TeamAlpha ? "alpha" : "bravo";
            string callsign = BotCallsigns[(seq - 1) % BotCallsigns.Length];

            slot.OccupantType = SlotOccupantType.Bot;
            slot.PlayerId = $"bot_{teamLabel}_{seq:D2}";
            slot.DisplayName = $"[BOT] {callsign}";
            slot.OperatorId = BotOperators[(slotIndex + seq) % BotOperators.Length];
            slot.PrimaryWeaponId = BotWeapons[(slotIndex + seq) % BotWeapons.Length];
            slot.IsAlive = true;
            slot.IsInCombat = false;
            ClearPendingHotSwap(slot);
            OnSlotUpdated?.Invoke(slot.Clone());
        }

        private void ClearSlot(int slotIndex)
        {
            MatchSlotState slot = _slots[slotIndex];
            slot.OccupantType = SlotOccupantType.Empty;
            slot.PlayerId = null;
            slot.DisplayName = null;
            slot.OperatorId = null;
            slot.PrimaryWeaponId = null;
            slot.IsAlive = false;
            slot.IsInCombat = false;
            ClearPendingHotSwap(slot);
            OnSlotUpdated?.Invoke(slot.Clone());
        }

        private static void ClearPendingHotSwap(MatchSlotState slot)
        {
            slot.PendingHotSwapHumanId = null;
            slot.PendingHotSwapDisplayName = null;
            slot.PendingHotSwapOperatorId = null;
            slot.PendingHotSwapWeaponId = null;
        }

        private int CountTeamOccupants(int team, SlotOccupantType type)
        {
            int start = team == TeamAlpha ? 0 : SlotsPerTeam;
            int count = 0;
            for (int i = start; i < start + SlotsPerTeam; i++)
            {
                if (_slots[i].OccupantType == type)
                {
                    count++;
                }
            }

            return count;
        }

        private void ResetSlots()
        {
            for (int i = 0; i < TotalSlots; i++)
            {
                int team = i < SlotsPerTeam ? TeamAlpha : TeamBravo;
                _slots[i] = new MatchSlotState(i, team);
            }
        }

        private static void ValidateSlotIndex(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= TotalSlots)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex), "Slot index must be within 0..7.");
            }
        }
    }
}
