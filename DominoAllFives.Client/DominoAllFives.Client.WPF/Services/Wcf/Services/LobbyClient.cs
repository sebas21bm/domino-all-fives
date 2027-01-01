using System;
using System.ServiceModel;
using System.Threading;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services.Wcf.Callbacks;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using LobbyService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    public sealed class LobbyClient : ILobbyClient
    {
        private static readonly TimeSpan lobbyCallbackTimeout = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan renewalTimeout = TimeSpan.FromSeconds(5);

        private readonly PlayerSession _playerSession;
        private readonly string _sessionKey;
        private readonly LobbyOperations _operations = new LobbyOperations();
        private readonly object _callbackLock = new object();
        private readonly Func<LobbyCallbackHandler, LobbyServiceClient> _clientFactory;
        private readonly ManualResetEventSlim _lobbyChangedSignal =
            new ManualResetEventSlim(false);
        private LobbyServiceClient _client;
        private LobbyCallbackHandler _callback;
        private bool _disposed;

        public CommunicationState State
        {
            get
            {
                return _client?.State ?? CommunicationState.Closed;
            }
        }

        public Lobby CurrentLobby { get; private set; }

        public bool IsActive
        {
            get
            {
                return _client != null && CurrentLobby != null && !WasClosed;
            }
        }

        public bool WasCreatedByThisClient { get; private set; }
        public bool WasClosed { get; private set; }
        public bool? ExpulsionBan { get; private set; }
        public int ProvisionalMatchId { get; private set; }
        internal bool HasSession
        {
            get
            {
                return !string.IsNullOrWhiteSpace(_sessionKey);
            }
        }

        public LobbyClient(
            PlayerSession playerSession) : this(
            playerSession,
            CreateClient)
        {
        }

        internal LobbyClient(
            PlayerSession playerSession,
            Func<LobbyCallbackHandler, LobbyServiceClient> clientFactory)
        {
            _playerSession = playerSession ?? throw new ArgumentNullException(
                nameof(playerSession));
            _sessionKey = playerSession.SessionKey;
            _clientFactory = clientFactory ?? throw new ArgumentNullException(
                nameof(clientFactory));
        }

        public event Action<Lobby> LobbyChanged;
        public event Action LobbyClosed;
        public event Action<bool> PlayerExpelled;
        public event Action<int> MatchStarted;
        public void CreateLobby(LobbySettings settings)
        {
            void Create(LobbyServiceClient client)
            {
                client.CreateLobby(settings);
            }

            EnterLobby(Create, true);
        }

        public void JoinLobby(string lobbyCode)
        {
            void Join(LobbyServiceClient client)
            {
                client.JoinLobby(lobbyCode);
            }

            EnterLobby(Join, false);
        }

        private void EnterLobby(Action<LobbyServiceClient> operation, bool isHost)
        {
            using (_operations.Enter())
            {
                EnsureNotDisposed();
                _lobbyChangedSignal.Reset();
                OpenConnection();
                bool completed = false;
                try
                {
                    operation(_client);
                    WaitForLobbyChanged();
                    WasCreatedByThisClient = isHost;
                    completed = true;
                }
                finally
                {
                    if (!completed)
                    {
                        ResetConnection();
                    }
                }
            }
        }

        public Lobby GetLobby(string lobbyCode)
        {
            using (_operations.Enter())
            {
                EnsureActive();
                return _client.GetLobby(lobbyCode);
            }
        }

        /// <summary>Restores the callback before requesting an authoritative snapshot.</summary>
        public bool RenewLobby(Lobby lobby, bool reconnect)
        {
            using (_operations.Enter())
            {
                if (_disposed || WasClosed || ProvisionalMatchId > 0
                    || _playerSession.SessionKey != _sessionKey
                    || CurrentLobby?.LobbyId != lobby.LobbyId)
                {
                    return true;
                }

                if (reconnect || State != CommunicationState.Opened)
                {
                    UnsubscribeCallbacks();
                    LobbyServiceClient previous = _client;
                    _client = null;
                    if (previous != null)
                    {
                        WcfChannelCleanup.Abort(previous);
                    }

                    OpenConnection();
                    reconnect = true;
                }

                return RenewConnection(lobby, reconnect);
            }
        }

        private bool RenewConnection(Lobby lobby, bool reconnect)
        {
            IClientChannel channel = _client.InnerChannel;
            TimeSpan previous = channel.OperationTimeout;
            try
            {
                channel.OperationTimeout = renewalTimeout;
                if (!_client.RenewLobby(lobby.LobbyId))
                {
                    return false;
                }

                if (!reconnect)
                {
                    return true;
                }

                Lobby snapshot = _client.GetLobby(lobby.LobbyCode);
                if (snapshot == null)
                {
                    throw new CommunicationException("Missing lobby snapshot.");
                }

                if (snapshot.LobbyId != lobby.LobbyId)
                {
                    return false;
                }

                OnLobbyChanged(_callback, snapshot);
                if (snapshot.State == LobbyState.InProgress && ProvisionalMatchId == 0)
                {
                    OnMatchStarted(_callback, snapshot.LobbyId);
                }

                return true;
            }
            finally
            {
                if (channel.State == CommunicationState.Opened)
                {
                    channel.OperationTimeout = previous;
                }
            }
        }

        public void LeaveLobby()
        {
            using (_operations.Enter())
            {
                EnsureNotDisposed();
                bool keepChannel = false;
                try
                {
                    if (IsActive)
                    {
                        _client.LeaveLobby();
                    }
                }
                catch (FaultException<LobbyIssue> ex) when (ex.Detail == LobbyIssue.LobbyUnavailable
                    || ex.Detail == LobbyIssue.PlayerNotInLobby)
                {
                    keepChannel = true;
                    throw;
                }
                finally
                {
                    if (!keepChannel)
                    {
                        ResetConnection();
                    }
                }
            }
        }

        public void KickPlayer(int lobbyId, int targetPlayerId)
        {
            using (_operations.Enter())
            {
                EnsureActive();
                _client.KickPlayer(lobbyId, targetPlayerId);
            }
        }

        public void StartMatch()
        {
            using (_operations.Enter())
            {
                EnsureActive();
                _client.StartMatch();
            }
        }

        public void CloseLobby()
        {
            using (_operations.Enter())
            {
                EnsureActive();
                try
                {
                    _client.CloseLobby();
                }
                finally
                {
                    ResetConnection();
                }
            }
        }

        public void Reset()
        {
            using (_operations.Enter())
            {
                ResetConnection();
            }
        }

        private void ResetConnection()
        {
            UnsubscribeCallbacks();
            LobbyServiceClient client = _client;
            _client = null;
            CurrentLobby = null;
            WasCreatedByThisClient = false;
            WasClosed = false;
            ExpulsionBan = null;
            ProvisionalMatchId = 0;
            if (client != null)
            {
                WcfChannelCleanup.Close(client);
            }
        }

        public void Dispose()
        {
            DisposeConnection(true);
        }

        internal void DisposeAfterSessionEnd()
        {
            DisposeConnection(false);
        }

        private void DisposeConnection(bool leave)
        {
            using (_operations.Enter())
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                try
                {
                    if (leave && IsActive)
                    {
                        _client.LeaveLobby();
                    }
                }
                finally
                {
                    ResetConnection();
                    _lobbyChangedSignal.Dispose();
                }
            }
        }

        private void OpenConnection()
        {
            EnsureNotDisposed();
            if (!HasSession || _playerSession.SessionKey != _sessionKey)
            {
                throw new InvalidOperationException("A server session is required.");
            }

            if (_client != null)
            {
                throw new InvalidOperationException("A lobby connection is already open.");
            }

            LobbyCallbackHandler callback = new LobbyCallbackHandler();
            LobbyServiceClient client = _clientFactory(callback);
            if (client == null)
            {
                throw new InvalidOperationException("Lobby client factory returned null.");
            }

            lock (_callbackLock)
            {
                ConfigureCallbacks(callback);
                _callback = callback;
            }

            _client = client;
            bool completed = false;
            try
            {
                _client.Open();
                _client.OpenLobbySession(_sessionKey);
                completed = true;
            }
            finally
            {
                if (!completed)
                {
                    UnsubscribeCallbacks();
                    WcfChannelCleanup.Abort(client);
                    _client = null;
                }
            }
        }

        private static LobbyServiceClient CreateClient(LobbyCallbackHandler callback)
        {
            return new LobbyServiceClient(
                new InstanceContext(callback),
                "LobbyEndpoint");
        }

        private void ConfigureCallbacks(LobbyCallbackHandler callback)
        {
            callback.LobbyChanged += OnLobbyChanged;
            callback.LobbyClosed += OnLobbyClosed;
            callback.PlayerExpelled += OnPlayerExpelled;
            callback.MatchStarted += OnMatchStarted;
        }

        private void UnsubscribeCallbacks()
        {
            lock (_callbackLock)
            {
                if (_callback == null)
                {
                    return;
                }

                _callback.LobbyChanged -= OnLobbyChanged;
                _callback.LobbyClosed -= OnLobbyClosed;
                _callback.PlayerExpelled -= OnPlayerExpelled;
                _callback.MatchStarted -= OnMatchStarted;
                _callback = null;
            }
        }

        private void EnsureActive()
        {
            EnsureNotDisposed();
            if (!IsActive)
            {
                throw new InvalidOperationException("No active lobby connection.");
            }
        }

        private void EnsureNotDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(LobbyClient));
            }
        }

        private void WaitForLobbyChanged()
        {
            if (!_lobbyChangedSignal.Wait(lobbyCallbackTimeout))
            {
                throw new TimeoutException("The lobby callback was not received in time.");
            }
        }

        private void OnLobbyChanged(LobbyCallbackHandler callback, Lobby lobby)
        {
            lock (_callbackLock)
            {
                if (!ReferenceEquals(_callback, callback))
                {
                    return;
                }

                CurrentLobby = lobby;
                _lobbyChangedSignal.Set();
            }

            LobbyChanged?.Invoke(lobby);
        }

        private void OnLobbyClosed(LobbyCallbackHandler callback)
        {
            lock (_callbackLock)
            {
                if (!ReferenceEquals(_callback, callback))
                {
                    return;
                }

                WasClosed = true;
            }

            LobbyClosed?.Invoke();
        }

        private void OnPlayerExpelled(LobbyCallbackHandler callback, bool isBanned)
        {
            lock (_callbackLock)
            {
                if (!ReferenceEquals(_callback, callback))
                {
                    return;
                }

                ExpulsionBan = isBanned;
                WasClosed = true;
            }

            PlayerExpelled?.Invoke(isBanned);
        }

        private void OnMatchStarted(LobbyCallbackHandler callback, int matchId)
        {
            lock (_callbackLock)
            {
                if (!ReferenceEquals(_callback, callback))
                {
                    return;
                }

                ProvisionalMatchId = matchId;
            }

            MatchStarted?.Invoke(matchId);
        }
    }
}
