using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ServiceModel;
using System.Threading;
using System.Windows.Threading;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.Services.Wcf.Services;
using DominoAllFives.Client.WPF.ViewModels;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFivesService;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    [NonParallelizable]
    public sealed class PlayerProfileViewModelTests
    {
        private const int CompletionTimeoutMilliseconds = 5000;
        private const int TargetPlayerId = 2;
        private const int IncomingRequestId = 45;

        private PlayerSession _session;
        private FakePlayerProfileClient _client;
        private FakeNavigationService _navigation;
        private FakeDialogService _dialogService;
        private SessionLifecycle _sessionLifecycle;
        private PlayerProfileViewModel _viewModel;

        [OneTimeSetUp]
        public void StartDispatcher()
        {
            WpfTestHost.EnsureStarted();
        }

        [TearDown]
        public void TearDown()
        {
            if (_viewModel != null)
            {
                WpfTestHost.Invoke(DeactivateViewModel);
                _viewModel = null;
            }

            if (_sessionLifecycle != null)
            {
                WpfTestHost.Invoke(StopSessionLifecycle);
                _sessionLifecycle = null;
            }

            if (_dialogService != null)
            {
                _dialogService.DialogShown.Dispose();
                _dialogService = null;
            }
        }

        [Test]
        public void Activate_RegisteredSession_LoadsPublicProfileAndStatistics()
        {
            // Arrange
            _client = new FakePlayerProfileClient
            {
                Profile = CreateProfile("Ana", 12, 640, 20),
                Relationship = CreateRelationship(SocialRelationship.None, null)
            };
            InitializeViewModel(false);

            // Act
            ActivateAndWaitForRelationshipLoad();

            // Assert
            Assert.That(
                new object[]
                {
                    WpfTestHost.Invoke(GetHasProfile),
                    WpfTestHost.Invoke(GetUsername),
                    WpfTestHost.Invoke(GetWins),
                    WpfTestHost.Invoke(GetTotalPoints),
                    WpfTestHost.Invoke(GetGamesPlayed)
                },
                Is.EqualTo(new object[] { true, "Ana", 12, 640, 20 }));
        }

        [Test]
        public void Activate_RegisteredSession_LoadsRelationshipActionLabel()
        {
            // Arrange
            _client = new FakePlayerProfileClient
            {
                Profile = CreateProfile("Ana", 5, 250, 8),
                Relationship = CreateRelationship(SocialRelationship.None, null)
            };
            InitializeViewModel(false);

            // Act
            ActivateAndWaitForRelationshipLoad();

            // Assert
            Assert.That(
                WpfTestHost.Invoke(GetFriendshipActionText),
                Is.EqualTo(WpfTestHost.Invoke(GetSendRequestLabel)));
        }

        [Test]
        public void Activate_PlayerNotFound_ClearsProfileAndSetsNotFoundMessage()
        {
            // Arrange
            _client = new FakePlayerProfileClient
            {
                ProfileError = new FaultException<ProfileIssue>(ProfileIssue.PlayerNotFound)
            };
            InitializeViewModel(false);

            // Act
            ActivateAndWaitForProfileFailure();

            // Assert
            Assert.That(
                new object[]
                {
                    WpfTestHost.Invoke(GetHasProfile),
                    WpfTestHost.Invoke(GetStatusMessage)
                },
                Is.EqualTo(new object[] { false, WpfTestHost.Invoke(GetNotFoundMessage) }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Activate_ConnectionFailure_ShowsConnectionError(bool throwCommunicationException)
        {
            // Arrange
            PrepareConnectionFailure(throwCommunicationException);

            // Act
            ActivateAndWaitForProfileFailure();

            // Assert
            Assert.That(
                WpfTestHost.Invoke(GetStatusMessage),
                Is.EqualTo(WpfTestHost.Invoke(GetConnectionError)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Reload_AfterConnectionFailure_LoadsProfile(bool throwCommunicationException)
        {
            // Arrange
            PrepareConnectionFailure(throwCommunicationException);
            ActivateAndWaitForProfileFailure();
            _client.ProfileError = null;
            _client.Profile = CreateProfile("Ana", 3, 120, 4);
            _client.Relationship = CreateRelationship(SocialRelationship.Friends, null);

            // Act
            ReloadAndWaitForRelationshipLoad();

            // Assert
            Assert.That(
                new object[]
                {
                    WpfTestHost.Invoke(GetHasProfile),
                    WpfTestHost.Invoke(GetUsername)
                },
                Is.EqualTo(new object[] { true, "Ana" }));
        }

        [Test]
        public void FriendshipActionCommand_NoneRelationship_SendsFriendRequest()
        {
            // Arrange
            _client = new FakePlayerProfileClient
            {
                Profile = CreateProfile("Ana", 4, 200, 6),
                Relationship = CreateRelationship(SocialRelationship.None, null),
                ApplyOutcome = SocialOutcome.Success
            };
            InitializeViewModel(false);
            ActivateAndWaitForRelationshipLoad();

            // Act
            ExecuteActionAndWaitForReload();

            // Assert
            Assert.That(
                new object[]
                {
                    _client.ApplyCount,
                    _client.LastAction,
                    _client.LastTargetId
                },
                Is.EqualTo(new object[] { 1, SocialAction.Send, TargetPlayerId }));
        }

        [Test]
        public void FriendshipActionCommand_IncomingRequest_AcceptsUsingRequestId()
        {
            // Arrange
            _client = new FakePlayerProfileClient
            {
                Profile = CreateProfile("Ana", 4, 200, 6),
                Relationship = CreateRelationship(SocialRelationship.Incoming, IncomingRequestId),
                ApplyOutcome = SocialOutcome.Success
            };
            InitializeViewModel(false);
            ActivateAndWaitForRelationshipLoad();

            // Act
            ExecuteActionAndWaitForReload();

            // Assert
            Assert.That(
                new object[]
                {
                    _client.ApplyCount,
                    _client.LastAction,
                    _client.LastTargetId
                },
                Is.EqualTo(new object[] { 1, SocialAction.Accept, IncomingRequestId }));
        }

        [TestCase(SocialRelationship.Friends)]
        [TestCase(SocialRelationship.Outgoing)]
        public void FriendshipActionCommand_AlreadyFriendsOrOutgoing_IsDisabled(
            SocialRelationship relationship)
        {
            // Arrange
            _client = new FakePlayerProfileClient
            {
                Profile = CreateProfile("Ana", 4, 200, 6),
                Relationship = CreateRelationship(relationship, null)
            };
            InitializeViewModel(false);
            ActivateAndWaitForRelationshipLoad();

            // Act
            bool canExecute = WpfTestHost.Invoke(CanExecuteFriendshipAction);

            // Assert
            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void Activate_GuestSession_DoesNotLoadProfile()
        {
            // Arrange
            _client = new FakePlayerProfileClient
            {
                Profile = CreateProfile("Ana", 4, 200, 6)
            };
            InitializeViewModel(true);

            // Act
            WpfTestHost.Invoke(ActivateViewModel);
            FlushDispatcher();

            // Assert
            Assert.That(_client.ProfileRequests, Is.EqualTo(0));
        }

        private static PlayerProfile CreateProfile(
            string username,
            int wins,
            int totalPoints,
            int gamesPlayed)
        {
            return new PlayerProfile
            {
                Username = username,
                Statistics = new PlayerStatistics
                {
                    GamesWon = wins,
                    TotalPointsScored = totalPoints,
                    GamesPlayed = gamesPlayed
                }
            };
        }

        private static SocialPlayer CreateRelationship(
            SocialRelationship relationship,
            int? requestId)
        {
            return new SocialPlayer
            {
                IdPlayer = TargetPlayerId,
                Username = "Ana",
                Relationship = relationship,
                RequestId = requestId
            };
        }

        private static string GetSendRequestLabel()
        {
            return LanguageManager.Instance["Global_btnSendFriendRequest"];
        }

        private static string GetNotFoundMessage()
        {
            return LanguageManager.Instance["Global_msgNotFound"];
        }

        private static string GetConnectionError()
        {
            return LanguageManager.Instance["Global_msgConnectionError"];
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

        private void PrepareConnectionFailure(bool throwCommunicationException)
        {
            Exception error = new TimeoutException("Profile request timed out.");
            if (throwCommunicationException)
            {
                error = new CommunicationException("Channel faulted.");
            }

            _client = new FakePlayerProfileClient
            {
                ProfileError = error
            };
            InitializeViewModel(false);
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
                _session.Start(1, "Host", "es-MX", "session-key");
            }

            _navigation = new FakeNavigationService();
            _dialogService = new FakeDialogService();

            void CreateOnUi()
            {
                _sessionLifecycle = new SessionLifecycle(
                    _session,
                    new SessionClient(),
                    _navigation,
                    _dialogService);
                ProfilePictureImageService pictures = new ProfilePictureImageService(
                    NullLogger<ProfilePictureImageService>.Instance);
                _viewModel = new PlayerProfileViewModel(
                    TargetPlayerId,
                    _session,
                    _navigation,
                    _client,
                    _dialogService,
                    pictures);
            }

            WpfTestHost.Invoke(CreateOnUi);
        }

        private void ActivateAndWaitForRelationshipLoad()
        {
            RunAndWaitForPropertyChange(
                ActivateViewModel,
                nameof(PlayerProfileViewModel.HasRelationship));
        }

        private void ActivateAndWaitForProfileFailure()
        {
            RunAndWaitForPropertyChange(
                ActivateViewModel,
                nameof(PlayerProfileViewModel.StatusMessage));
        }

        private void ReloadAndWaitForRelationshipLoad()
        {
            RunAndWaitForPropertyChange(
                ExecuteReload,
                nameof(PlayerProfileViewModel.HasRelationship));
        }

        private void ExecuteActionAndWaitForReload()
        {
            RunAndWaitForPropertyChange(
                ExecuteFriendshipAction,
                nameof(PlayerProfileViewModel.HasRelationship));
        }

        private void RunAndWaitForPropertyChange(Action action, string propertyName)
        {
            using (ManualResetEventSlim completed = new ManualResetEventSlim(false))
            {
                void OnPropertyChanged(object sender, PropertyChangedEventArgs args)
                {
                    if (args.PropertyName != propertyName)
                    {
                        return;
                    }

                    bool finished = _viewModel.HasRelationship;
                    if (propertyName == nameof(PlayerProfileViewModel.StatusMessage))
                    {
                        string loading = LanguageManager.Instance["Friends_lblLoading"];
                        finished = !string.IsNullOrEmpty(_viewModel.StatusMessage)
                            && _viewModel.StatusMessage != loading;
                    }

                    if (finished)
                    {
                        completed.Set();
                    }
                }

                void AttachAndRun()
                {
                    _viewModel.PropertyChanged += OnPropertyChanged;
                    action();
                }

                void Detach()
                {
                    _viewModel.PropertyChanged -= OnPropertyChanged;
                }

                try
                {
                    WpfTestHost.Invoke(AttachAndRun);
                    if (!completed.Wait(CompletionTimeoutMilliseconds))
                    {
                        throw new TimeoutException(
                            "Expected property notification did not arrive in time.");
                    }
                }
                finally
                {
                    WpfTestHost.Invoke(Detach);
                }
            }
        }

        private void ActivateViewModel()
        {
            _viewModel.Activate();
        }

        private void DeactivateViewModel()
        {
            _viewModel.Deactivate();
        }

        private void StopSessionLifecycle()
        {
            _sessionLifecycle.StopMonitoring();
        }

        private void ExecuteReload()
        {
            _viewModel.ReloadCommand.Execute(null);
        }

        private void ExecuteFriendshipAction()
        {
            _viewModel.FriendshipActionCommand.Execute(null);
        }

        private bool CanExecuteFriendshipAction()
        {
            return _viewModel.FriendshipActionCommand.CanExecute(null);
        }

        private bool GetHasProfile()
        {
            return _viewModel.HasProfile;
        }

        private string GetUsername()
        {
            return _viewModel.Username;
        }

        private int? GetWins()
        {
            return _viewModel.Wins;
        }

        private int? GetTotalPoints()
        {
            return _viewModel.TotalPoints;
        }

        private int? GetGamesPlayed()
        {
            return _viewModel.GamesPlayed;
        }

        private string GetFriendshipActionText()
        {
            return _viewModel.FriendshipActionText;
        }

        private string GetStatusMessage()
        {
            return _viewModel.StatusMessage;
        }

        private sealed class FakePlayerProfileClient : IPlayerProfileClient
        {
            public PlayerProfile Profile { get; set; }
            public Exception ProfileError { get; set; }
            public SocialPlayer Relationship { get; set; }
            public SocialOutcome ApplyOutcome { get; set; }
            public int ProfileRequests { get; private set; }
            public int ApplyCount { get; private set; }
            public SocialAction LastAction { get; private set; }
            public int LastTargetId { get; private set; }

            public PlayerProfile GetPublicProfile(string sessionKey, int playerId)
            {
                ProfileRequests++;
                if (ProfileError != null)
                {
                    throw ProfileError;
                }

                return Profile;
            }

            public List<SocialPlayer> SearchPlayers(string sessionKey, string username)
            {
                List<SocialPlayer> result = new List<SocialPlayer>();
                if (Relationship != null)
                {
                    result.Add(Relationship);
                }

                return result;
            }

            public SocialOutcome Apply(string sessionKey, SocialAction action, int id)
            {
                ApplyCount++;
                LastAction = action;
                LastTargetId = id;
                return ApplyOutcome;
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

            public void NavigateTo<TViewModel>()
                where TViewModel : ViewModelBase
            {
            }

            public void NavigateTo<TViewModel>(object parameter)
                where TViewModel : ViewModelBase
            {
            }

            public void GoBackToRefresh<TViewModel>()
                where TViewModel : ViewModelBase
            {
            }

            public void NavigateAsRoot<TViewModel>()
                where TViewModel : ViewModelBase
            {
            }

            public void GoBack()
            {
            }
        }

        private sealed class FakeDialogService : IDialogService
        {
            public ManualResetEventSlim DialogShown { get; } = new ManualResetEventSlim(false);

            public void ShowDialog(DialogRequest request)
            {
                DialogShown.Set();
            }
        }
    }
}