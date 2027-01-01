using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ServiceModel;
using System.Windows.Media.Imaging;

using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Threading;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.Services.Wcf.Services;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFivesService;
using LobbyService;
using Microsoft.Extensions.Logging;
using LobbyIssue = LobbyService.LobbyIssue;

namespace DominoAllFives.Client.WPF.ViewModels
{
    public sealed class JoinGameViewModel : ViewModelBase
    {
        private const int LobbyCodeLength = 6;

        private readonly PlayerSession _playerSession;
        private readonly string _sessionKey;
        private IFrameNavigationService _navigation;
        private ILobbyClient _lobbyService;
        private IInvitationClient _invitationClient;
        private ProfilePictureImageService _pictureService;
        private IDialogService _dialogService;
        private SessionLifecycle _sessionLifecycle;
        private ILogger<JoinGameViewModel> _logger;
        private BackgroundJob<string, List<LobbyInvitation>> _loadInvitationsJob;
        private BitmapImage _defaultAvatar;
        private bool _isBusy;
        private bool _isLoadingInvitations;
        private string _roomCode = string.Empty;
        private bool _isJoinByCodeMode = true;
        private string _errorMessage = string.Empty;
        private string _invitationsStatusMessage = string.Empty;

        public bool IsJoinByCodeMode
        {
            get
            {
                return _isJoinByCodeMode;
            }

            set
            {
                if (SetProperty(ref _isJoinByCodeMode, value))
                {
                    RaiseCommands();
                }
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

        public string InvitationsStatusMessage
        {
            get
            {
                return _invitationsStatusMessage;
            }

            private set
            {
                SetProperty(ref _invitationsStatusMessage, value);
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
        public RelayCommand RefreshInvitationsCommand { get; }
        public RelayCommand AcceptInvitationCommand { get; }

        public JoinGameViewModel(PlayerSession playerSession)
        {
            _playerSession = playerSession;
            _sessionKey = playerSession.SessionKey;
            GoBackCommand = new RelayCommand(GoBack, CanInteract);
            SwitchModeCommand = new RelayCommand(SwitchMode, CanSwitchMode);
            JoinRoomCommand = new RelayCommand(JoinRoom, CanJoinRoom);
            RefreshInvitationsCommand = new RelayCommand(LoadInvitations, CanLoadInvitations);
            AcceptInvitationCommand = new RelayCommand(AcceptInvitation, CanAcceptInvitation);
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

        internal void ConfigureInvitations(
            IInvitationClient invitationClient,
            ProfilePictureImageService pictureService)
        {
            _invitationClient = invitationClient;
            _pictureService = pictureService;
            RaiseCommands();
        }

        private void GoBack()
        {
            CancelInvitationLoad();
            _navigation.GoBack();
        }

        private void CancelInvitationLoad()
        {
            _loadInvitationsJob?.Cancel();
            _loadInvitationsJob = null;
            _isLoadingInvitations = false;
            InvitationsStatusMessage = string.Empty;
        }

        private void SwitchMode()
        {
            if (!CanSwitchMode())
            {
                return;
            }

            IsJoinByCodeMode = !IsJoinByCodeMode;
            if (IsJoinByCodeMode)
            {
                CancelInvitationLoad();
            }
            else
            {
                LoadInvitations();
            }
        }

        private bool CanSwitchMode()
        {
            return CanInteract() && CanSeeInvitations;
        }

        private bool CanLoadInvitations()
        {
            return CanInteract()
                && CanSeeInvitations
                && !IsJoinByCodeMode
                && !_isLoadingInvitations
                && _sessionKey != null
                && _playerSession.SessionKey == _sessionKey;
        }

        private void LoadInvitations()
        {
            if (!CanLoadInvitations())
            {
                return;
            }

            _isLoadingInvitations = true;
            InvitationsStatusMessage = LanguageManager.Instance["Friends_lblLoading"];
            RaiseCommands();
            _loadInvitationsJob = new BackgroundJob<string, List<LobbyInvitation>>(
                LoadInvitationsOnWorker,
                _sessionKey,
                OnInvitationsLoaded,
                OnInvitationsLoadFailed);
            BackgroundWork.Start(_loadInvitationsJob);
        }

        private List<LobbyInvitation> LoadInvitationsOnWorker(string sessionKey)
        {
            IInvitationClient client = _invitationClient;
            if (client == null)
            {
                client = new InvitationClient();
            }

            List<LobbyInvitation> invitations = client.GetPendingLobbyInvitations(sessionKey)
                ?? throw new InvalidOperationException();
            foreach (LobbyInvitation invitation in invitations)
            {
                if (invitation == null || string.IsNullOrWhiteSpace(invitation.SenderUsername)
                    || !IsValidLobbyCode(invitation.LobbyCode))
                {
                    throw new InvalidOperationException();
                }
            }

            return invitations;
        }

        private static bool IsValidLobbyCode(string code)
        {
            return code != null && code.Length == LobbyCodeLength
                && Array.TrueForAll(code.ToCharArray(), Uri.IsHexDigit);
        }

        private void OnInvitationsLoaded(List<LobbyInvitation> invitations, string sessionKey)
        {
            _loadInvitationsJob = null;
            _isLoadingInvitations = false;
            if (_playerSession.SessionKey != _sessionKey)
            {
                return;
            }

            Invitations.Clear();
            foreach (LobbyInvitation invitation in invitations)
            {
                Invitations.Add(new GameInvitationRecord
                {
                    Username = invitation.SenderUsername,
                    Avatar = GetAvatar(invitation.SenderPicture),
                    RoomCode = invitation.LobbyCode
                });
            }

            InvitationsStatusMessage = string.Empty;
            RaiseCommands();
        }

        private void OnInvitationsLoadFailed(Exception ex, string sessionKey)
        {
            _loadInvitationsJob = null;
            _isLoadingInvitations = false;
            if (_playerSession.SessionKey != _sessionKey)
            {
                return;
            }

            _logger.LogWarning(
                "Pending lobby invitations could not load ({ErrorType}).",
                ex.GetType().Name);
            InvitationsStatusMessage = LanguageManager.Instance[
                FailureDialogs.IsConnectionFailure(ex)
                    ? "Global_msgConnectionError"
                    : "Lobby_msgOperationFailed"];
            RaiseCommands();
        }

        private bool CanAcceptInvitation(object parameter)
        {
            return CanJoinRoom()
                && CanSeeInvitations
                && !_isLoadingInvitations
                && parameter is GameInvitationRecord invitation
                && IsValidLobbyCode(invitation.RoomCode);
        }

        private void AcceptInvitation(object parameter)
        {
            if (!CanAcceptInvitation(parameter) || !(parameter is GameInvitationRecord invitation))
            {
                return;
            }

            StartJoinLobby(invitation.RoomCode.Trim().ToUpperInvariant());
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
            if (code.Length != LobbyCodeLength)
            {
                string key = code.Length == 0 ? "Lobby_msgEmptyCode" : "Lobby_msgCodeLength";
                Show(DialogType.Warning, key);
                return;
            }

            if (!IsValidLobbyCode(code))
            {
                Show(DialogType.Warning, "Lobby_msgInvalidFormat");
                return;
            }

            StartJoinLobby(code);
        }

        private void StartJoinLobby(string code)
        {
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

        private void HandleFailure(Exception ex)
        {
            if (_sessionLifecycle?.HandleExpiredGuestSession(_sessionKey, ex) == true)
            {
                return;
            }

            FaultException<LobbyIssue> lobbyFault = ex as FaultException<LobbyIssue>;
            if (lobbyFault != null)
            {
                _logger.LogDebug(
                    lobbyFault, "Join lobby rejected: {LobbyIssue}.", lobbyFault.Detail);
                string key = GetLobbyFailureKey(lobbyFault.Detail);
                Show(DialogType.Warning, key);
                if (!IsJoinByCodeMode)
                {
                    LoadInvitations();
                }

                return;
            }

            _logger.LogError(ex, "Lobby could not be joined.");
            bool connection = ex is CommunicationException || ex is TimeoutException;
            Show(
                DialogType.Error,
                connection
                ? "Global_msgConnectionError" : "Lobby_msgOperationFailed",
                connection
                ? "Global_msgConnectionErrorTitle" : "Global_msgDefaultErrorTitle");
        }

        private BitmapImage GetAvatar(byte[] content)
        {
            if (_pictureService == null)
            {
                return null;
            }

            if (content != null)
            {
                return _pictureService.GetProfilePicture(content);
            }

            if (_defaultAvatar == null)
            {
                _defaultAvatar = _pictureService.GetProfilePicture(null);
            }

            return _defaultAvatar;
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
            RefreshInvitationsCommand.RaiseCanExecuteChanged();
            AcceptInvitationCommand.RaiseCanExecuteChanged();
        }

        private void OnLobbyReady(bool wasJoined, string state)
        {
            SetBusy(false);
            if (_playerSession.SessionKey == _sessionKey)
            {
                _navigation.NavigateTo<LobbyViewModel>();
            }
        }

        private void OnLobbyFailed(Exception ex, string state)
        {
            SetBusy(false);
            if (_playerSession.SessionKey == _sessionKey)
            {
                HandleFailure(ex);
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