using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.ServiceModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Threading;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.Services.Wcf.Services;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFives.Rules;
using LobbyService;
using Microsoft.Extensions.Logging;
using ChatScope = ChatService.ChatScope;

namespace DominoAllFives.Client.WPF.ViewModels
{
    public sealed class LobbyViewModel : ViewModelBase, IDisposable
    {
        private static readonly TimeSpan connectionCheckInterval = TimeSpan.FromSeconds(5);

        private readonly PlayerSession _playerSession;
        private readonly string _sessionKey;
        private readonly DispatcherTimer _monitor =
            new DispatcherTimer
            {
                Interval = connectionCheckInterval
            };
        private IFrameNavigationService _navigation;
        private ILobbyClient _client;
        private IChatClient _chatClient;
        private ProfilePictureImageService _pictureService;
        private IDialogService _dialogService;
        private ILogger<LobbyViewModel> _logger;
        private SessionLifecycle _sessionLifecycle;
        private bool _isBusy;
        private bool _expelled;
        private bool _disposed;
        private bool _checking;
        private bool _reconnecting;
        private bool _viewingProfile;
        private int _pendingKickLobbyId;
        private int _pendingKickPlayerId;
        private string _roomCode = string.Empty;
        private bool _isHost;
        private bool _isModalVisible;
        private ViewModelBase _currentModal;
        private string _statusMessage = string.Empty;

        public ViewModelBase CurrentModal
        {
            get
            {
                return _currentModal;
            }

            set
            {
                SetProperty(ref _currentModal, value);
            }
        }

        public bool IsModalVisible
        {
            get
            {
                return _isModalVisible;
            }

            set
            {
                SetProperty(ref _isModalVisible, value);
            }
        }

        public string RoomCode
        {
            get
            {
                return _roomCode;
            }

            private set
            {
                SetProperty(ref _roomCode, value);
            }
        }

        public bool IsHost
        {
            get
            {
                return _isHost;
            }

            private set
            {
                SetProperty(ref _isHost, value);
            }
        }

        public string StatusMessage
        {
            get
            {
                return _statusMessage;
            }

            private set
            {
                SetProperty(ref _statusMessage, value);
            }
        }

        public ObservableCollection<LobbyPlayerRecord> Players { get; } =
            new ObservableCollection<LobbyPlayerRecord>();

        public ChatViewModel Chat { get; private set; }

        public bool ShowInvitations
        {
            get
            {
                return _playerSession.HasAccountSession;
            }
        }

        public bool CanViewProfiles
        {
            get
            {
                return _playerSession.HasAccountSession;
            }
        }

        public RelayCommand GoBackCommand { get; }
        public RelayCommand InviteByEmailCommand { get; }
        public RelayCommand StartGameCommand { get; }
        public RelayCommand ViewProfileCommand { get; }
        public RelayCommand KickPlayerCommand { get; }

        public LobbyViewModel(PlayerSession playerSession)
        {
            _logger = LoggerFactoryProvider.CreateLogger<LobbyViewModel>();
            _playerSession = playerSession;
            _sessionKey = playerSession.SessionKey;
            GoBackCommand = new RelayCommand(Leave, CanLeave);
            InviteByEmailCommand = new RelayCommand(OpenInvitationDialog, CanInviteByEmail);
            StartGameCommand = new RelayCommand(StartGame, CanStartGame);
            ViewProfileCommand = new RelayCommand(ViewPlayerProfile, CanViewPlayerProfile);
            KickPlayerCommand = new RelayCommand(ConfirmKick, CanKick);
        }

        public void Initialize(
            IFrameNavigationService navigation,
            ILobbyClient lobbyService,
            ProfilePictureImageService pictureService,
            IDialogService dialogService)
        {
            _navigation = navigation;
            _client = lobbyService;
            _pictureService = pictureService;
            _dialogService = dialogService;
            if (_client.CurrentLobby == null)
            {
                throw new InvalidOperationException("No active lobby session.");
            }

            _client.LobbyChanged += OnLobbyChanged;
            _client.LobbyClosed += OnLobbyClosed;
            _client.PlayerExpelled += OnPlayerExpelled;
            _client.MatchStarted += OnMatchStarted;
            ApplyLobby(_client.CurrentLobby);
            _monitor.Tick += CheckConnection;
            _monitor.Start();

            if (_playerSession.HasAccountSession)
            {
                IChatClient chatClient = _chatClient;
                if (chatClient == null)
                {
                    chatClient = new ChatClient();
                }

                Chat = new ChatViewModel(
                    ChatScope.Lobby,
                    _client.CurrentLobby.LobbyId,
                    _playerSession,
                    chatClient);
                OnPropertyChanged(nameof(Chat));
                Chat.Initialize();
            }

            if (_client.ExpulsionBan is bool banned)
            {
                Application.Current.Dispatcher.BeginInvoke(
                    new Action<bool>(HandleExpulsion),
                    banned);
            }
            else if (_client.WasClosed)
            {
                OnLobbyClosed();
            }
            else if (_client.ProvisionalMatchId > 0)
            {
                OnMatchStarted(_client.ProvisionalMatchId);
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _monitor.Stop();
            _monitor.Tick -= CheckConnection;
            if (_sessionLifecycle != null && _sessionLifecycle.LobbySessionKey == _sessionKey)
            {
                _sessionLifecycle.LobbySessionKey = null;
            }

            if (_client != null)
            {
                _client.LobbyChanged -= OnLobbyChanged;
                _client.LobbyClosed -= OnLobbyClosed;
                _client.PlayerExpelled -= OnPlayerExpelled;
                _client.MatchStarted -= OnMatchStarted;
            }

            Chat?.Dispose();
        }

        public void ConfigureLogger(ILogger<LobbyViewModel> logger)
        {
            _logger = logger;
        }

        internal void ConfigureSessionLifecycle(SessionLifecycle sessionLifecycle)
        {
            _sessionLifecycle = sessionLifecycle;
            if (_sessionLifecycle != null)
            {
                _sessionLifecycle.LobbySessionKey = _sessionKey;
            }
        }

        internal void ConfigureChatClient(IChatClient chatClient)
        {
            _chatClient = chatClient;
        }

        internal void ReturnFromProfile()
        {
            _viewingProfile = false;
            ViewProfileCommand.RaiseCanExecuteChanged();
        }

        private static void Dispatch(Action action)
        {
            if (Application.Current.Dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                Application.Current.Dispatcher.BeginInvoke(action);
            }
        }

        private static void Dispatch<T>(Action<T> action, T argument)
        {
            Dispatcher dispatcher = Application.Current.Dispatcher;
            if (dispatcher.CheckAccess())
            {
                action(argument);
            }
            else
            {
                dispatcher.BeginInvoke(action, argument);
            }
        }

        private bool CanKick(object parameter)
        {
            return CanInviteByEmail()
                && parameter is LobbyPlayerRecord player
                && !player.IsCurrentPlayer
                && Players.Contains(player);
        }

        private void ConfirmKick(object parameter)
        {
            if (!CanKick(parameter) || !(parameter is LobbyPlayerRecord player))
            {
                return;
            }

            _pendingKickLobbyId = _client.CurrentLobby.LobbyId;
            _pendingKickPlayerId = player.PlayerId;
            SetBusy(true);
            _dialogService.ShowDialog(new DialogRequest
            {
                Type = DialogType.Confirmation,
                TitleKey = "Lobby_btnKick",
                MessageKey = "Lobby_msgConfirmKick",
                MessageArguments = new object[] { player.Username },
                OnAccept = AcceptKick,
                OnCancel = CancelKick
            });
        }

        private void AcceptKick()
        {
            if (_disposed || _expelled)
            {
                return;
            }

            Tuple<int, int> expulsionTarget = Tuple.Create(
                _pendingKickLobbyId,
                _pendingKickPlayerId);
            BackgroundJob<Tuple<int, int>, bool> job = new BackgroundJob<Tuple<int, int>, bool>(
                KickPlayerOnWorker,
                expulsionTarget,
                OnKickCompleted,
                OnKickFailed);
            BackgroundWork.Start(job);
        }

        private void CancelKick()
        {
            SetBusy(false);
        }

        private bool KickPlayerOnWorker(Tuple<int, int> expulsionTarget)
        {
            _client.KickPlayer(expulsionTarget.Item1, expulsionTarget.Item2);
            return true;
        }

        private void OnKickCompleted(bool result, Tuple<int, int> expulsionTarget)
        {
            SetBusy(false);
        }

        private void OnKickFailed(Exception error, Tuple<int, int> expulsionTarget)
        {
            SetBusy(false);
            HandleOperationFailure(error, "Lobby_msgKickFailed");
        }

        private void OnPlayerExpelled(bool banned)
        {
            Dispatch(HandleExpulsion, banned);
        }

        private void HandleExpulsion(bool banned)
        {
            if (_disposed || _expelled || _playerSession.SessionKey != _sessionKey)
            {
                return;
            }

            _expelled = true;
            if (banned)
            {
                _sessionLifecycle.EndSession(_sessionKey, "Lobby_msgBanned");
                return;
            }

            SetBusy(true);
            BackgroundJob<object, bool> job = new BackgroundJob<object, bool>(
                ResetLobbyOnWorker,
                null,
                OnExpulsionResetCompleted,
                OnExpulsionResetFailed);
            BackgroundWork.Start(job);
        }

        private void OnExpulsionResetCompleted(bool result, object state)
        {
            ReturnAfterExpulsion();
        }

        private void OnExpulsionResetFailed(Exception error, object state)
        {
            _logger.LogWarning(error, "The lobby channel could not be reset after expulsion.");
            ReturnAfterExpulsion();
        }

        private void ReturnAfterExpulsion()
        {
            if (_disposed || _playerSession.SessionKey != _sessionKey)
            {
                return;
            }

            _navigation.NavigateAsRoot<MainMenuViewModel>();
            _dialogService.ShowDialog(new DialogRequest
            {
                Type = DialogType.Warning,
                TitleKey = "Lobby_btnKick",
                MessageKey = "Lobby_msgExpelled"
            });
        }

        private bool CanViewPlayerProfile(object parameter)
        {
            return !_disposed
                && !_isBusy
                && !_viewingProfile
                && _playerSession.HasAccountSession
                && _playerSession.SessionKey == _sessionKey
                && parameter is LobbyPlayerRecord player
                && player.PlayerId > 0
                && !player.IsCurrentPlayer;
        }

        private void ViewPlayerProfile(object parameter)
        {
            if (CanViewPlayerProfile(parameter) && parameter is LobbyPlayerRecord player)
            {
                _viewingProfile = true;
                _navigation.NavigateTo<PlayerProfileViewModel>(player.PlayerId);
            }
        }

        private void CheckConnection(object sender, EventArgs args)
        {
            Lobby lobby = _client.CurrentLobby;
            if (_disposed || _isBusy || _checking || _client.WasClosed || lobby == null
                || _client.ProvisionalMatchId > 0 || _playerSession.SessionKey != _sessionKey)
            {
                return;
            }

            _checking = true;
            Tuple<Lobby, bool> request = Tuple.Create(lobby, _reconnecting);
            BackgroundJob<Tuple<Lobby, bool>, bool> job =
                new BackgroundJob<Tuple<Lobby, bool>, bool>(
                    RenewLobbyOnWorker,
                    request,
                    CompleteCheck,
                    FailCheck);
            BackgroundWork.Start(job);
        }

        private bool RenewLobbyOnWorker(Tuple<Lobby, bool> request)
        {
            return _client.RenewLobby(request.Item1, request.Item2);
        }

        private bool IgnoreCheck()
        {
            _checking = false;
            return _disposed || _isBusy || _client.WasClosed || _client.ProvisionalMatchId > 0
                || _playerSession.SessionKey != _sessionKey;
        }

        private void CompleteCheck(bool retained, Tuple<Lobby, bool> request)
        {
            if (IgnoreCheck())
            {
                return;
            }

            if (!retained)
            {
                _monitor.Stop();
                SetBusy(true);
                BackgroundJob<object, bool> job = new BackgroundJob<object, bool>(
                    ResetLobbyOnWorker,
                    null,
                    OnReservationLossResetCompleted,
                    OnReservationLossResetFailed);
                BackgroundWork.Start(job);
                return;
            }

            bool reconnected = _reconnecting;
            if (_reconnecting)
            {
                _reconnecting = false;
                ApplyLobby(_client.CurrentLobby);
            }

            Chat?.RecoverConnection(reconnected);
        }

        private void OnReservationLossResetCompleted(bool result, object state)
        {
            ReturnAfterReservationLoss();
        }

        private void OnReservationLossResetFailed(Exception error, object state)
        {
            _logger.LogWarning(error, "Unable to reset the expired lobby channel.");
            ReturnAfterReservationLoss();
        }

        private void ReturnAfterReservationLoss()
        {
            if (_disposed || _playerSession.SessionKey != _sessionKey)
            {
                return;
            }

            _navigation.NavigateAsRoot<MainMenuViewModel>();
            _dialogService.ShowDialog(new DialogRequest
            {
                Type = DialogType.Warning,
                TitleKey = "Global_msgConnectionErrorTitle",
                MessageKey = "Lobby_msgReservationLost"
            });
        }

        private void FailCheck(Exception error, Tuple<Lobby, bool> request)
        {
            if (IgnoreCheck())
            {
                return;
            }

            if (error is FaultException<AccessIssue> access
                && access.Detail == AccessIssue.SessionRequired)
            {
                _monitor.Stop();
                _sessionLifecycle.EndSession(_sessionKey, "Lobby_msgSessionLost");
                return;
            }

            if (error is FaultException<LobbyIssue>)
            {
                CompleteCheck(false, request);
                return;
            }

            if (!_reconnecting)
            {
                _logger.LogWarning(error, "Lobby connection interrupted.");
                _reconnecting = true;
                StatusMessage = LanguageManager.Instance["Lobby_msgReconnecting"];
                RaiseCommands();
            }
        }

        private bool CanLeave()
        {
            return !_isBusy && !_disposed;
        }

        private bool CanStartGame()
        {
            return !_isBusy
                && !_disposed
                && !_reconnecting
                && IsHost
                && Players.Count >= MatchRules.MinimumPlayers
                && !Players.Any(player => player.IsDisconnected)
                && _client?.CurrentLobby?.State == LobbyState.Waiting;
        }

        private bool CanInviteByEmail()
        {
            return !_isBusy
                && !_disposed
                && _playerSession.IsAuthenticated
                && IsHost
                && _client?.CurrentLobby?.State == LobbyState.Waiting;
        }

        private void OpenInvitationDialog()
        {
            if (!CanInviteByEmail())
            {
                return;
            }

            CurrentModal = new InviteByEmailViewModel(CloseInvitationDialog, SendInvitation);
            IsModalVisible = true;
        }

        private void CloseInvitationDialog()
        {
            CurrentModal = null;
            IsModalVisible = false;
        }

        private void SendInvitation(string recipientEmail)
        {
            SetBusy(true);
            InviteByEmailViewModel modal = (InviteByEmailViewModel)CurrentModal;
            modal.SetStatus("InviteByEmail_msgSending");
            BackgroundJob<string, bool> job = new BackgroundJob<string, bool>(
                SendInvitationOnWorker,
                recipientEmail,
                OnInvitationSent,
                OnInvitationSendFailed);
            BackgroundWork.Start(job);
        }

        private bool SendInvitationOnWorker(string recipientEmail)
        {
            _client.SendLobbyInvitation(recipientEmail);
            return true;
        }

        private void OnInvitationSent(bool sent, string recipientEmail)
        {
            if (!_disposed && CurrentModal is InviteByEmailViewModel modal)
            {
                modal.RecipientEmail = string.Empty;
                modal.SetStatus("InviteByEmail_msgSent");
                SetBusy(false);
            }
        }

        private void OnInvitationSendFailed(Exception error, string recipientEmail)
        {
            _logger.LogWarning(
                "The lobby invitation operation failed ({ErrorType}).",
                error.GetType().Name);
            if (!_disposed && CurrentModal is InviteByEmailViewModel modal)
            {
                modal.SetStatus("InviteByEmail_msgSendFailed");
                SetBusy(false);
            }
        }

        private void OnLobbyChanged(Lobby lobby)
        {
            Dispatch(ApplyLobbyUpdate, lobby);
        }

        private void OnLobbyClosed()
        {
            Dispatch(HandleLobbyClosedOnUi);
        }

        private void OnMatchStarted(int matchId)
        {
            Dispatch(HandleMatchStartedOnUi, matchId);
        }

        private void ApplyLobbyUpdate(Lobby lobby)
        {
            if (_disposed)
            {
                return;
            }

            ApplyLobby(_client.CurrentLobby ?? lobby);
        }

        private void HandleLobbyClosedOnUi()
        {
            if (_disposed)
            {
                return;
            }

            StatusMessage = string.Empty;
            _dialogService.ShowDialog(new DialogRequest
            {
                Type = DialogType.Information,
                TitleKey = "Global_msgDefaultErrorTitle",
                MessageKey = "Lobby_msgClosed"
            });
            SetBusy(true);
            BackgroundJob<object, bool> job = new BackgroundJob<object, bool>(
                ResetLobbyOnWorker,
                null,
                OnLeaveLobbyCompleted,
                OnLeaveLobbyFailed);
            BackgroundWork.Start(job);
        }

        private void HandleMatchStartedOnUi(int matchId)
        {
            if (_disposed)
            {
                return;
            }

            Lobby lobby = _client.CurrentLobby;
            MatchPlayerDirectory players = CreateMatchPlayers(lobby);
            MatchNavigation context = new MatchNavigation(
                matchId,
                lobby.Settings.TargetPoints,
                _playerSession,
                players);
            Dispose();
            BackgroundJob<MatchNavigation, bool> job = new BackgroundJob<MatchNavigation, bool>(
                ResetLobbyForMatch,
                context,
                OnMatchReady,
                OnMatchResetFailed);
            BackgroundWork.Start(job);
        }

        private MatchPlayerDirectory CreateMatchPlayers(Lobby lobby)
        {
            Dictionary<int, string> playerNames = new Dictionary<int, string>();
            foreach (Player participant in lobby.Participants)
            {
                playerNames.Add(participant.PlayerId, participant.Username);
            }

            Dictionary<int, ImageSource> playerAvatars = new Dictionary<int, ImageSource>();
            foreach (LobbyPlayerRecord player in Players)
            {
                playerAvatars.Add(player.PlayerId, player.AvatarImage);
            }

            return new MatchPlayerDirectory(playerNames, playerAvatars);
        }

        private bool ResetLobbyOnWorker(object state)
        {
            _client.Reset();
            return true;
        }

        private bool ResetLobbyForMatch(MatchNavigation context)
        {
            return ResetLobbyOnWorker(null);
        }

        private void OnMatchReady(bool result, MatchNavigation context)
        {
            if (_playerSession.SessionKey == _sessionKey)
            {
                _navigation.NavigateTo<MatchViewModel>(context);
            }
        }

        private void OnMatchResetFailed(Exception ex, MatchNavigation context)
        {
            _logger.LogError(ex, "The lobby channel could not be reset before the match.");
            OnMatchReady(false, context);
        }

        private void ApplyLobby(Lobby lobby)
        {
            if (lobby == null)
            {
                return;
            }

            RoomCode = lobby.LobbyCode;
            Players.Clear();
            if (lobby.Participants != null)
            {
                foreach (Player player in lobby.Participants)
                {
                    Players.Add(new LobbyPlayerRecord(
                        player,
                        _pictureService.GetParticipantPicture(player.Picture?.ImageData),
                        lobby.Host?.PlayerId,
                        _playerSession.ParticipationId));
                }
            }

            IsHost = lobby.Host != null && _playerSession.PlayerId == lobby.Host.PlayerId;
            if (!_reconnecting)
            {
                StatusMessage = IsHost && Players.Any(player => player.IsDisconnected)
                    ? LanguageManager.Instance["Lobby_msgWaitingForPlayer"]
                    : string.Empty;
            }

            RaiseCommands();
        }

        private void StartGame()
        {
            if (!StartGameCommand.CanExecute(null))
            {
                return;
            }

            SetBusy(true);
            BackgroundJob<object, bool> job = new BackgroundJob<object, bool>(
                StartMatchOnWorker,
                null,
                OnStartMatchCompleted,
                OnStartMatchFailed);
            BackgroundWork.Start(job);
        }

        private void Leave()
        {
            if (_isBusy || _disposed)
            {
                return;
            }

            SetBusy(true);
            BackgroundJob<object, bool> job = new BackgroundJob<object, bool>(
                LeaveLobbyOnWorker,
                null,
                OnLeaveLobbyCompleted,
                OnLeaveLobbyFailed);
            BackgroundWork.Start(job);
        }

        private bool StartMatchOnWorker(object state)
        {
            _client.StartMatch();
            return true;
        }

        private void OnStartMatchCompleted(bool result, object state)
        {
            SetBusy(false);
        }

        private void OnStartMatchFailed(Exception error, object state)
        {
            SetBusy(false);
            HandleOperationFailure(
                error,
                error is FaultException<LobbyIssue>
                    ? "Lobby_msgCannotStart"
                    : "Lobby_msgStartServerFailure");
        }

        private bool LeaveLobbyOnWorker(object state)
        {
            _client.LeaveLobby();
            return true;
        }

        private void OnLeaveLobbyCompleted(bool result, object state)
        {
            SetBusy(false);
            NavigateBackIfAvailable();
        }

        private void OnLeaveLobbyFailed(Exception error, object state)
        {
            SetBusy(false);
            if (_sessionLifecycle?.HandleExpiredGuestSession(_sessionKey, error) == true)
            {
                return;
            }

            _logger.LogError(error, "Lobby could not be left cleanly.");
            if (error is FaultException<LobbyIssue> fault
                && (fault.Detail == LobbyIssue.LobbyUnavailable
                    || fault.Detail == LobbyIssue.PlayerNotInLobby))
            {
                if (!_client.WasClosed)
                {
                    HandleOperationFailure(error, "Lobby_msgOperationFailed");
                }

                return;
            }

            NavigateBackIfAvailable();
        }

        private void NavigateBackIfAvailable()
        {
            if (_disposed)
            {
                return;
            }

            if (_viewingProfile)
            {
                _navigation.NavigateAsRoot<MainMenuViewModel>();
            }
            else
            {
                _navigation.GoBack();
            }
        }

        private void HandleOperationFailure(Exception error, string messageKey = null)
        {
            if (_disposed)
            {
                return;
            }

            _logger.LogError(error, "Lobby operation failed.");
            string key = messageKey ?? (error is FaultException<LobbyIssue>
                ? "Lobby_msgCannotStart"
                : "Lobby_msgOperationFailed");
            _dialogService.ShowDialog(new DialogRequest
            {
                Type = DialogType.Warning,
                TitleKey = "Global_msgDefaultErrorTitle",
                MessageKey = key
            });
        }

        private void SetBusy(bool value)
        {
            _isBusy = value;
            (CurrentModal as InviteByEmailViewModel)?.SetBusy(value);
            RaiseCommands();
        }

        private void RaiseCommands()
        {
            GoBackCommand.RaiseCanExecuteChanged();
            StartGameCommand.RaiseCanExecuteChanged();
            InviteByEmailCommand.RaiseCanExecuteChanged();
            ViewProfileCommand.RaiseCanExecuteChanged();
            KickPlayerCommand.RaiseCanExecuteChanged();
        }
    }
}