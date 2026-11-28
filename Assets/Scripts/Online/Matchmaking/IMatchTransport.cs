using System;
using System.Collections.Generic;

namespace FPS.Online.Matchmaking
{
    public enum TransportConnectionState
    {
        Disconnected = 0,
        Connecting = 1,
        Connected = 2,
        MigratingHost = 3
    }

    public sealed class LobbyMember
    {
        public string PlayerId { get; }
        public string DisplayName { get; }
        public double JoinedAtSec { get; }
        public bool IsHost { get; internal set; }
        public double LastHeartbeatSec { get; internal set; }
        public int PingMs { get; internal set; }
        public bool IsConnected { get; internal set; }

        public LobbyMember(
            string playerId,
            string displayName,
            double joinedAtSec,
            bool isHost,
            int pingMs)
        {
            PlayerId = playerId;
            DisplayName = displayName;
            JoinedAtSec = joinedAtSec;
            IsHost = isHost;
            LastHeartbeatSec = joinedAtSec;
            PingMs = pingMs;
            IsConnected = true;
        }

        public LobbyMember Clone()
        {
            var copy = new LobbyMember(PlayerId, DisplayName, JoinedAtSec, IsHost, PingMs)
            {
                LastHeartbeatSec = LastHeartbeatSec,
                IsConnected = IsConnected
            };
            return copy;
        }
    }

    public sealed class LobbyInfo
    {
        public string LobbyId { get; }
        public string LobbyCode { get; }
        public string RelayJoinCode { get; }
        public string HostPlayerId { get; }
        public int MaxPlayers { get; }
        public bool IsPrivate { get; }
        public string Region { get; }
        public double CreatedAtSec { get; }
        public IReadOnlyList<LobbyMember> Members { get; }

        public int ConnectedMemberCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Members.Count; i++)
                {
                    if (Members[i].IsConnected)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public LobbyInfo(
            string lobbyId,
            string lobbyCode,
            string relayJoinCode,
            string hostPlayerId,
            int maxPlayers,
            bool isPrivate,
            string region,
            double createdAtSec,
            IReadOnlyList<LobbyMember> members)
        {
            LobbyId = lobbyId;
            LobbyCode = lobbyCode;
            RelayJoinCode = relayJoinCode;
            HostPlayerId = hostPlayerId;
            MaxPlayers = maxPlayers;
            IsPrivate = isPrivate;
            Region = region;
            CreatedAtSec = createdAtSec;
            Members = members;
        }
    }

    public sealed class TransportMessage
    {
        public long MessageId { get; }
        public string SenderPlayerId { get; }
        public string TargetPlayerId { get; }
        public string PayloadType { get; }
        public string Payload { get; }
        public bool Reliable { get; }
        public double SentAtSec { get; }

        public bool IsBroadcast => string.IsNullOrEmpty(TargetPlayerId);

        public TransportMessage(
            long messageId,
            string senderPlayerId,
            string targetPlayerId,
            string payloadType,
            string payload,
            bool reliable,
            double sentAtSec)
        {
            MessageId = messageId;
            SenderPlayerId = senderPlayerId;
            TargetPlayerId = targetPlayerId;
            PayloadType = payloadType;
            Payload = payload;
            Reliable = reliable;
            SentAtSec = sentAtSec;
        }
    }

    /// <summary>
    /// Deterministic transport abstraction decoupling Unity Lobby + Relay from pure C# session logic.
    /// </summary>
    public interface IMatchTransport
    {
        string LocalPlayerId { get; }
        string CurrentLobbyId { get; }
        string CurrentHostId { get; }
        bool IsHost { get; }
        TransportConnectionState ConnectionState { get; }
        double CurrentTimeSec { get; }

        event Action<LobbyInfo> OnLobbyUpdated;
        event Action<TransportMessage> OnMessageReceived;
        event Action<string> OnPeerDisconnected;
        event Action<string> OnHostMigrated;
        event Action<TransportConnectionState> OnConnectionStateChanged;

        LobbyInfo CreateLobby(
            string hostPlayerId,
            string hostDisplayName,
            int maxPlayers = 8,
            bool isPrivate = false,
            string region = "default");

        LobbyInfo JoinLobby(
            string lobbyIdOrCode,
            string playerId,
            string displayName,
            int pingMs = 45);

        IReadOnlyList<LobbyInfo> FindOpenLobbies(string region = null);

        void LeaveLobby(string playerId);

        void Heartbeat(string playerId);

        void AdvanceTime(double deltaTimeSec);

        void SendMessage(
            string senderPlayerId,
            string targetPlayerId,
            string payloadType,
            string payload,
            bool reliable = true);

        void BroadcastMessage(
            string senderPlayerId,
            string payloadType,
            string payload,
            bool reliable = true);

        void SimulateDisconnect(string playerId);

        string HostMigration(string preferredNewHostId = null);
    }
}
