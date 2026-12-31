using System;
using System.ServiceModel;
using System.Threading;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services.Wcf.Callbacks;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using LobbyService;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    public sealed class LobbyClient : ILobbyClient
    {
        private static readonly TimeSpan lobbyCallbackTimeout = TimeSpan.FromSeconds(10);
        private readonly PlayerSession _playerSession;
        private readonly string _sessionKey;
        private readonly object _operationLock = new object();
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
            lock (_operationLock)
            {
                OpenConnection();
                _lobbyChangedSignal.Reset();
                bool completed = false;
                try
                {
                    _client.CreateLobby(settings);
                    WaitForLobbyChanged();
                    WasCreatedByThisClient = true;
                    completed = true;
                }
                finally
                {
                    if (!completed)
                    {
                        Reset();
                    }
                }
            }
        }

        public void JoinLobby(string lobbyCode)
        {
            lock (_operationLock)
            {
                OpenConnection();
                _lobbyChangedSignal.Reset();
                bool completed = false;
                try
                {
                    _client.JoinLobby(lobbyCode);
                    WaitForLobbyChanged();
                    WasCreatedByThisClient = false;
                    completed = true;
                }
                finally
                {
                    if (!completed)
                    {
                        Reset();
                    }
                }
            }
        }

        public void SendLobbyInvitation(string recipientEmail)
        {
            lock (_operationLock)
            {
                EnsureActive();
                var channel = _client.InnerChannel;
                TimeSpan previous = channel.OperationTimeout;
                try
                {
                    channel.OperationTimeout = TimeSpan.FromSeconds(25);
                    _client.SendLobbyInvitation(recipientEmail);
                }
                finally
                {
                    if (channel.State == CommunicationState.Opened)
                    {
                        channel.OperationTimeout = previous;
                    }
                }
            }
        }

        public Lobby GetLobby(string lobbyCode)
        {
            lock (_operationLock)
            {
                EnsureActive();
                return _client.GetLobby(lobbyCode);
            }
        }

        /// <summary>Restores the callback before requesting an authoritative snapshot.</summary>
        public bool RenewLobby(Lobby lobby, bool reconnect)
        {
            lock (_operationLock)
            {
                if (_disposed || WasClosed || ProvisionalMatchId > 0 || _playerSession.SessionKey != _sessionKey)
                {
                    return true;
                }

                if (reconnect || State != CommunicationState.Opened)
                {
                    UnsubscribeCallbacks();
                    _client?.Abort();
                    _client = null;
                    OpenConnection();
                    reconnect = true;
                }

                var channel = _client.InnerChannel;
                TimeSpan previous = channel.OperationTimeout;
                try
                {
                    channel.OperationTimeout = TimeSpan.FromSeconds(5);
                    if (!_client.RenewLobby(lobby.LobbyId))
                    {
                        return false;
                    }

                    if (reconnect)
                    {
                        Lobby snapshot = _client.GetLobby(lobby.LobbyCode);
                        if (snapshot.LobbyId != lobby.LobbyId)
                        {
                            return false;
                        }

                        OnLobbyChanged(_callback, snapshot);
                        if (snapshot.State == LobbyState.InProgress && ProvisionalMatchId == 0)
                        {
                            OnMatchStarted(_callback, snapshot.LobbyId);
                        }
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
        }

        public void LeaveLobby()
        {
            lock (_operationLock)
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
                        Reset();
                    }
                }
            }
        }

        public void KickPlayer(int lobbyId, int targetPlayerId)
        {
            lock (_operationLock)
            {
                EnsureActive();
                _client.KickPlayer(lobbyId, targetPlayerId);
            }
        }

        public void StartMatch()
        {
            lock (_operationLock)
            {
                EnsureActive();
                _client.StartMatch();
            }
        }

        public void CloseLobby()
        {
            lock (_operationLock)
            {
                EnsureActive();
                try
                {
                    _client.CloseLobby();
                }
                finally
                {
                    Reset();
                }
            }
        }

        public void Reset()
        {
            lock (_operationLock)
            {
                UnsubscribeCallbacks();
                CloseConnection();
                CurrentLobby = null;
                WasCreatedByThisClient = false;
                WasClosed = false;
                ExpulsionBan = null;
                ProvisionalMatchId = 0;
            }
        }

        public void Dispose()
        {
            lock (_operationLock)
            {
                if (_disposed)
                {
                    return;
                }

                try
                {
                    if (IsActive)
                    {
                        LeaveLobby();
                    }
                    else
                    {
                        Reset();
                    }
                }
                finally
                {
                    _disposed = true;
                    _lobbyChangedSignal.Dispose();
                }
            }
        }

        internal void DisposeAfterSessionEnd()
        {
            lock (_operationLock)
            {
                if (_disposed)
                {
                    return;
                }

                try
                {
                    Reset();
                }
                finally
                {
                    _disposed = true;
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

            ConfigureCallbacks(callback);
            _callback = callback;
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
                    client.Abort();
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

        private void CloseConnection()
        {
            if (_client == null)
            {
                return;
            }

            try
            {
                if (_client.State == CommunicationState.Faulted)
                {
                    _client.Abort();
                }
                else
                {
                    _client.Close();
                }
            }
            catch (CommunicationException ex)
            {
                LoggerFactoryProvider.CreateLogger<LobbyClient>().LogWarning(
                    ex, "The WCF channel could not be closed cleanly.");
                _client.Abort();
            }
            catch (TimeoutException ex)
            {
                LoggerFactoryProvider.CreateLogger<LobbyClient>().LogWarning(
                    ex, "The WCF channel could not be closed cleanly.");
                _client.Abort();
            }
            finally
            {
                _client = null;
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
