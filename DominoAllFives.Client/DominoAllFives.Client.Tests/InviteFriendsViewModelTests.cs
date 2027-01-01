using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ServiceModel;
using System.Threading;

using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels;
using DominoAllFivesService;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using LobbyIssue = DominoAllFivesService.LobbyIssue;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    [NonParallelizable]
    public sealed class InviteFriendsViewModelTests
    {
        private const int CompletionTimeoutMilliseconds = 5000;
        private const string SessionKey = "host-session";

        private FakeInvitationClient _invitationClient;
        private InviteFriendsViewModel _viewModel;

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
                WpfTestHost.Invoke(DisposeViewModel);
                _viewModel = null;
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RefreshFriends_IncompleteResult_KeepsPreviousList(bool missingList)
        {
            // Arrange
            _invitationClient = new FakeInvitationClient();
            _invitationClient.Friends.Add(CreateFriend(2, "Ana", true, false));
            CreateViewModel();
            RefreshAndWaitForLoad();
            _invitationClient.Friends.Clear();
            _invitationClient.Friends.Add(CreateFriend(3, "Luis", true, false));
            _invitationClient.Friends.Add(null);
            _invitationClient.ReturnNull = missingList;

            // Act
            RefreshAndWaitForStatusChange();

            // Assert
            Assert.That(WpfTestHost.Invoke(GetFirstOnlineUsername), Is.EqualTo("Ana"));
        }

        [Test]
        public void SendInviteCommand_ReplacedFriendRecord_RejectsStaleSelection()
        {
            // Arrange
            _invitationClient = new FakeInvitationClient();
            _invitationClient.Friends.Add(CreateFriend(2, "Ana", true, false));
            CreateViewModel();
            RefreshAndWaitForLoad();
            FriendRecord previous = WpfTestHost.Invoke(GetFirstOnlineFriend);
            RefreshAndWaitForLoad();

            // Act
            bool canInvite = CanSendInvite(previous);

            // Assert
            Assert.That(canInvite, Is.False);
        }

        [Test]
        public void RefreshFriends_ValidFriends_PopulatesOnlineFriends()
        {
            // Arrange
            _invitationClient = new FakeInvitationClient();
            _invitationClient.Friends.Add(CreateFriend(2, "OnlineAna", true, false));
            _invitationClient.Friends.Add(CreateFriend(3, "OfflineLuis", false, false));
            CreateViewModel();

            // Act
            RefreshAndWaitForLoad();

            // Assert
            Assert.That(WpfTestHost.Invoke(GetFirstOnlineUsername), Is.EqualTo("OnlineAna"));
        }

        [Test]
        public void RefreshFriends_ValidFriends_PopulatesOfflineFriends()
        {
            // Arrange
            _invitationClient = new FakeInvitationClient();
            _invitationClient.Friends.Add(CreateFriend(2, "OnlineAna", true, false));
            _invitationClient.Friends.Add(CreateFriend(3, "OfflineLuis", false, false));
            CreateViewModel();

            // Act
            RefreshAndWaitForLoad();

            // Assert
            Assert.That(WpfTestHost.Invoke(GetFirstOfflineUsername), Is.EqualTo("OfflineLuis"));
        }

        [Test]
        public void SendInviteCommand_EligibleFriend_MarksFriendAsInvited()
        {
            // Arrange
            _invitationClient = new FakeInvitationClient();
            _invitationClient.Friends.Add(CreateFriend(2, "OnlineAna", true, false));
            CreateViewModel();
            RefreshAndWaitForLoad();
            FriendRecord friend = WpfTestHost.Invoke(GetFirstOnlineFriend);

            // Act
            SendInviteAndWait(friend);

            // Assert
            Assert.That(WpfTestHost.Invoke(GetFirstOnlineFriend).IsInvited, Is.True);
        }

        [Test]
        public void SendInviteCommand_AlreadyInvitedFriend_CannotExecute()
        {
            // Arrange
            _invitationClient = new FakeInvitationClient();
            _invitationClient.Friends.Add(CreateFriend(2, "OnlineAna", true, true));
            CreateViewModel();
            RefreshAndWaitForLoad();
            FriendRecord friend = WpfTestHost.Invoke(GetFirstOnlineFriend);

            // Act
            bool canInvite = CanSendInvite(friend);

            // Assert
            Assert.That(canInvite, Is.False);
        }

        [Test]
        public void SendInviteCommand_LobbyFullFault_SetsLobbyFullStatusMessage()
        {
            // Arrange
            _invitationClient = new FakeInvitationClient
            {
                SendError = new FaultException<LobbyIssue>(LobbyIssue.LobbyFull)
            };
            _invitationClient.Friends.Add(CreateFriend(2, "OnlineAna", true, false));
            CreateViewModel();
            RefreshAndWaitForLoad();
            FriendRecord friend = WpfTestHost.Invoke(GetFirstOnlineFriend);

            // Act
            SendInviteAndWait(friend);

            // Assert
            Assert.That(
                WpfTestHost.Invoke(GetStatusMessage),
                Is.EqualTo(LanguageManager.Instance["Lobby_msgFull"]));
        }

        [Test]
        public void RefreshFriends_ConnectionFailure_SetsConnectionErrorMessage()
        {
            // Arrange
            _invitationClient = new FakeInvitationClient
            {
                LoadError = new CommunicationException("Channel faulted.")
            };
            CreateViewModel();

            // Act
            RefreshAndWaitForStatusChange();

            // Assert
            Assert.That(
                WpfTestHost.Invoke(GetStatusMessage),
                Is.EqualTo(LanguageManager.Instance["Global_msgConnectionError"]));
        }

        private static InvitableFriend CreateFriend(
            int playerId,
            string username,
            bool isOnline,
            bool isInvited)
        {
            return new InvitableFriend
            {
                PlayerId = playerId,
                Username = username,
                IsOnline = isOnline,
                IsInvited = isInvited
            };
        }

        private static void NoOpClose()
        {
        }

        private void CreateViewModel()
        {
            void CreateOnUi()
            {
                ProfilePictureImageService pictureService = new ProfilePictureImageService(
                    NullLogger<ProfilePictureImageService>.Instance);
                _viewModel = new InviteFriendsViewModel(
                    SessionKey,
                    _invitationClient,
                    pictureService,
                    NoOpClose);
            }

            WpfTestHost.Invoke(CreateOnUi);
        }

        private void DisposeViewModel()
        {
            _viewModel.Dispose();
        }

        private void RefreshAndWaitForLoad()
        {
            using (ManualResetEventSlim completed = new ManualResetEventSlim(false))
            {
                void OnCanExecuteChanged(object sender, EventArgs args)
                {
                    if (!_viewModel.IsLoadingFriends)
                    {
                        completed.Set();
                    }
                }

                void StartOnUi()
                {
                    _viewModel.SendInviteCommand.CanExecuteChanged += OnCanExecuteChanged;
                    _viewModel.RefreshFriends();
                }

                void DetachOnUi()
                {
                    _viewModel.SendInviteCommand.CanExecuteChanged -= OnCanExecuteChanged;
                }

                try
                {
                    WpfTestHost.Invoke(StartOnUi);
                    if (!completed.Wait(CompletionTimeoutMilliseconds))
                    {
                        throw new TimeoutException("Friend list did not load in time.");
                    }
                }
                finally
                {
                    WpfTestHost.Invoke(DetachOnUi);
                }
            }
        }

        private void RefreshAndWaitForStatusChange()
        {
            using (ManualResetEventSlim completed = new ManualResetEventSlim(false))
            {
                void OnPropertyChanged(object sender, PropertyChangedEventArgs args)
                {
                    if (args.PropertyName == nameof(InviteFriendsViewModel.StatusMessage))
                    {
                        completed.Set();
                    }
                }

                void StartOnUi()
                {
                    _viewModel.PropertyChanged += OnPropertyChanged;
                    _viewModel.RefreshFriends();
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
                        throw new TimeoutException("Status message did not update in time.");
                    }
                }
                finally
                {
                    WpfTestHost.Invoke(DetachOnUi);
                }
            }
        }

        private void SendInviteAndWait(FriendRecord friend)
        {
            using (ManualResetEventSlim completed = new ManualResetEventSlim(false))
            {
                void OnPropertyChanged(object sender, PropertyChangedEventArgs args)
                {
                    if (args.PropertyName == nameof(InviteFriendsViewModel.IsBusy)
                        && !_viewModel.IsBusy)
                    {
                        completed.Set();
                    }
                }

                void StartOnUi()
                {
                    _viewModel.PropertyChanged += OnPropertyChanged;
                    _viewModel.SendInviteCommand.Execute(friend);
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
                        throw new TimeoutException("Invitation send did not complete in time.");
                    }
                }
                finally
                {
                    WpfTestHost.Invoke(DetachOnUi);
                }
            }
        }

        private bool CanSendInvite(FriendRecord friend)
        {
            bool CheckOnUi()
            {
                return _viewModel.SendInviteCommand.CanExecute(friend);
            }

            return WpfTestHost.Invoke(CheckOnUi);
        }

        private FriendRecord GetFirstOnlineFriend()
        {
            return _viewModel.OnlineFriends[0];
        }

        private string GetFirstOnlineUsername()
        {
            return _viewModel.OnlineFriends[0].Username;
        }

        private string GetFirstOfflineUsername()
        {
            return _viewModel.OfflineFriends[0].Username;
        }

        private string GetStatusMessage()
        {
            return _viewModel.StatusMessage;
        }

        private sealed class FakeInvitationClient : IInvitationClient
        {
            public List<InvitableFriend> Friends { get; } = new List<InvitableFriend>();
            public bool ReturnNull { get; set; }

            public Exception LoadError { get; set; }
            public Exception SendError { get; set; }

            public List<InvitableFriend> GetInvitableFriends(string sessionKey)
            {
                if (LoadError != null)
                {
                    throw LoadError;
                }

                return ReturnNull ? null : new List<InvitableFriend>(Friends);
            }

            public bool SendLobbyInvitation(string sessionKey, int targetPlayerId)
            {
                if (SendError != null)
                {
                    throw SendError;
                }

                return true;
            }

            public List<LobbyInvitation> GetPendingLobbyInvitations(string sessionKey)
            {
                return new List<LobbyInvitation>();
            }
        }
    }
}