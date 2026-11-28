using System.Collections.Generic;
using FPS.Online.Matchmaking;
using NUnit.Framework;

namespace FPS.Tests.Online
{
    [TestFixture]
    public sealed class MatchmakingAndTransportTests
    {
        [Test]
        public void QueueTimeout_At10Seconds_FillsRemainingSlotsToFull4v4WithBots()
        {
            var coordinator = new BotBackfillCoordinator();
            int triggeredBots = -1;
            coordinator.OnBotBackfillTriggered += count => triggeredBots = count;

            coordinator.StartQueue(10.0);
            int p1Slot = coordinator.TryJoinHumanInQueue("p1", "Ace", "op_vanguard", "wpn_ar9_pulse");
            int p2Slot = coordinator.TryJoinHumanInQueue("p2", "Blaze", "op_pulse", "wpn_vectork_smg");

            Assert.That(p1Slot, Is.EqualTo(0));
            Assert.That(p2Slot, Is.EqualTo(4));
            Assert.That(coordinator.GetTeamHumanCount(BotBackfillCoordinator.TeamAlpha), Is.EqualTo(1));
            Assert.That(coordinator.GetTeamHumanCount(BotBackfillCoordinator.TeamBravo), Is.EqualTo(1));

            int addedBeforeTimeout = coordinator.TickQueue(9.5);
            Assert.That(addedBeforeTimeout, Is.EqualTo(0));
            Assert.That(coordinator.IsMatchStarted, Is.False);
            Assert.That(coordinator.BotBackfillTriggered, Is.False);

            int addedAtTimeout = coordinator.TickQueue(0.5);
            Assert.That(addedAtTimeout, Is.EqualTo(6));
            Assert.That(triggeredBots, Is.EqualTo(6));
            Assert.That(coordinator.IsMatchStarted, Is.True);
            Assert.That(coordinator.BotBackfillTriggered, Is.True);
            Assert.That(coordinator.IsFull4v4(), Is.True);
            Assert.That(coordinator.GetTeamBotCount(BotBackfillCoordinator.TeamAlpha), Is.EqualTo(3));
            Assert.That(coordinator.GetTeamBotCount(BotBackfillCoordinator.TeamBravo), Is.EqualTo(3));

            for (int i = 0; i < BotBackfillCoordinator.TotalSlots; i++)
            {
                MatchSlotState slot = coordinator.Slots[i];
                if (slot.OccupantType == SlotOccupantType.Bot)
                {
                    Assert.That(slot.DisplayName, Does.StartWith("[BOT] "));
                }
            }
        }

        [Test]
        public void OfflineSoloLaunch_PopulatesOneHumanAndSevenBalancedBotsImmediately()
        {
            var coordinator = new BotBackfillCoordinator();
            coordinator.LaunchOfflineSoloVsBots("local_player", "SoloRunner", "op_phantom", "wpn_longbow_rail");

            Assert.That(coordinator.IsOfflineSolo, Is.True);
            Assert.That(coordinator.IsMatchStarted, Is.True);
            Assert.That(coordinator.IsFull4v4(), Is.True);
            Assert.That(coordinator.GetTeamHumanCount(BotBackfillCoordinator.TeamAlpha), Is.EqualTo(1));
            Assert.That(coordinator.GetTeamHumanCount(BotBackfillCoordinator.TeamBravo), Is.EqualTo(0));
            Assert.That(coordinator.GetTeamBotCount(BotBackfillCoordinator.TeamAlpha), Is.EqualTo(3));
            Assert.That(coordinator.GetTeamBotCount(BotBackfillCoordinator.TeamBravo), Is.EqualTo(4));
        }

        [Test]
        public void BalancedTeamParity_MaintainedAcrossQueueJoinsAndMidMatchHotSwaps()
        {
            var coordinator = new BotBackfillCoordinator();
            coordinator.StartQueue(10.0);

            // 1 human joins Alpha, next joins Bravo, next joins Alpha
            coordinator.TryJoinHumanInQueue("h1", "H1");
            coordinator.TryJoinHumanInQueue("h2", "H2");
            coordinator.TryJoinHumanInQueue("h3", "H3");

            Assert.That(coordinator.GetTeamHumanCount(BotBackfillCoordinator.TeamAlpha), Is.EqualTo(2));
            Assert.That(coordinator.GetTeamHumanCount(BotBackfillCoordinator.TeamBravo), Is.EqualTo(1));

            coordinator.TickQueue(10.0);
            Assert.That(coordinator.IsFull4v4(), Is.True);

            // Mark all Bravo bots out of combat so hot-swap happens immediately on Bravo for 2v2 human parity.
            HotSwapOutcome outcome = coordinator.TryHotSwapHumanIntoMatch(
                "h4", "H4", "op_aegis", "wpn_breacher12_shotgun", out int assignedSlot);

            Assert.That(outcome, Is.EqualTo(HotSwapOutcome.SwappedImmediately));
            Assert.That(assignedSlot, Is.InRange(4, 7));
            Assert.That(coordinator.GetTeamHumanCount(BotBackfillCoordinator.TeamAlpha), Is.EqualTo(2));
            Assert.That(coordinator.GetTeamHumanCount(BotBackfillCoordinator.TeamBravo), Is.EqualTo(2));
            Assert.That(coordinator.IsFull4v4(), Is.True);
        }

        [Test]
        public void HotSwap_WhenAllTargetBotsInCombat_QueuesAndPromotesOnRespawnOrCombatExit()
        {
            var coordinator = new BotBackfillCoordinator();
            coordinator.LaunchOfflineSoloVsBots("h1", "Solo");

            // Put all Bravo bots (slots 4..7) into active combat.
            for (int i = 4; i < 8; i++)
            {
                coordinator.UpdateSlotCombatState(i, isAlive: true, isInCombat: true);
            }

            HotSwapOutcome outcome = coordinator.TryHotSwapHumanIntoMatch(
                "h2", "LateJoiner", "op_pulse", "wpn_ar9_pulse", out int queuedSlot);

            Assert.That(outcome, Is.EqualTo(HotSwapOutcome.QueuedForRespawn));
            Assert.That(queuedSlot, Is.InRange(4, 7));
            Assert.That(coordinator.Slots[queuedSlot].OccupantType, Is.EqualTo(SlotOccupantType.Bot));
            Assert.That(coordinator.Slots[queuedSlot].HasPendingHotSwap, Is.True);

            // Bot dies / exits combat -> human immediately replaces that bot slot.
            bool swapped = coordinator.UpdateSlotCombatState(queuedSlot, isAlive: false, isInCombat: false);
            Assert.That(swapped, Is.True);
            Assert.That(coordinator.Slots[queuedSlot].OccupantType, Is.EqualTo(SlotOccupantType.Human));
            Assert.That(coordinator.Slots[queuedSlot].PlayerId, Is.EqualTo("h2"));
            Assert.That(coordinator.Slots[queuedSlot].HasPendingHotSwap, Is.False);
        }

        [Test]
        public void HumanDisconnect_MidMatch_ImmediatelyBackfillsWithBotKeeping4v4()
        {
            var coordinator = new BotBackfillCoordinator();
            coordinator.StartQueue(10.0);
            coordinator.TryJoinHumanInQueue("h1", "AlphaOne");
            coordinator.TryJoinHumanInQueue("h2", "BravoOne");
            coordinator.TickQueue(10.0);

            int replacedSlot = coordinator.OnHumanDisconnected("h2");
            Assert.That(replacedSlot, Is.EqualTo(4));
            Assert.That(coordinator.Slots[replacedSlot].OccupantType, Is.EqualTo(SlotOccupantType.Bot));
            Assert.That(coordinator.Slots[replacedSlot].DisplayName, Does.StartWith("[BOT] "));
            Assert.That(coordinator.IsFull4v4(), Is.True);
        }

        [Test]
        public void MockMatchTransport_LobbyJoinMessagingAndHostMigration_SelectsLowestPingPeer()
        {
            var transport = new MockMatchTransport();
            var receivedMessages = new List<TransportMessage>();
            string migratedHost = null;

            transport.OnMessageReceived += msg => receivedMessages.Add(msg);
            transport.OnHostMigrated += newHost => migratedHost = newHost;

            LobbyInfo created = transport.CreateLobby("p_host", "Host", maxPlayers: 8, isPrivate: false, region: "oce");
            Assert.That(transport.IsHost, Is.True);
            Assert.That(transport.ConnectionState, Is.EqualTo(TransportConnectionState.Connected));

            IReadOnlyList<LobbyInfo> open = transport.FindOpenLobbies("oce");
            Assert.That(open.Count, Is.EqualTo(1));
            Assert.That(open[0].LobbyCode, Is.EqualTo(created.LobbyCode));

            transport.JoinLobby(created.LobbyCode, "p_high_ping", "HighPing", pingMs: 110);
            transport.JoinLobby(created.LobbyId, "p_low_ping", "LowPing", pingMs: 24);

            transport.BroadcastMessage("p_host", "match_countdown", "10");
            transport.SendMessage("p_low_ping", "p_host", "ready", "true");
            Assert.That(receivedMessages.Count, Is.EqualTo(2));
            Assert.That(receivedMessages[0].IsBroadcast, Is.True);
            Assert.That(receivedMessages[1].TargetPlayerId, Is.EqualTo("p_host"));

            // Host disconnects -> transport deterministically migrates to lowest-ping connected peer ("p_low_ping").
            transport.SimulateDisconnect("p_host");
            Assert.That(migratedHost, Is.EqualTo("p_low_ping"));
            Assert.That(transport.CurrentHostId, Is.EqualTo("p_low_ping"));
        }

        [Test]
        public void MockMatchTransport_HeartbeatTimeout_DisconnectsStalePeerOnly()
        {
            var transport = new MockMatchTransport { HeartbeatTimeoutSec = 10.0 };
            var disconnected = new List<string>();
            transport.OnPeerDisconnected += id => disconnected.Add(id);

            LobbyInfo lobby = transport.CreateLobby("p_host", "Host");
            transport.JoinLobby(lobby.LobbyId, "p_active", "Active", pingMs: 30);
            transport.JoinLobby(lobby.LobbyId, "p_stale", "Stale", pingMs: 50);

            transport.AdvanceTime(6.0);
            transport.Heartbeat("p_host");
            transport.Heartbeat("p_active");

            // At t=10.0s, p_stale has not sent a heartbeat since t=0.0s and disconnects.
            transport.AdvanceTime(4.0);
            Assert.That(disconnected, Is.EquivalentTo(new[] { "p_stale" }));
            Assert.That(transport.GetCurrentLobby().ConnectedMemberCount, Is.EqualTo(2));
        }
    }
}
