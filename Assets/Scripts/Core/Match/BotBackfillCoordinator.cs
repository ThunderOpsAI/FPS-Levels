using System;
using System.Collections.Generic;

namespace FPS.Core.Match
{
    /// <summary>
    /// Action produced by <see cref="BotBackfillCoordinator"/> when a slot transitions between Human and Bot.
    /// </summary>
    public sealed class SlotAssignmentChange
    {
        public int SlotIndex { get; }
        public TeamId Team { get; }
        public CombatantType PreviousType { get; }
        public CombatantType NewType { get; }
        public string PlayerId { get; }
        public string DisplayName { get; }

        public SlotAssignmentChange(
            int slotIndex,
            TeamId team,
            CombatantType previousType,
            CombatantType newType,
            string playerId,
            string displayName)
        {
            SlotIndex = slotIndex;
            Team = team;
            PreviousType = previousType;
            NewType = newType;
            PlayerId = playerId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
        }
    }

    /// <summary>
    /// Pure C# deterministic coordinator for 4v4 TDM matchmaking timeout backfill (10s)
    /// and mid-match Human &lt;-&gt; Bot hot-swapping.
    /// </summary>
    public sealed class BotBackfillCoordinator
    {
        public const float DefaultMatchmakingTimeoutSec = 10.0f;

        private static readonly string[] DefaultBotNames =
        {
            "BOT-Viper", "BOT-Aegis", "BOT-Pulse", "BOT-Kestrel",
            "BOT-Specter", "BOT-Titan", "BOT-Vector", "BOT-Nova"
        };

        public float MatchmakingTimeoutSec { get; }
        public float ElapsedQueueTimeSec { get; private set; }
        public bool HasTimedOut => ElapsedQueueTimeSec >= MatchmakingTimeoutSec;

        public BotBackfillCoordinator(float matchmakingTimeoutSec = DefaultMatchmakingTimeoutSec)
        {
            if (matchmakingTimeoutSec <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(matchmakingTimeoutSec), "Timeout must be positive.");
            }

            MatchmakingTimeoutSec = matchmakingTimeoutSec;
        }

        public void ResetQueueTimer()
        {
            ElapsedQueueTimeSec = 0f;
        }

        /// <summary>
        /// Advances the matchmaking queue timer and returns true if the 10s backfill threshold has been reached.
        /// </summary>
        public bool TickQueue(float deltaTimeSec)
        {
            if (deltaTimeSec > 0f)
            {
                ElapsedQueueTimeSec += deltaTimeSec;
            }

            return HasTimedOut;
        }

        /// <summary>
        /// Fills all empty or unassigned slots in an 8-slot 4v4 match with team-balanced bots.
        /// </summary>
        public IReadOnlyList<SlotAssignmentChange> FillEmptySlotsWithBots(IList<MatchSlotState> slots)
        {
            if (slots == null)
            {
                throw new ArgumentNullException(nameof(slots));
            }

            var changes = new List<SlotAssignmentChange>();
            for (int i = 0; i < slots.Count; i++)
            {
                MatchSlotState slot = slots[i];
                if (slot == null)
                {
                    continue;
                }

                bool isUnassigned = string.IsNullOrEmpty(slot.PlayerId);
                if (isUnassigned)
                {
                    CombatantType prev = slot.OccupantType;
                    string botId = $"bot_{slot.SlotIndex}";
                    string botName = DefaultBotNames[slot.SlotIndex % DefaultBotNames.Length];

                    slot.OccupantType = CombatantType.Bot;
                    slot.PlayerId = botId;
                    slot.DisplayName = botName;

                    changes.Add(new SlotAssignmentChange(
                        slot.SlotIndex,
                        slot.Team,
                        prev,
                        CombatantType.Bot,
                        botId,
                        botName));
                }
            }

            return changes;
        }

        /// <summary>
        /// Replaces a disconnected human player with a bot in the same slot and team.
        /// </summary>
        public SlotAssignmentChange ReplaceDisconnectedHumanWithBot(IList<MatchSlotState> slots, string playerId)
        {
            if (slots == null)
            {
                throw new ArgumentNullException(nameof(slots));
            }

            if (string.IsNullOrEmpty(playerId))
            {
                return null;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                MatchSlotState slot = slots[i];
                if (slot != null &&
                    slot.OccupantType == CombatantType.Human &&
                    string.Equals(slot.PlayerId, playerId, StringComparison.Ordinal))
                {
                    string botId = $"bot_{slot.SlotIndex}";
                    string botName = DefaultBotNames[slot.SlotIndex % DefaultBotNames.Length];

                    slot.OccupantType = CombatantType.Bot;
                    slot.PlayerId = botId;
                    slot.DisplayName = botName;

                    return new SlotAssignmentChange(
                        slot.SlotIndex,
                        slot.Team,
                        CombatantType.Human,
                        CombatantType.Bot,
                        botId,
                        botName);
                }
            }

            return null;
        }

        /// <summary>
        /// Assigns an incoming human player to an available bot slot, preferring the team with fewer humans.
        /// </summary>
        public SlotAssignmentChange AssignHumanToBotSlot(
            IList<MatchSlotState> slots,
            string playerId,
            string displayName,
            TeamId? preferredTeam = null)
        {
            if (slots == null)
            {
                throw new ArgumentNullException(nameof(slots));
            }

            if (string.IsNullOrEmpty(playerId))
            {
                throw new ArgumentException("PlayerId cannot be null or empty.", nameof(playerId));
            }

            TeamId targetTeam = preferredTeam ?? PickTeamWithFewerHumans(slots);
            MatchSlotState candidate = FindBotSlotOnTeam(slots, targetTeam) ?? FindAnyBotSlot(slots);
            if (candidate == null)
            {
                return null;
            }

            string resolvedName = string.IsNullOrEmpty(displayName) ? playerId : displayName;
            candidate.OccupantType = CombatantType.Human;
            candidate.PlayerId = playerId;
            candidate.DisplayName = resolvedName;

            return new SlotAssignmentChange(
                candidate.SlotIndex,
                candidate.Team,
                CombatantType.Bot,
                CombatantType.Human,
                playerId,
                resolvedName);
        }

        private static TeamId PickTeamWithFewerHumans(IList<MatchSlotState> slots)
        {
            int alphaHumans = 0;
            int bravoHumans = 0;

            for (int i = 0; i < slots.Count; i++)
            {
                MatchSlotState slot = slots[i];
                if (slot != null && slot.OccupantType == CombatantType.Human && !string.IsNullOrEmpty(slot.PlayerId))
                {
                    if (slot.Team == TeamId.Alpha)
                    {
                        alphaHumans++;
                    }
                    else
                    {
                        bravoHumans++;
                    }
                }
            }

            return alphaHumans <= bravoHumans ? TeamId.Alpha : TeamId.Bravo;
        }

        private static MatchSlotState FindBotSlotOnTeam(IList<MatchSlotState> slots, TeamId team)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                MatchSlotState slot = slots[i];
                if (slot != null && slot.Team == team && slot.OccupantType == CombatantType.Bot)
                {
                    return slot;
                }
            }

            return null;
        }

        private static MatchSlotState FindAnyBotSlot(IList<MatchSlotState> slots)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                MatchSlotState slot = slots[i];
                if (slot != null && slot.OccupantType == CombatantType.Bot)
                {
                    return slot;
                }
            }

            return null;
        }
    }
}
