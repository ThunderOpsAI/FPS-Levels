using System;
using System.Collections.Generic;

namespace FPS.Online.Matchmaking
{
    /// <summary>
    /// Deterministic in-memory mock of Unity Lobby + Relay transport for offline play and EditMode testing.
    /// </summary>
    public sealed class MockMatchTransport : IMatchTransport
    {
        private sealed class MutableLobby
        {
            public string LobbyId;
            public string LobbyCode;
            public string RelayJoinCode;
            public string HostPlayerId;
            public int MaxPlayers;
            public bool IsPrivate;
            public string Region;
            public double CreatedAtSec;
            public readonly List<LobbyMember> Members = new List<LobbyMember>();
        }

        private readonly Dictionary<string, MutableLobby> _lobbiesById = new Dictionary<string, MutableLobby>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _lobbyIdByCode = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<TransportMessage> _messageHistory = new List<TransportMessage>();

        private int _nextLobbySeq = 1;
        private long _nextMessageId = 1;

        public double HeartbeatTimeoutSec { get; set; } = 15.0;

        public string LocalPlayerId { get; private set; }
        public string CurrentLobbyId { get; private set; }
        public string CurrentHostId { get; private set; }
        public bool IsHost => !string.IsNullOrEmpty(LocalPlayerId) && string.Equals(LocalPlayerId, CurrentHostId, StringComparison.Ordinal);
        public TransportConnectionState ConnectionState { get; private set; } = TransportConnectionState.Disconnected;
        public double CurrentTimeSec { get; private set; }

        public IReadOnlyList<TransportMessage> MessageHistory => _messageHistory;

        public event Action<LobbyInfo> OnLobbyUpdated;
        public event Action<TransportMessage> OnMessageReceived;
        public event Action<string> OnPeerDisconnected;
        public event Action<string> OnHostMigrated;
        public event Action<TransportConnectionState> OnConnectionStateChanged;

        public LobbyInfo CreateLobby(
            string hostPlayerId,
            string hostDisplayName,
            int maxPlayers = 8,
            bool isPrivate = false,
            string region = "default")
        {
            if (string.IsNullOrWhiteSpace(hostPlayerId))
            {
                throw new ArgumentException("Host player ID cannot be null or empty.", nameof(hostPlayerId));
            }

            if (maxPlayers < 2 || maxPlayers > 8)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPlayers), "TDM lobbies support 2 to 8 players.");
            }

            int seq = _nextLobbySeq++;
            string lobbyId = $"lobby_{seq:D4}";
            string lobbyCode = $"VB{seq:D4}";
            string relayCode = $"RLY{seq:D4}";
            string resolvedRegion = string.IsNullOrWhiteSpace(region) ? "default" : region;

            var lobby = new MutableLobby
            {
                LobbyId = lobbyId,
                LobbyCode = lobbyCode,
                RelayJoinCode = relayCode,
                HostPlayerId = hostPlayerId,
                MaxPlayers = maxPlayers,
                IsPrivate = isPrivate,
                Region = resolvedRegion,
                CreatedAtSec = CurrentTimeSec
            };

            var hostMember = new LobbyMember(
                hostPlayerId,
                string.IsNullOrWhiteSpace(hostDisplayName) ? hostPlayerId : hostDisplayName,
                CurrentTimeSec,
                isHost: true,
                pingMs: 12);
            lobby.Members.Add(hostMember);

            _lobbiesById[lobbyId] = lobby;
            _lobbyIdByCode[lobbyCode] = lobbyId;

            LocalPlayerId = hostPlayerId;
            CurrentLobbyId = lobbyId;
            CurrentHostId = hostPlayerId;
            SetConnectionState(TransportConnectionState.Connected);

            LobbyInfo snapshot = BuildSnapshot(lobby);
            OnLobbyUpdated?.Invoke(snapshot);
            return snapshot;
        }

        public LobbyInfo JoinLobby(
            string lobbyIdOrCode,
            string playerId,
            string displayName,
            int pingMs = 45)
        {
            if (string.IsNullOrWhiteSpace(playerId))
            {
                throw new ArgumentException("Player ID cannot be null or empty.", nameof(playerId));
            }

            MutableLobby lobby = ResolveLobbyOrThrow(lobbyIdOrCode);

            LobbyMember existing = FindMember(lobby, playerId);
            if (existing != null)
            {
                existing.IsConnected = true;
                existing.LastHeartbeatSec = CurrentTimeSec;
                existing.PingMs = Math.Max(1, pingMs);
            }
            else
            {
                int connectedCount = CountConnectedMembers(lobby);
                if (connectedCount >= lobby.MaxPlayers)
                {
                    throw new InvalidOperationException($"Lobby '{lobby.LobbyId}' is full ({lobby.MaxPlayers}/{lobby.MaxPlayers}).");
                }

                var member = new LobbyMember(
                    playerId,
                    string.IsNullOrWhiteSpace(displayName) ? playerId : displayName,
                    CurrentTimeSec,
                    isHost: false,
                    pingMs: Math.Max(1, pingMs));
                lobby.Members.Add(member);
            }

            if (string.IsNullOrEmpty(LocalPlayerId))
            {
                LocalPlayerId = playerId;
            }

            CurrentLobbyId = lobby.LobbyId;
            CurrentHostId = lobby.HostPlayerId;
            SetConnectionState(TransportConnectionState.Connected);

            LobbyInfo snapshot = BuildSnapshot(lobby);
            OnLobbyUpdated?.Invoke(snapshot);
            return snapshot;
        }

        public IReadOnlyList<LobbyInfo> FindOpenLobbies(string region = null)
        {
            var results = new List<LobbyInfo>();
            foreach (MutableLobby lobby in _lobbiesById.Values)
            {
                if (lobby.IsPrivate)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(region) &&
                    !string.Equals(lobby.Region, region, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (CountConnectedMembers(lobby) < lobby.MaxPlayers &&
                    !string.IsNullOrEmpty(lobby.HostPlayerId))
                {
                    results.Add(BuildSnapshot(lobby));
                }
            }

            return results;
        }

        public void LeaveLobby(string playerId)
        {
            if (string.IsNullOrEmpty(CurrentLobbyId) || string.IsNullOrWhiteSpace(playerId))
            {
                return;
            }

            if (!_lobbiesById.TryGetValue(CurrentLobbyId, out MutableLobby lobby))
            {
                return;
            }

            int idx = -1;
            for (int i = 0; i < lobby.Members.Count; i++)
            {
                if (string.Equals(lobby.Members[i].PlayerId, playerId, StringComparison.Ordinal))
                {
                    idx = i;
                    break;
                }
            }

            if (idx < 0)
            {
                return;
            }

            bool wasHost = string.Equals(lobby.HostPlayerId, playerId, StringComparison.Ordinal);
            lobby.Members.RemoveAt(idx);

            if (string.Equals(LocalPlayerId, playerId, StringComparison.Ordinal))
            {
                SetConnectionState(TransportConnectionState.Disconnected);
            }

            if (wasHost)
            {
                HostMigration();
            }
            else
            {
                OnLobbyUpdated?.Invoke(BuildSnapshot(lobby));
            }
        }

        public void Heartbeat(string playerId)
        {
            if (string.IsNullOrEmpty(CurrentLobbyId) || string.IsNullOrWhiteSpace(playerId))
            {
                return;
            }

            if (!_lobbiesById.TryGetValue(CurrentLobbyId, out MutableLobby lobby))
            {
                return;
            }

            LobbyMember member = FindMember(lobby, playerId);
            if (member == null)
            {
                return;
            }

            member.LastHeartbeatSec = CurrentTimeSec;
            member.IsConnected = true;
        }

        public void AdvanceTime(double deltaTimeSec)
        {
            if (deltaTimeSec < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTimeSec), "Delta time cannot be negative.");
            }

            CurrentTimeSec += deltaTimeSec;

            if (HeartbeatTimeoutSec <= 0.0 || string.IsNullOrEmpty(CurrentLobbyId))
            {
                return;
            }

            if (!_lobbiesById.TryGetValue(CurrentLobbyId, out MutableLobby lobby))
            {
                return;
            }

            // Collect timed-out peers deterministically before mutating host/members.
            var timedOut = new List<string>();
            for (int i = 0; i < lobby.Members.Count; i++)
            {
                LobbyMember member = lobby.Members[i];
                if (member.IsConnected && (CurrentTimeSec - member.LastHeartbeatSec) >= HeartbeatTimeoutSec)
                {
                    timedOut.Add(member.PlayerId);
                }
            }

            for (int i = 0; i < timedOut.Count; i++)
            {
                SimulateDisconnect(timedOut[i]);
            }
        }

        public void SendMessage(
            string senderPlayerId,
            string targetPlayerId,
            string payloadType,
            string payload,
            bool reliable = true)
        {
            if (string.IsNullOrWhiteSpace(targetPlayerId))
            {
                throw new ArgumentException("Direct message requires a target player ID.", nameof(targetPlayerId));
            }

            DispatchMessage(senderPlayerId, targetPlayerId, payloadType, payload, reliable);
        }

        public void BroadcastMessage(
            string senderPlayerId,
            string payloadType,
            string payload,
            bool reliable = true)
        {
            DispatchMessage(senderPlayerId, null, payloadType, payload, reliable);
        }

        public void SimulateDisconnect(string playerId)
        {
            if (string.IsNullOrEmpty(CurrentLobbyId) || string.IsNullOrWhiteSpace(playerId))
            {
                return;
            }

            if (!_lobbiesById.TryGetValue(CurrentLobbyId, out MutableLobby lobby))
            {
                return;
            }

            LobbyMember member = FindMember(lobby, playerId);
            if (member == null || !member.IsConnected)
            {
                return;
            }

            member.IsConnected = false;
            member.IsHost = false;

            if (string.Equals(LocalPlayerId, playerId, StringComparison.Ordinal))
            {
                SetConnectionState(TransportConnectionState.Disconnected);
            }

            OnPeerDisconnected?.Invoke(playerId);

            if (string.Equals(lobby.HostPlayerId, playerId, StringComparison.Ordinal))
            {
                HostMigration();
            }
            else
            {
                OnLobbyUpdated?.Invoke(BuildSnapshot(lobby));
            }
        }

        public string HostMigration(string preferredNewHostId = null)
        {
            if (string.IsNullOrEmpty(CurrentLobbyId) ||
                !_lobbiesById.TryGetValue(CurrentLobbyId, out MutableLobby lobby))
            {
                return null;
            }

            SetConnectionState(TransportConnectionState.MigratingHost);

            LobbyMember nextHost = null;
            if (!string.IsNullOrWhiteSpace(preferredNewHostId))
            {
                LobbyMember preferred = FindMember(lobby, preferredNewHostId);
                if (preferred != null && preferred.IsConnected)
                {
                    nextHost = preferred;
                }
            }

            if (nextHost == null)
            {
                for (int i = 0; i < lobby.Members.Count; i++)
                {
                    LobbyMember candidate = lobby.Members[i];
                    if (!candidate.IsConnected)
                    {
                        continue;
                    }

                    if (nextHost == null || IsBetterHostCandidate(candidate, nextHost))
                    {
                        nextHost = candidate;
                    }
                }
            }

            for (int i = 0; i < lobby.Members.Count; i++)
            {
                lobby.Members[i].IsHost = false;
            }

            if (nextHost == null)
            {
                lobby.HostPlayerId = null;
                CurrentHostId = null;
                SetConnectionState(TransportConnectionState.Disconnected);
                OnLobbyUpdated?.Invoke(BuildSnapshot(lobby));
                return null;
            }

            nextHost.IsHost = true;
            lobby.HostPlayerId = nextHost.PlayerId;
            CurrentHostId = nextHost.PlayerId;

            LobbyMember localMember = string.IsNullOrEmpty(LocalPlayerId) ? null : FindMember(lobby, LocalPlayerId);
            if (localMember != null && localMember.IsConnected)
            {
                SetConnectionState(TransportConnectionState.Connected);
            }
            else
            {
                SetConnectionState(TransportConnectionState.Disconnected);
            }

            OnHostMigrated?.Invoke(nextHost.PlayerId);
            OnLobbyUpdated?.Invoke(BuildSnapshot(lobby));
            return nextHost.PlayerId;
        }

        public LobbyInfo GetCurrentLobby()
        {
            if (string.IsNullOrEmpty(CurrentLobbyId) ||
                !_lobbiesById.TryGetValue(CurrentLobbyId, out MutableLobby lobby))
            {
                return null;
            }

            return BuildSnapshot(lobby);
        }

        private void DispatchMessage(
            string senderPlayerId,
            string targetPlayerId,
            string payloadType,
            string payload,
            bool reliable)
        {
            if (ConnectionState == TransportConnectionState.Disconnected || string.IsNullOrEmpty(CurrentLobbyId))
            {
                throw new InvalidOperationException("Cannot send transport messages while disconnected from a lobby.");
            }

            if (!_lobbiesById.TryGetValue(CurrentLobbyId, out MutableLobby lobby))
            {
                throw new InvalidOperationException("Current lobby no longer exists.");
            }

            LobbyMember sender = FindMember(lobby, senderPlayerId);
            if (sender == null || !sender.IsConnected)
            {
                throw new InvalidOperationException($"Sender '{senderPlayerId}' is not connected to lobby '{lobby.LobbyId}'.");
            }

            if (!string.IsNullOrEmpty(targetPlayerId))
            {
                LobbyMember target = FindMember(lobby, targetPlayerId);
                if (target == null || !target.IsConnected)
                {
                    return;
                }
            }

            var message = new TransportMessage(
                _nextMessageId++,
                senderPlayerId,
                targetPlayerId,
                payloadType ?? string.Empty,
                payload ?? string.Empty,
                reliable,
                CurrentTimeSec);

            _messageHistory.Add(message);
            OnMessageReceived?.Invoke(message);
        }

        private MutableLobby ResolveLobbyOrThrow(string lobbyIdOrCode)
        {
            if (string.IsNullOrWhiteSpace(lobbyIdOrCode))
            {
                throw new ArgumentException("Lobby ID or code cannot be empty.", nameof(lobbyIdOrCode));
            }

            if (_lobbiesById.TryGetValue(lobbyIdOrCode, out MutableLobby byId))
            {
                return byId;
            }

            if (_lobbyIdByCode.TryGetValue(lobbyIdOrCode, out string resolvedId) &&
                _lobbiesById.TryGetValue(resolvedId, out MutableLobby byCode))
            {
                return byCode;
            }

            throw new KeyNotFoundException($"Lobby '{lobbyIdOrCode}' was not found.");
        }

        private static bool IsBetterHostCandidate(LobbyMember candidate, LobbyMember currentBest)
        {
            if (candidate.PingMs != currentBest.PingMs)
            {
                return candidate.PingMs < currentBest.PingMs;
            }

            int timeCmp = candidate.JoinedAtSec.CompareTo(currentBest.JoinedAtSec);
            if (timeCmp != 0)
            {
                return timeCmp < 0;
            }

            return string.CompareOrdinal(candidate.PlayerId, currentBest.PlayerId) < 0;
        }

        private static LobbyMember FindMember(MutableLobby lobby, string playerId)
        {
            for (int i = 0; i < lobby.Members.Count; i++)
            {
                if (string.Equals(lobby.Members[i].PlayerId, playerId, StringComparison.Ordinal))
                {
                    return lobby.Members[i];
                }
            }

            return null;
        }

        private static int CountConnectedMembers(MutableLobby lobby)
        {
            int count = 0;
            for (int i = 0; i < lobby.Members.Count; i++)
            {
                if (lobby.Members[i].IsConnected)
                {
                    count++;
                }
            }

            return count;
        }

        private static LobbyInfo BuildSnapshot(MutableLobby lobby)
        {
            var membersCopy = new List<LobbyMember>(lobby.Members.Count);
            for (int i = 0; i < lobby.Members.Count; i++)
            {
                membersCopy.Add(lobby.Members[i].Clone());
            }

            return new LobbyInfo(
                lobby.LobbyId,
                lobby.LobbyCode,
                lobby.RelayJoinCode,
                lobby.HostPlayerId,
                lobby.MaxPlayers,
                lobby.IsPrivate,
                lobby.Region,
                lobby.CreatedAtSec,
                membersCopy);
        }

        private void SetConnectionState(TransportConnectionState nextState)
        {
            if (ConnectionState == nextState)
            {
                return;
            }

            ConnectionState = nextState;
            OnConnectionStateChanged?.Invoke(nextState);
        }
    }
}
