using System;
using System.Collections.ObjectModel;
using System.ServiceModel;
using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.Threading;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels.Base;
using LobbyService;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.ViewModels
{
    public sealed class JoinGameViewModel : ViewModelBase
    {
        private readonly PlayerSession _playerSession;
        private readonly string _sessionKey;
        private IFrameNavigationService _navigation;
        private ILobbyClient _lobbyService;
        private IDialogService _dialogService;
        private SessionLifecycle _sessionLifecycle;
        private ILogger<JoinGameViewModel> _logger;
        private bool _isBusy;
        private string _roomCode = string.Empty;
        private bool _isJoinByCodeMode = true;
        private string _errorMessage = string.Empty;
        public bool IsJoinByCodeMode
        {
            get
            {
                return _isJoinByCodeMode;
            }

            set
            {
                SetProperty(ref _isJoinByCodeMode, value);
            }
        }

        public string RoomCode
        {
            get
            {
                return _roomCode;
            }

            set
            {
                if (SetProperty(ref _roomCode, value))
                {
                    JoinRoomCommand.RaiseCanExecuteChanged();
                }
            }
        }

        public string ErrorMessage
        {
            get
            {
                return _errorMessage;
            }

            private set
            {
                if (SetProperty(ref _errorMessage, value))
                {
                    OnPropertyChanged(nameof(HasError));
                }
            }
        }

        public bool HasError
        {
            get
            {
                return !string.IsNullOrEmpty(ErrorMessage);
            }
        }

        public bool CanSeeInvitations
        {
            get
            {
                return _playerSession.IsAuthenticated;
            }
        }

        public ObservableCollection<GameInvitationRecord> Invitations { get; } =
            new ObservableCollection<GameInvitationRecord>();
        public RelayCommand GoBackCommand { get; }
        public RelayCommand SwitchModeCommand { get; }
        public RelayCommand JoinRoomCommand { get; }
        public RelayCommand AcceptInvitationCommand { get; }

        public JoinGameViewModel(PlayerSession playerSession)
        {
            _playerSession = playerSession;
            _sessionKey = playerSession.SessionKey;
            GoBackCommand = new RelayCommand(GoBack, CanInteract);
            SwitchModeCommand = new RelayCommand(SwitchMode, CanSwitchMode);
            JoinRoomCommand = new RelayCommand(JoinRoom, CanJoinRoom);
            AcceptInvitationCommand = new RelayCommand(DoNothing, CannotExecute);
        }

        public void Initialize(
            IFrameNavigationService navigation,
            ILobbyClient lobbyService,
            IDialogService dialogService,
            ILogger<JoinGameViewModel> logger)
        {
            _navigation = navigation;
            _lobbyService = lobbyService;
            _dialogService = dialogService;
            _logger = logger;
            RaiseCommands();
        }

        internal void ConfigureSessionLifecycle(SessionLifecycle sessionLifecycle)
        {
            _sessionLifecycle = sessionLifecycle;
        }

        private void GoBack()
        {
            _navigation.GoBack();
        }

        private void SwitchMode()
        {
            if (CanSwitchMode())
            {
                IsJoinByCodeMode = !IsJoinByCodeMode;
            }
        }

        private bool CanSwitchMode()
        {
            return CanInteract() && CanSeeInvitations;
        }

        private void DoNothing()
        {
        }

        private bool CannotExecute()
        {
            return false;
        }

        private bool CanInteract()
        {
            return _lobbyService != null && !_isBusy;
        }

        private bool CanJoinRoom()
        {
            return CanInteract()
                && _sessionKey != null && _playerSession.SessionKey == _sessionKey;
        }

        private void JoinRoom()
        {
            if (!JoinRoomCommand.CanExecute(null))
            {
                return;
            }

            string code = (RoomCode ?? string.Empty).Trim().ToUpperInvariant();
            if (code.Length != 6)
            {
                Show(DialogType.Warning, code.Length == 0 ? "Lobby_msgEmptyCode" : "Lobby_msgCodeLength");
                return;
            }

            if (!Array.TrueForAll(code.ToCharArray(), Uri.IsHexDigit))
            {
                Show(DialogType.Warning, "Lobby_msgInvalidFormat");
                return;
            }
            ErrorMessage = string.Empty;
            SetBusy(true);
            BackgroundJob<string, bool> job =
                new BackgroundJob<string, bool>(
                JoinLobbyOnWorker,
                code,
                OnLobbyReady,
                OnLobbyFailed);
            BackgroundWork.Start(job);
        }

        private bool JoinLobbyOnWorker(string lobbyCode)
        {
            _lobbyService.JoinLobby(lobbyCode);
            return true;
        }

        private void HandleFailure(Exception error)
        {
            if (_sessionLifecycle?.HandleExpiredGuestSession(_sessionKey, error) == true)
            {
                return;
            }

            FaultException<LobbyIssue> lobbyFault = error as FaultException<LobbyIssue>;
            if (lobbyFault != null)
            {
                _logger.LogDebug(
                    lobbyFault, "Join lobby rejected: {LobbyIssue}.", lobbyFault.Detail);
                string key = GetLobbyFailureKey(lobbyFault.Detail);
                Show(DialogType.Warning, key);
                return;
            }

            _logger.LogError(error, "Lobby could not be joined.");
            bool connection = error is CommunicationException || error is TimeoutException;
            Show(
                DialogType.Error,
                connection
                ? "Global_msgConnectionError" : "Lobby_msgOperationFailed",
                connection
                ? "Global_msgConnectionErrorTitle" : "Global_msgDefaultErrorTitle");
        }

        private void Show(
            DialogType type,
            string message,
            string title =
            "Global_msgDefaultErrorTitle")
        {
            _dialogService.ShowDialog(
                new DialogRequest { Type = type, TitleKey = title, MessageKey = message });
        }

        private void SetBusy(bool value)
        {
            _isBusy = value;
            RaiseCommands();
        }

        private void RaiseCommands()
        {
            GoBackCommand.RaiseCanExecuteChanged();
            SwitchModeCommand.RaiseCanExecuteChanged();
            JoinRoomCommand.RaiseCanExecuteChanged();
        }

        private void OnLobbyReady(bool wasJoined, string state)
        {
            SetBusy(false);
            if (_playerSession.SessionKey == _sessionKey)
            {
                _navigation.NavigateTo<LobbyViewModel>();
            }
        }

        private void OnLobbyFailed(Exception error, string state)
        {
            SetBusy(false);
            if (_playerSession.SessionKey == _sessionKey)
            {
                HandleFailure(error);
            }
        }

        private static string GetLobbyFailureKey(LobbyIssue issue)
        {
            switch (issue)
            {
                case LobbyIssue.LobbyFull:
                    return "Lobby_msgFull";
                case LobbyIssue.AlreadyStarted:
                    return "Lobby_msgStarted";
                case LobbyIssue.PlayerExpelled:
                    return "MessageRooms_msgPreviouslyKicked";
            }

            if (issue == LobbyIssue.LobbyNotFound)
            {
                return "Lobby_msgNotFound";
            }

            return issue == LobbyIssue.PlayerAlreadyInLobby
                ? "Lobby_msgAlreadyJoined" : "Lobby_msgUnavailable";
        }
    }
}
