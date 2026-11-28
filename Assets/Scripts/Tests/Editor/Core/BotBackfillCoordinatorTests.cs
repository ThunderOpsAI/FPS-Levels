using System.Collections.Generic;
using FPS.Core.Match;
using NUnit.Framework;

namespace FPS.Tests.Editor.Core
{
    public sealed class BotBackfillCoordinatorTests
    {
        private static List<MatchSlotState> CreateEmpty8Slots()
        {
            var slots = new List<MatchSlotState>(TdmMatchEngine.TotalSlots);
            for (int i = 0; i < TdmMatchEngine.TotalSlots; i++)
            {
                TeamId team = i < TdmMatchEngine.SlotsPerTeam ? TeamId.Alpha : TeamId.Bravo;
                slots.Add(new MatchSlotState(i, team));
            }

            return slots;
        }

        [Test]
        public void TickQueue_ReachesTimeoutAt10Seconds()
        {
            var coordinator = new BotBackfillCoordinator();
            Assert.IsFalse(coordinator.TickQueue(5.0f));
            Assert.IsFalse(coordinator.HasTimedOut);
            Assert.IsTrue(coordinator.TickQueue(5.0f));
            Assert.IsTrue(coordinator.HasTimedOut);
        }

        [Test]
        public void FillEmptySlotsWithBots_PopulatesAllUnassignedSlots()
        {
            var coordinator = new BotBackfillCoordinator();
            List<MatchSlotState> slots = CreateEmpty8Slots();
            slots[0].OccupantType = CombatantType.Human;
            slots[0].PlayerId = "human_1";
            slots[0].DisplayName = "PlayerOne";

            IReadOnlyList<SlotAssignmentChange> changes = coordinator.FillEmptySlotsWithBots(slots);

            Assert.AreEqual(7, changes.Count);
            Assert.AreEqual(CombatantType.Human, slots[0].OccupantType);
            for (int i = 1; i < slots.Count; i++)
            {
                Assert.AreEqual(CombatantType.Bot, slots[i].OccupantType);
                Assert.IsNotEmpty(slots[i].PlayerId);
            }
        }

        [Test]
        public void ReplaceDisconnectedHumanWithBot_PreservesTeamAndSlot()
        {
            var coordinator = new BotBackfillCoordinator();
            List<MatchSlotState> slots = CreateEmpty8Slots();
            slots[2].OccupantType = CombatantType.Human;
            slots[2].PlayerId = "human_2";
            slots[2].DisplayName = "PlayerTwo";

            SlotAssignmentChange change = coordinator.ReplaceDisconnectedHumanWithBot(slots, "human_2");

            Assert.IsNotNull(change);
            Assert.AreEqual(2, change.SlotIndex);
            Assert.AreEqual(TeamId.Alpha, change.Team);
            Assert.AreEqual(CombatantType.Human, change.PreviousType);
            Assert.AreEqual(CombatantType.Bot, change.NewType);
            Assert.AreEqual(CombatantType.Bot, slots[2].OccupantType);
        }

        [Test]
        public void AssignHumanToBotSlot_BalancesTeams()
        {
            var coordinator = new BotBackfillCoordinator();
            List<MatchSlotState> slots = CreateEmpty8Slots();
            coordinator.FillEmptySlotsWithBots(slots);

            SlotAssignmentChange first = coordinator.AssignHumanToBotSlot(slots, "p1", "P1");
            SlotAssignmentChange second = coordinator.AssignHumanToBotSlot(slots, "p2", "P2");

            Assert.IsNotNull(first);
            Assert.IsNotNull(second);
            Assert.AreEqual(TeamId.Alpha, first.Team);
            Assert.AreEqual(TeamId.Bravo, second.Team);
        }
    }
}
