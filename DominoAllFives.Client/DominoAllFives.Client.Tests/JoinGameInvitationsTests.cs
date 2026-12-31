using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ServiceModel;
using System.Threading;

using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFivesService;
using LobbyService;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using LobbyIssue = LobbyService.LobbyIssue;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    [NonParallelizable]
    public sealed class JoinGameInvitationsTests
    {
        private const int CompletionTimeoutMilliseconds = 5000;
        private const string RoomCode = "A1B2C3";

        private PlayerSession _session;
        private FakeLobbyClient _lobbyClient;
        private FakeInvitationClient _invitationClient;
        private FakeNavigationService _navigation;
        private FakeDialogService _dialogService;
        private JoinGameViewModel _viewModel;

        [OneTimeSetUp]
        public void StartDispatcher()
        {
            WpfTestHost.EnsureStarted();
        }

        [TearDown]
        public void TearDown()
        {
            if (_navigation != null)
            {
                _navigation.NavigatedSignal.Dispose();
                _navigation = null;
            }

            if (_dialogService != null)
            {
                _dialogService.DialogShown.Dispose();
                _dialogService = null;
            }
        }

        [TestCase(null)]
        [TestCase("ZZZZZZ")]
        [TestCase("ABC")]
        public void RefreshInvitations_IncompleteResult_KeepsPreviousList(string invalidCode)
        {
            // Arrange
            InitializeViewModel(false);
            _invitationClient.PendingInvitations.Add(CreateInvitation("Host", RoomCode));
            RunAndWaitForInvitationsLoad(ExecuteSwitchMode);
            _invitationClient.PendingInvitations.Clear();
            _invitationClient.PendingInvitations.Add(CreateInvitation("Other", "112233"));
            LobbyInvitation invalid = invalidCode == null
                ? null
                : CreateInvitation("Host", invalidCode);
            _invitationClient.PendingInvitations.Add(invalid);

            // Act
            RunAndWaitForInvitationsLoad(ExecuteRefresh, "Lobby_msgOperationFailed");

            // Assert
            Assert.That(WpfTestHost.Invoke(GetFirstInvitationRoomCode), Is.EqualTo(RoomCode));
        }

        [Test]
        public void AcceptInvitationCommand_GuestWithValidCode_CannotUseInvitation()
        {
            // Arrange
            InitializeViewModel(true);
            GameInvitationRecord invitation = new GameInvitationRecord { RoomCode = RoomCode };

            // Act
            bool CanAccept()
            {
                return _viewModel.AcceptInvitationCommand.CanExecute(invitation);
            }

            // Assert
            Assert.That(WpfTestHost.Invoke(CanAccept), Is.False);
        }

        [Test]
        public void SwitchModeCommand_BackToCodeDuringLoad_ClearsPendingStatus()
        {
            // Arrange
            InitializeViewModel(false);
            _invitationClient.PendingInvitations.Add(CreateInvitation("Host", RoomCode));

            // Act
            string SwitchBack()
            {
                ExecuteSwitchMode();
                ExecuteSwitchMode();
                return _viewModel.InvitationsStatusMessage;
            }

            // Assert
            Assert.That(WpfTestHost.Invoke(SwitchBack), Is.Empty);
        }

        [Test]
        public void RefreshInvitations_NullResponse_KeepsPreviousList()
        {
            // Arrange
            InitializeViewModel(false);
            _invitationClient.PendingInvitations.Add(CreateInvitation("Host", RoomCode));
            RunAndWaitForInvitationsLoad(ExecuteSwitchMode);
            _invitationClient.ReturnNull = true;

            // Act
            RunAndWaitForInvitationsLoad(ExecuteRefresh, "Lobby_msgOperationFailed");

            // Assert
            Assert.That(WpfTestHost.Invoke(GetFirstInvitationRoomCode), Is.EqualTo(RoomCode));
        }

        [Test]
        public void SwitchModeCommand_RegisteredSession_LoadsPendingInvitations()
        {
            // Arrange
            InitializeViewModel(false);
            _invitationClient.PendingInvitations.Add(CreateInvitation("HostUser", RoomCode));

            // Act
            RunAndWaitForInvitationsLoad(ExecuteSwitchMode);

            // Assert
            Assert.That(WpfTestHost.Invoke(GetFirstInvitationRoomCode), Is.EqualTo(RoomCode));
        }

        [Test]
        public void RefreshInvitationsCommand_InvitationsMode_ReloadsPendingInvitations()
        {
            // Arrange
            InitializeViewModel(false);
            RunAndWaitForInvitationsLoad(ExecuteSwitchMode);
            _invitationClient.PendingInvitations.Add(CreateInvitation("HostUser", RoomCode));

            // Act
            RunAndWaitForInvitationsLoad(ExecuteRefresh);

            // Assert
            Assert.That(_invitationClient.PendingRequests, Is.EqualTo(2));
        }

        [Test]
        public void AcceptInvitationCommand_ValidInvitation_JoinsLobbyWithRoomCode()
        {
            // Arrange
            InitializeViewModel(false);
            GameInvitationRecord invitation = new GameInvitationRecord
            {
                Username = "HostUser",
                RoomCode = "a1b2c3"
            };

            // Act
            ExecuteAcceptInvitation(invitation);
            WaitForNavigation();

            // Assert
            Assert.That(_lobbyClient.LastJoinedLobbyCode, Is.EqualTo(RoomCode));
        }

        [Test]
        public void AcceptInvitationCommand_LobbyFullFault_ShowsFullWarningDialog()
        {
            // Arrange
            InitializeViewModel(false);
            _lobbyClient.JoinError = new FaultException<LobbyIssue>(LobbyIssue.LobbyFull);
            GameInvitationRecord invitation = new GameInvitationRecord
            {
                Username = "HostUser",
                RoomCode = RoomCode
            };

            // Act
            ExecuteAcceptInvitation(invitation);
            WaitForDialog();

            // Assert
            Assert.That(_dialogService.LastRequest.MessageKey, Is.EqualTo("Lobby_msgFull"));
        }

        [Test]
        public void SwitchModeCommand_GuestSession_CannotExecute()
        {
            // Arrange
            InitializeViewModel(true);

            // Act
            bool canSwitch = WpfTestHost.Invoke(CanExecuteSwitchMode);

            // Assert
            Assert.That(canSwitch, Is.False);
        }

        private static LobbyInvitation CreateInvitation(string senderUsername, string lobbyCode)
        {
            return new LobbyInvitation
            {
                SenderUsername = senderUsername,
                LobbyCode = lobbyCode
            };
        }

        private void InitializeViewModel(bool isGuest)
        {
            _session = new PlayerSession();
            if (isGuest)
            {
                _session.StartGuest(Guid.NewGuid(), "GUEST_1", "guest-session", -1);
            }
            else
            {
                _session.Start(2, "GuestFriend", "es-MX", "friend-session");
            }

            _lobbyClient = new FakeLobbyClient();
            _invitationClient = new FakeInvitationClient();
            _navigation = new FakeNavigationService();
            _dialogService = new FakeDialogService();

            void CreateOnUi()
            {
                ProfilePictureImageService pictureService = new ProfilePictureImageService(
                    NullLogger<ProfilePictureImageService>.Instance);
                _viewModel = new JoinGameViewModel(_session);
                _viewModel.ConfigureInvitations(_invitationClient, pictureService);
                _viewModel.Initialize(
                    _navigation,
                    _lobbyClient,
                    _dialogService,
                    NullLogger<JoinGameViewModel>.Instance);
            }

            WpfTestHost.Invoke(CreateOnUi);
        }

        private void RunAndWaitForInvitationsLoad(Action action, string errorKey = null)
        {
            string expected = errorKey == null ? string.Empty : LanguageManager.Instance[errorKey];
            using (ManualResetEventSlim completed = new ManualResetEventSlim(false))
            {
                void OnPropertyChanged(object sender, PropertyChangedEventArgs args)
                {
                    if (args.PropertyName == nameof(JoinGameViewModel.InvitationsStatusMessage)
                        && _viewModel.InvitationsStatusMessage == expected)
                    {
                        completed.Set();
                    }
                }

                void StartOnUi()
                {
                    _viewModel.PropertyChanged += OnPropertyChanged;
                    action();
                }

                void DetachOnUi()
                {
                    _viewModel.PropertyChanged -= OnPropertyChanged;
                }

                try
                {
                    WpfTestHost.Invoke(StartOnUi);
                    if (!completed.Wait(CompletionTimeoutMilliseconds))
                    {
                        throw new TimeoutException("Pending invitations did not load in time.");
                    }
                }
                finally
                {
                    WpfTestHost.Invoke(DetachOnUi);
                }
            }
        }

        private void ExecuteSwitchMode()
        {
            _viewModel.SwitchModeCommand.Execute(null);
        }

        private void ExecuteRefresh()
        {
            _viewModel.RefreshInvitationsCommand.Execute(null);
        }

        private bool CanExecuteSwitchMode()
        {
            return _viewModel.SwitchModeCommand.CanExecute(null);
        }

        private void ExecuteAcceptInvitation(GameInvitationRecord invitation)
        {
            void RunOnUi()
            {
                _viewModel.AcceptInvitationCommand.Execute(invitation);
            }

            WpfTestHost.Invoke(RunOnUi);
        }

        private string GetFirstInvitationRoomCode()
        {
            return _viewModel.Invitations[0].RoomCode;
        }

        private void WaitForNavigation()
        {
            if (!_navigation.NavigatedSignal.Wait(CompletionTimeoutMilliseconds))
            {
                throw new TimeoutException("Navigation to lobby did not occur in time.");
            }
        }

        private void WaitForDialog()
        {
            if (!_dialogService.DialogShown.Wait(CompletionTimeoutMilliseconds))
            {
                throw new TimeoutException("Expected warning dialog did not appear in time.");
            }
        }

        private sealed class FakeInvitationClient : IInvitationClient
        {
            public List<LobbyInvitation> PendingInvitations { get; } = new List<LobbyInvitation>();
            public bool ReturnNull { get; set; }

            public int PendingRequests { get; private set; }

            public List<InvitableFriend> GetInvitableFriends(string sessionKey)
            {
                return new List<InvitableFriend>();
            }

            public bool SendLobbyInvitation(string sessionKey, int targetPlayerId)
            {
                return true;
            }

            public List<LobbyInvitation> GetPendingLobbyInvitations(string sessionKey)
            {
                PendingRequests++;
                return ReturnNull ? null : new List<LobbyInvitation>(PendingInvitations);
            }
        }

        private sealed class FakeLobbyClient : ILobbyClient
        {
            public CommunicationState State
            {
                get
                {
                    return CommunicationState.Opened;
                }
            }

            public Lobby CurrentLobby { get; private set; }
            public bool IsActive { get; private set; }
            public bool WasCreatedByThisClient { get; private set; }
            public bool WasClosed { get; private set; }
            public bool? ExpulsionBan { get; private set; }
            public int ProvisionalMatchId { get; private set; }
            public string LastJoinedLobbyCode { get; private set; }
            public Exception JoinError { get; set; }

            public event Action<Lobby> LobbyChanged
            {
                add
                {
                }
                remove
                {
                }
            }

            public event Action LobbyClosed
            {
                add
                {
                }
                remove
                {
                }
            }

            public event Action<bool> PlayerExpelled
            {
                add
                {
                }
                remove
                {
                }
            }

            public event Action<int> MatchStarted
            {
                add
                {
                }
                remove
                {
                }
            }

            public void CreateLobby(LobbySettings settings)
            {
            }

            public void JoinLobby(string lobbyCode)
            {
                LastJoinedLobbyCode = lobbyCode;
                if (JoinError != null)
                {
                    throw JoinError;
                }
            }

            public void SendLobbyInvitation(string recipientEmail)
            {
            }

            public Lobby GetLobby(string lobbyCode)
            {
                return CurrentLobby;
            }

            public bool RenewLobby(Lobby lobby, bool reconnect)
            {
                return true;
            }

            public void LeaveLobby()
            {
            }

            public void KickPlayer(int lobbyId, int targetPlayerId)
            {
            }

            public void StartMatch()
            {
            }

            public void CloseLobby()
            {
            }

            public void Reset()
            {
            }

            public void Dispose()
            {
            }
        }

        private sealed class FakeNavigationService : IFrameNavigationService
        {
            public ManualResetEventSlim NavigatedSignal { get; } = new ManualResetEventSlim(false);

            public bool CanGoBack
            {
                get
                {
                    return false;
                }
            }

            public void NavigateTo<TViewModel>()
                where TViewModel : ViewModelBase
            {
                NavigatedSignal.Set();
            }

            public void NavigateTo<TViewModel>(object parameter)
                where TViewModel : ViewModelBase
            {
                NavigatedSignal.Set();
            }

            public void GoBackToRefresh<TViewModel>()
                where TViewModel : ViewModelBase
            {
                NavigatedSignal.Set();
            }

            public void NavigateAsRoot<TViewModel>()
                where TViewModel : ViewModelBase
            {
                NavigatedSignal.Set();
            }

            public void GoBack()
            {
            }
        }

        private sealed class FakeDialogService : IDialogService
        {
            public ManualResetEventSlim DialogShown { get; } = new ManualResetEventSlim(false);
            public DialogRequest LastRequest { get; private set; }

            public void ShowDialog(DialogRequest request)
            {
                LastRequest = request;
                DialogShown.Set();
            }
        }
    }
}