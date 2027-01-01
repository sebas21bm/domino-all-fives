using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ServiceModel;
using System.Windows;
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
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.ViewModels
{
    /// <summary>
    /// Manages the lobby modal for inviting online and offline friends in real time.
    /// </summary>
    public sealed class InviteFriendsViewModel : ViewModelBase, IDisposable
    {
        private readonly string _sessionKey;
        private readonly IInvitationClient _invitationClient;
        private readonly ProfilePictureImageService _pictureService;
        private readonly Action _onClose;
        private readonly ILogger<InviteFriendsViewModel> _logger;
        private SocialSubscription _subscription;
        private BackgroundJob<SocialSubscription, bool> _subscriptionJob;
        private BackgroundJob<string, List<InvitableFriend>> _loadJob;
        private BackgroundJob<FriendRecord, bool> _sendJob;
        private BitmapImage _defaultAvatar;
        private string _statusMessage = string.Empty;
        private bool _isBusy;
        private bool _refreshQueued;
        private bool _preserveStatusOnRefresh;
        private bool _disposed;

        public ObservableCollection<FriendRecord> OnlineFriends { get; } =
            new ObservableCollection<FriendRecord>();

        public ObservableCollection<FriendRecord> OfflineFriends { get; } =
            new ObservableCollection<FriendRecord>();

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

        internal bool IsLoadingFriends
        {
            get
            {
                return _loadJob != null;
            }
        }

        public bool IsBusy
        {
            get
            {
                return _isBusy;
            }

            private set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    SendInviteCommand.RaiseCanExecuteChanged();
                    CloseInviteModalCommand.RaiseCanExecuteChanged();
                }
            }
        }

        public RelayCommand CloseInviteModalCommand { get; }

        public RelayCommand SendInviteCommand { get; }

        public InviteFriendsViewModel(
            string sessionKey,
            IInvitationClient invitationClient,
            ProfilePictureImageService pictureService,
            Action onClose)
        {
            _sessionKey = sessionKey;
            _invitationClient = invitationClient
                ?? throw new ArgumentNullException(nameof(invitationClient));
            _pictureService = pictureService
                ?? throw new ArgumentNullException(nameof(pictureService));
            _onClose = onClose;
            _logger = LoggerFactoryProvider.CreateLogger<InviteFriendsViewModel>();

            CloseInviteModalCommand = new RelayCommand(CloseModal, CanCloseModal);
            SendInviteCommand = new RelayCommand(SendInvite, CanSendInvite);
        }

        public void Activate()
        {
            if (_disposed || _subscription != null)
            {
                return;
            }

            StatusMessage = LanguageManager.Instance["Friends_lblLoading"];
            ConnectPresenceSubscription();
            RefreshFriends();
        }

        internal void RecoverPresence()
        {
            if (!_disposed && _subscription == null)
            {
                ConnectPresenceSubscription(true);
            }
        }

        public void RefreshFriends()
        {
            if (_disposed)
            {
                return;
            }

            if (IsLoadingFriends || _sendJob != null)
            {
                _refreshQueued = true;
                return;
            }

            _refreshQueued = false;
            _loadJob = new BackgroundJob<string, List<InvitableFriend>>(
                LoadFriendsOnWorker,
                _sessionKey,
                OnFriendsLoaded,
                OnFriendsLoadFailed);
            SendInviteCommand.RaiseCanExecuteChanged();
            BackgroundWork.Start(_loadJob);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            StopPresenceSubscription();
            _loadJob?.Cancel();
            _loadJob = null;
            _sendJob?.Cancel();
            _sendJob = null;
        }

        private void ConnectPresenceSubscription(bool recovering = false)
        {
            void OnOpened(bool connected, SocialSubscription subscription)
            {
                if (_disposed || !ReferenceEquals(_subscription, subscription))
                {
                    return;
                }

                _subscriptionJob = null;
                if (!connected)
                {
                    StopPresenceSubscription();
                }
                else if (recovering)
                {
                    RefreshFriends();
                }
            }

            _subscription = new SocialSubscription();
            _subscription.Changed += OnPresenceChanged;
            _subscription.Disconnected += OnPresenceDisconnected;
            _subscriptionJob = new BackgroundJob<SocialSubscription, bool>(
                OpenSubscriptionOnWorker,
                _subscription,
                OnOpened,
                OnSubscriptionFailed);
            BackgroundWork.Start(_subscriptionJob);
        }

        private bool OpenSubscriptionOnWorker(SocialSubscription subscription)
        {
            return subscription.Open(_sessionKey);
        }

        private void OnSubscriptionFailed(Exception ex, SocialSubscription subscription)
        {
            _logger.LogWarning(
                "Presence updates for invitations could not connect ({ErrorType}).",
                ex.GetType().Name);
            if (ReferenceEquals(_subscription, subscription))
            {
                StopPresenceSubscription();
            }
        }

        private void StopPresenceSubscription()
        {
            SocialSubscription subscription = _subscription;
            if (subscription == null)
            {
                return;
            }

            _subscription = null;
            subscription.RequestStop();
            subscription.Changed -= OnPresenceChanged;
            subscription.Disconnected -= OnPresenceDisconnected;
            _subscriptionJob?.Cancel();
            _subscriptionJob = null;

            BackgroundJob<SocialSubscription, bool> cleanup =
                new BackgroundJob<SocialSubscription, bool>(
                    CloseSubscriptionOnWorker,
                    subscription,
                    OnSubscriptionClosed,
                    OnSubscriptionCloseFailed);
            BackgroundWork.Start(cleanup);
        }

        private static bool CloseSubscriptionOnWorker(SocialSubscription subscription)
        {
            subscription.Close();
            return true;
        }

        private static void OnSubscriptionClosed(bool closed, SocialSubscription subscription)
        {
            // No UI update is required after closing the presence channel.
        }

        private void OnSubscriptionCloseFailed(Exception ex, SocialSubscription subscription)
        {
            _logger.LogDebug(
                "Invitation presence subscription could not close ({ErrorType}).",
                ex.GetType().Name);
        }

        private void OnPresenceChanged(SocialSubscription subscription)
        {
            Application.Current?.Dispatcher?.BeginInvoke(
                new Action<SocialSubscription>(HandlePresenceChangedOnUi),
                subscription);
        }

        private void HandlePresenceChangedOnUi(SocialSubscription subscription)
        {
            if (!_disposed && ReferenceEquals(_subscription, subscription))
            {
                RefreshFriends();
            }
        }

        private void OnPresenceDisconnected(SocialSubscription subscription)
        {
            Application.Current?.Dispatcher?.BeginInvoke(
                new Action<SocialSubscription>(HandlePresenceDisconnectedOnUi),
                subscription);
        }

        private void HandlePresenceDisconnectedOnUi(SocialSubscription subscription)
        {
            if (!_disposed && ReferenceEquals(_subscription, subscription))
            {
                StopPresenceSubscription();
            }
        }

        private List<InvitableFriend> LoadFriendsOnWorker(string sessionKey)
        {
            List<InvitableFriend> friends = _invitationClient.GetInvitableFriends(sessionKey)
                ?? throw new InvalidOperationException();
            foreach (InvitableFriend friend in friends)
            {
                if (friend == null || friend.PlayerId <= 0
                    || string.IsNullOrWhiteSpace(friend.Username))
                {
                    throw new InvalidOperationException();
                }
            }

            return friends;
        }

        private void OnFriendsLoaded(List<InvitableFriend> friends, string sessionKey)
        {
            _loadJob = null;
            if (_disposed)
            {
                return;
            }

            OnlineFriends.Clear();
            OfflineFriends.Clear();
            foreach (InvitableFriend friend in friends)
            {
                FriendRecord record = new FriendRecord
                {
                    PlayerId = friend.PlayerId,
                    Username = friend.Username,
                    Avatar = GetAvatar(friend.Picture),
                    IsInvited = friend.IsInvited
                };
                if (friend.IsOnline)
                {
                    OnlineFriends.Add(record);
                }
                else
                {
                    OfflineFriends.Add(record);
                }
            }

            if (_preserveStatusOnRefresh)
            {
                _preserveStatusOnRefresh = false;
            }
            else
            {
                StatusMessage = string.Empty;
            }

            SendInviteCommand.RaiseCanExecuteChanged();
            if (_refreshQueued)
            {
                RefreshFriends();
            }
        }

        private void OnFriendsLoadFailed(Exception ex, string sessionKey)
        {
            _loadJob = null;
            if (_disposed)
            {
                return;
            }

            _logger.LogWarning(
                "Invitable friends could not load ({ErrorType}).",
                ex.GetType().Name);
            _preserveStatusOnRefresh = false;
            StatusMessage = LanguageManager.Instance[GetFailureMessageKey(ex)];
            SendInviteCommand.RaiseCanExecuteChanged();
            if (_refreshQueued)
            {
                RefreshFriends();
            }
        }

        private bool CanCloseModal()
        {
            return !IsBusy;
        }

        private void CloseModal()
        {
            if (!CanCloseModal())
            {
                return;
            }

            Dispose();
            _onClose?.Invoke();
        }

        private bool CanSendInvite(object parameter)
        {
            return !_disposed
                && !IsBusy
                && !IsLoadingFriends
                && parameter is FriendRecord friend
                && friend.CanInvite
                && (OnlineFriends.Contains(friend) || OfflineFriends.Contains(friend));
        }

        private void SendInvite(object parameter)
        {
            if (!CanSendInvite(parameter) || !(parameter is FriendRecord friend))
            {
                return;
            }

            IsBusy = true;
            _preserveStatusOnRefresh = false;
            StatusMessage = string.Empty;
            _sendJob = new BackgroundJob<FriendRecord, bool>(
                SendInviteOnWorker,
                friend,
                OnInviteSent,
                OnInviteFailed);
            BackgroundWork.Start(_sendJob);
        }

        private bool SendInviteOnWorker(FriendRecord friend)
        {
            return _invitationClient.SendLobbyInvitation(_sessionKey, friend.PlayerId);
        }

        private void OnInviteSent(bool sent, FriendRecord friend)
        {
            _sendJob = null;
            if (_disposed)
            {
                return;
            }

            MarkFriendInvited(friend);
            IsBusy = false;
            if (_refreshQueued)
            {
                RefreshFriends();
            }
        }

        private void OnInviteFailed(Exception ex, FriendRecord friend)
        {
            _sendJob = null;
            if (_disposed)
            {
                return;
            }

            _logger.LogWarning(
                "Lobby invitation failed ({ErrorType}).",
                ex.GetType().Name);
            StatusMessage = LanguageManager.Instance[GetFailureMessageKey(ex)];
            IsBusy = false;
            if (_refreshQueued || ex is FaultException<LobbyIssue>)
            {
                _preserveStatusOnRefresh = true;
                RefreshFriends();
            }
        }

        private void MarkFriendInvited(FriendRecord friend)
        {
            if (ReplaceInvitedFriend(OnlineFriends, friend))
            {
                return;
            }

            ReplaceInvitedFriend(OfflineFriends, friend);
        }

        private static bool ReplaceInvitedFriend(
            ObservableCollection<FriendRecord> friends,
            FriendRecord target)
        {
            for (int index = 0; index < friends.Count; index++)
            {
                if (friends[index].PlayerId == target.PlayerId)
                {
                    friends[index] = new FriendRecord
                    {
                        PlayerId = target.PlayerId,
                        Username = target.Username,
                        Avatar = target.Avatar,
                        IsInvited = true
                    };
                    return true;
                }
            }

            return false;
        }

        private BitmapImage GetAvatar(byte[] content)
        {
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

        private static string GetFailureMessageKey(Exception ex)
        {
            FaultException<LobbyIssue> lobbyFault = ex as FaultException<LobbyIssue>;
            if (lobbyFault != null)
            {
                switch (lobbyFault.Detail)
                {
                    case LobbyIssue.LobbyFull:
                        return "Lobby_msgFull";
                    case LobbyIssue.AlreadyStarted:
                        return "Lobby_msgStarted";
                    case LobbyIssue.PlayerAlreadyInLobby:
                        return "Lobby_msgAlreadyJoined";
                    case LobbyIssue.PlayerExpelled:
                        return "MessageRooms_msgPreviouslyKicked";
                    default:
                        return "Lobby_msgUnavailable";
                }
            }

            if (FailureDialogs.IsConnectionFailure(ex))
            {
                return "Global_msgConnectionError";
            }

            return "InviteByEmail_msgSendFailed";
        }
    }
}