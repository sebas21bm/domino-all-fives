using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading;
using System.Windows.Threading;

using ChatService;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFivesService;
using LobbyService;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

using LobbyIssue = LobbyService.LobbyIssue;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    [NonParallelizable]
    public sealed class LobbyViewModelTests
    {
        private const int CompletionTimeoutMilliseconds = 5000;
        private const int ActiveLobbyId = 7;
        private const int HostPlayerId = 1;
        private const int MemberPlayerId = 2;
        private const int GuestParticipationId = -1;

        private PlayerSession _session;
        private FakeLobbyClient _lobbyClient;
        private FakeChatClient _chatClient;
        private FakeNavigationService _navigation;
        private FakeDialogService _dialogService;
        private SessionLifecycle _sessionLifecycle;
        private LobbyViewModel _viewModel;

        [OneTimeSetUp]
        public void StartDispatcher()
        {
            WpfTestHost.EnsureStarted();
        }

        [TearDown]
        public void TearDown()
        {
            bool waitChatDisposal = false;
            if (_viewModel != null)
            {
                waitChatDisposal = WpfTestHost.Invoke(HasChatViewModel);
                WpfTestHost.Invoke(DisposeViewModel);
                _viewModel = null;
            }

            if (_sessionLifecycle != null)
            {
                WpfTestHost.Invoke(StopSessionLifecycle);
                _sessionLifecycle = null;
            }

            if (_chatClient != null)
            {
                if (waitChatDisposal)
                {
                    _chatClient.DisposedSignal.Wait(CompletionTimeoutMilliseconds);
                }

                _chatClient.DisposedSignal.Dispose();
                _chatClient = null;
            }

            if (_dialogService != null)
            {
                _dialogService.DialogShown.Dispose();
                _dialogService = null;
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void StopMonitoring_RepeatedShutdown_ReturnsSessionKeyOnlyOnce(bool isGuest)
        {
            // Arrange
            InitializeLobby(isGuest ? GuestParticipationId : HostPlayerId, isGuest);
            string key = _session.SessionKey;

            // Act
            string first = WpfTestHost.Invoke(_sessionLifecycle.StopMonitoring);
            string second = WpfTestHost.Invoke(_sessionLifecycle.StopMonitoring);

            // Assert
            Assert.That(new[] { first, second }, Is.EqualTo(new[] { key, null }));
        }

        [Test]
        public void KickPlayerCommand_HostConfirmsExpulsion_CallsClientWithLobbyAndTargetIds()
        {
            // Arrange
            InitializeLobby(HostPlayerId, false);
            LobbyPlayerRecord target = FindPlayer(MemberPlayerId);

            // Act
            ExecuteKickAndConfirm(target);

            // Assert
            Assert.That(
                new int[]
                {
                    _lobbyClient.KickCount,
                    _lobbyClient.LastKickedLobbyId,
                    _lobbyClient.LastKickedPlayerId
                },
                Is.EqualTo(new int[] { 1, ActiveLobbyId, MemberPlayerId }));
        }

        [Test]
        public void KickPlayerCommand_HostConfirmsExpulsion_ShowsConfirmationWithTargetUsername()
        {
            // Arrange
            InitializeLobby(HostPlayerId, false);
            LobbyPlayerRecord target = FindPlayer(MemberPlayerId);

            // Act
            ExecuteKick(target);

            // Assert
            DialogRequest dialog = _dialogService.LastRequest;
            Assert.That(
                new object[]
                {
                    dialog.Type,
                    dialog.MessageKey,
                    dialog.MessageArguments[0]
                },
                Is.EqualTo(new object[]
                {
                    DialogType.Confirmation,
                    "Lobby_msgConfirmKick",
                    "Member"
                }));
        }

        [Test]
        public void KickPlayerCommand_HostConfirmsGuestExpulsion_CallsClientWithGuestId()
        {
            // Arrange
            InitializeLobby(HostPlayerId, false);
            LobbyPlayerRecord guest = FindPlayer(GuestParticipationId);

            // Act
            ExecuteKickAndConfirm(guest);

            // Assert
            Assert.That(
                new int[] { _lobbyClient.KickCount, _lobbyClient.LastKickedPlayerId },
                Is.EqualTo(new int[] { 1, GuestParticipationId }));
        }

        [Test]
        public void KickPlayerCommand_HostCancelsConfirmation_DoesNotCallClientAndRestoresInput()
        {
            // Arrange
            InitializeLobby(HostPlayerId, false);
            LobbyPlayerRecord target = FindPlayer(MemberPlayerId);

            // Act
            ExecuteKick(target);
            WpfTestHost.Invoke(CancelLastDialog);

            // Assert
            Assert.That(
                new object[] { _lobbyClient.KickCount, WpfTestHost.Invoke(CanLeaveLobby) },
                Is.EqualTo(new object[] { 0, true }));
        }

        [Test]
        public void CanKick_HostTargetingSelf_ReturnsFalse()
        {
            // Arrange
            InitializeLobby(HostPlayerId, false);
            LobbyPlayerRecord self = FindPlayer(HostPlayerId);

            // Act
            bool canKick = CanExecuteKick(self);

            // Assert
            Assert.That(canKick, Is.False);
        }

        [Test]
        public void CanKick_NonHostTargetingOtherPlayer_ReturnsFalse()
        {
            // Arrange
            InitializeLobby(MemberPlayerId, false);
            LobbyPlayerRecord host = FindPlayer(HostPlayerId);

            // Act
            bool canKick = CanExecuteKick(host);

            // Assert
            Assert.That(canKick, Is.False);
        }

        [Test]
        public void CanKick_GuestTargetingOtherPlayer_ReturnsFalse()
        {
            // Arrange
            InitializeLobby(GuestParticipationId, true);
            LobbyPlayerRecord host = FindPlayer(HostPlayerId);

            // Act
            bool canKick = CanExecuteKick(host);

            // Assert
            Assert.That(canKick, Is.False);
        }

        [Test]
        public void CanViewPlayerProfile_RegisteredTargetingGuest_ReturnsFalse()
        {
            // Arrange
            InitializeLobby(HostPlayerId, false);
            LobbyPlayerRecord guest = FindPlayer(GuestParticipationId);

            // Act
            bool canView = CanExecuteViewProfile(guest);

            // Assert
            Assert.That(canView, Is.False);
        }

        [Test]
        public void CanViewPlayerProfile_GuestTargetingRegisteredPlayer_ReturnsFalse()
        {
            // Arrange
            InitializeLobby(GuestParticipationId, true);
            LobbyPlayerRecord host = FindPlayer(HostPlayerId);

            // Act
            bool canView = CanExecuteViewProfile(host);

            // Assert
            Assert.That(canView, Is.False);
        }

        [Test]
        public void CanViewPlayerProfile_RegisteredTargetingOtherRegistered_ReturnsTrue()
        {
            // Arrange
            InitializeLobby(HostPlayerId, false);
            LobbyPlayerRecord member = FindPlayer(MemberPlayerId);

            // Act
            bool canView = CanExecuteViewProfile(member);

            // Assert
            Assert.That(canView, Is.True);
        }

        [Test]
        public void PlayerExpelled_NotBanned_ResetsChannelAndNavigatesToMainMenuWithWarning()
        {
            // Arrange
            InitializeLobby(MemberPlayerId, false);

            // Act
            _lobbyClient.RaisePlayerExpelled(false);
            WaitForDialog();

            // Assert
            Assert.That(
                new object[]
                {
                    _lobbyClient.ResetCount,
                    _navigation.LastRootViewModelType,
                    _dialogService.LastRequest.MessageKey
                },
                Is.EqualTo(new object[]
                {
                    1,
                    typeof(MainMenuViewModel),
                    "Lobby_msgExpelled"
                }));
        }

        [Test]
        public void PlayerExpelled_PermanentBan_EndsSessionAndNavigatesToHomePageWithBanWarning()
        {
            // Arrange
            InitializeLobby(MemberPlayerId, false);

            // Act
            _lobbyClient.RaisePlayerExpelled(true);
            WaitForDialog();

            // Assert
            Assert.That(
                new object[]
                {
                    _session.HasServerSession,
                    _navigation.LastRootViewModelType,
                    _dialogService.LastRequest.MessageKey
                },
                Is.EqualTo(new object[]
                {
                    false,
                    typeof(HomePageViewModel),
                    "Lobby_msgBanned"
                }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void KickPlayerCommand_ServerOrConnectionFailure_ShowsKickFailedWarning(
            bool throwLobbyFault)
        {
            // Arrange
            InitializeLobby(HostPlayerId, false);
            LobbyPlayerRecord target = FindPlayer(MemberPlayerId);
            if (throwLobbyFault)
            {
                _lobbyClient.KickError = new FaultException<LobbyIssue>(
                    LobbyIssue.PlayerNotInLobby);
            }
            else
            {
                _lobbyClient.KickError = new CommunicationException("Connection lost.");
            }

            // Act
            ExecuteKick(target);
            _dialogService.DialogShown.Reset();
            WpfTestHost.Invoke(AcceptLastDialog);
            WaitForDialog();

            // Assert
            Assert.That(
                new object[]
                {
                    _dialogService.LastRequest.MessageKey,
                    WpfTestHost.Invoke(CanLeaveLobby)
                },
                Is.EqualTo(new object[] { "Lobby_msgKickFailed", true }));
        }

        private static Lobby CreateDefaultLobby()
        {
            LobbyService.Player host = new LobbyService.Player
            {
                PlayerId = HostPlayerId,
                Username = "Host",
                IsGuest = false,
                Presence = PlayerPresence.Online
            };
            LobbyService.Player member = new LobbyService.Player
            {
                PlayerId = MemberPlayerId,
                Username = "Member",
                IsGuest = false,
                Presence = PlayerPresence.Online
            };
            LobbyService.Player guest = new LobbyService.Player
            {
                PlayerId = GuestParticipationId,
                Username = "GUEST_1",
                IsGuest = true,
                Presence = PlayerPresence.Online
            };

            return new Lobby
            {
                LobbyId = ActiveLobbyId,
                LobbyCode = "ABC123",
                Host = host,
                State = LobbyState.Waiting,
                Settings = new LobbySettings
                {
                    MaxPlayers = 4,
                    TargetPoints = 100
                },
                Participants = new List<LobbyService.Player> { host, member, guest }
            };
        }

        private static void NoOp()
        {
        }

        private static void FlushDispatcher()
        {
            void Drain()
            {
                Dispatcher.CurrentDispatcher.Invoke(NoOp, DispatcherPriority.Background);
            }

            WpfTestHost.Invoke(Drain);
        }

        private void InitializeLobby(int currentPlayerId, bool isGuest)
        {
            _session = new PlayerSession();
            if (isGuest)
            {
                _session.StartGuest(
                    Guid.NewGuid(),
                    "GUEST_1",
                    "guest-session",
                    currentPlayerId);
            }
            else
            {
                _session.Start(currentPlayerId, "Player" + currentPlayerId, "es-MX", "session-key");
            }

            _lobbyClient = new FakeLobbyClient(CreateDefaultLobby());
            _chatClient = new FakeChatClient();
            _navigation = new FakeNavigationService();
            _dialogService = new FakeDialogService();

            void CreateAndInitializeOnUi()
            {
                _sessionLifecycle = new SessionLifecycle(
                    _session,
                    new FakeSessionClient(),
                    _navigation,
                    _dialogService);
                ProfilePictureImageService pictureService = new ProfilePictureImageService(
                    new SilentLogger<ProfilePictureImageService>());
                _viewModel = new LobbyViewModel(_session);
                _viewModel.ConfigureLogger(new SilentLogger<LobbyViewModel>());
                _viewModel.ConfigureSessionLifecycle(_sessionLifecycle);
                _viewModel.ConfigureChatClient(_chatClient);
                _viewModel.Initialize(_navigation, _lobbyClient, pictureService, _dialogService);
            }

            WpfTestHost.Invoke(CreateAndInitializeOnUi);
            FlushDispatcher();
        }

        private LobbyPlayerRecord FindPlayer(int playerId)
        {
            LobbyPlayerRecord ReadOnUi()
            {
                foreach (LobbyPlayerRecord player in _viewModel.Players)
                {
                    if (player.PlayerId == playerId)
                    {
                        return player;
                    }
                }

                return null;
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private bool CanExecuteKick(LobbyPlayerRecord player)
        {
            bool CheckOnUi()
            {
                return _viewModel.KickPlayerCommand.CanExecute(player);
            }

            return WpfTestHost.Invoke(CheckOnUi);
        }

        private bool CanExecuteViewProfile(LobbyPlayerRecord player)
        {
            bool CheckOnUi()
            {
                return _viewModel.ViewProfileCommand.CanExecute(player);
            }

            return WpfTestHost.Invoke(CheckOnUi);
        }

        private void ExecuteKick(LobbyPlayerRecord player)
        {
            void RunOnUi()
            {
                _viewModel.KickPlayerCommand.Execute(player);
            }

            WpfTestHost.Invoke(RunOnUi);
        }

        private void ExecuteKickAndConfirm(LobbyPlayerRecord player)
        {
            using (ManualResetEventSlim completed = new ManualResetEventSlim(false))
            {
                void OnLeaveCanExecuteChanged(object sender, EventArgs args)
                {
                    if (_viewModel.GoBackCommand.CanExecute(null))
                    {
                        completed.Set();
                    }
                }

                void StartOnUi()
                {
                    _viewModel.KickPlayerCommand.Execute(player);
                    _viewModel.GoBackCommand.CanExecuteChanged += OnLeaveCanExecuteChanged;
                    _dialogService.LastRequest.OnAccept();
                }

                void DetachOnUi()
                {
                    _viewModel.GoBackCommand.CanExecuteChanged -= OnLeaveCanExecuteChanged;
                }

                try
                {
                    WpfTestHost.Invoke(StartOnUi);
                    if (!completed.Wait(CompletionTimeoutMilliseconds))
                    {
                        throw new TimeoutException(
                            "The kick operation did not complete within the expected time.");
                    }
                }
                finally
                {
                    WpfTestHost.Invoke(DetachOnUi);
                }
            }
        }

        private void AcceptLastDialog()
        {
            _dialogService.LastRequest.OnAccept();
        }

        private void CancelLastDialog()
        {
            _dialogService.LastRequest.OnCancel();
        }

        private bool CanLeaveLobby()
        {
            return _viewModel.GoBackCommand.CanExecute(null);
        }

        private bool HasChatViewModel()
        {
            return _viewModel.Chat != null;
        }

        private void DisposeViewModel()
        {
            _viewModel.Dispose();
        }

        private void StopSessionLifecycle()
        {
            _sessionLifecycle.StopMonitoring();
        }

        private void WaitForDialog()
        {
            if (!_dialogService.DialogShown.Wait(CompletionTimeoutMilliseconds))
            {
                throw new TimeoutException(
                    "The expected dialog was not shown within the expected time.");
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

            public bool IsActive
            {
                get
                {
                    return CurrentLobby != null && !WasClosed;
                }
            }

            public bool WasCreatedByThisClient { get; private set; }
            public bool WasClosed { get; private set; }
            public bool? ExpulsionBan { get; private set; }
            public int ProvisionalMatchId { get; private set; }
            public Exception KickError { get; set; }
            public int KickCount { get; private set; }
            public int LastKickedLobbyId { get; private set; }
            public int LastKickedPlayerId { get; private set; }
            public int ResetCount { get; private set; }

            public FakeLobbyClient(Lobby lobby)
            {
                CurrentLobby = lobby;
            }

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

            public event Action<bool> PlayerExpelled;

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
                WasCreatedByThisClient = true;
            }

            public void JoinLobby(string lobbyCode)
            {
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
                Reset();
            }

            public void KickPlayer(int lobbyId, int targetPlayerId)
            {
                KickCount++;
                LastKickedLobbyId = lobbyId;
                LastKickedPlayerId = targetPlayerId;
                if (KickError != null)
                {
                    throw KickError;
                }
            }

            public void StartMatch()
            {
            }

            public void CloseLobby()
            {
                WasClosed = true;
            }

            public void Reset()
            {
                ResetCount++;
                CurrentLobby = null;
                WasClosed = false;
                ExpulsionBan = null;
                ProvisionalMatchId = 0;
            }

            public void RaisePlayerExpelled(bool isBanned)
            {
                ExpulsionBan = isBanned;
                WasClosed = true;
                Action<bool> handler = PlayerExpelled;
                if (handler != null)
                {
                    handler(isBanned);
                }
            }

            public void Dispose()
            {
                Reset();
            }
        }

        private sealed class FakeChatClient : IChatClient
        {
            private readonly ManualResetEventSlim _disposedSignal =
                new ManualResetEventSlim(false);

            public ManualResetEventSlim DisposedSignal
            {
                get
                {
                    return _disposedSignal;
                }
            }

            public event Action<ChatMessage> MessageReceived
            {
                add
                {
                }
                remove
                {
                }
            }

            public event Action ConnectionLost
            {
                add
                {
                }
                remove
                {
                }
            }

            public void Open(string sessionKey)
            {
            }

            public void SendMessage(ChatMessage message)
            {
            }

            public List<ChatMessage> GetMissedMessages(
                ChatScope scope,
                int contextId,
                int lastSequenceNumber)
            {
                return new List<ChatMessage>();
            }

            public void Dispose()
            {
                _disposedSignal.Set();
            }
        }

        private sealed class FakeNavigationService : IFrameNavigationService
        {
            public bool CanGoBack
            {
                get
                {
                    return false;
                }
            }

            public Type LastRootViewModelType { get; private set; }
            public Type LastNavigatedViewModelType { get; private set; }
            public object LastParameter { get; private set; }

            public void NavigateTo<TViewModel>()
                where TViewModel : ViewModelBase
            {
                LastNavigatedViewModelType = typeof(TViewModel);
            }

            public void NavigateTo<TViewModel>(object parameter)
                where TViewModel : ViewModelBase
            {
                LastNavigatedViewModelType = typeof(TViewModel);
                LastParameter = parameter;
            }

            public void GoBackToRefresh<TViewModel>()
                where TViewModel : ViewModelBase
            {
                LastNavigatedViewModelType = typeof(TViewModel);
            }

            public void NavigateAsRoot<TViewModel>()
                where TViewModel : ViewModelBase
            {
                LastRootViewModelType = typeof(TViewModel);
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

        private sealed class FakeSessionClient : ISessionClient
        {
            public PlayerAccount LoginWithAccount(Credentials credentials)
            {
                return null;
            }

            public GuestSession LoginAsGuest()
            {
                return null;
            }

            public void RenewSession(string sessionKey)
            {
            }

            public void Logout(string sessionKey)
            {
            }
        }

        private sealed class SilentLogger<T> : ILogger<T>
        {
            public IDisposable BeginScope<TState>(TState state)
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return false;
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception exception,
                Func<TState, Exception, string> formatter)
            {
            }
        }
    }
}