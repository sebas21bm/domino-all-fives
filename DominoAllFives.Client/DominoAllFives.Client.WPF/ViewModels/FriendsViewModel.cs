using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ServiceModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Threading;
using DominoAllFives.Client.WPF.Services.Wcf.Services;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFivesService;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.ViewModels
{
    /// <summary>Loads and updates the signed-in player's social lists.</summary>
    public sealed class FriendsViewModel : ViewModelBase
    {
        private readonly PlayerSession _session;
        private readonly string _sessionKey;
        private readonly SocialClient _client;
        private readonly IFrameNavigationService _navigation;
        private readonly SessionLifecycle _sessionLifecycle;
        private readonly IDialogService _dialogs;
        private readonly ProfilePictureImageService _pictures;
        private readonly ILogger<FriendsViewModel> _logger;
        private SocialSubscription _subscription;
        private BackgroundJob<SocialSubscription, bool> _subscriptionJob;
        private BackgroundJob<string, SocialSnapshot> _snapshotJob;
        private BackgroundJob<(string Text, int Revision), List<SocialPlayer>> _searchJob;
        private BackgroundJob<(SocialAction Action, int Id), SocialOutcome> _changeJob;
        private BackgroundJob<int, PlayerProfile> _requestPictureJob;
        private int? _picturePlayerId;
        private BitmapImage _requestPicture;
        private BitmapImage _defaultAvatar;
        private bool _active;
        private bool _snapshotPending;
        private bool _searchPending;
        private bool _snapshotLoaded;
        private string _snapshotErrorKey;
        private bool _subscriptionFailed;
        private bool _heartbeatFailed;
        private bool _reconciling;
        private bool _confirmationOpen;
        private bool _searchCompleted;
        private int _searchRevision;
        private string _submittedSearch;
        private string _searchText;
        private string _searchMessageKey;
        private Section _section;
        private SocialPlayerRow _selectedFriend;
        private SocialPlayerRow _selectedResult;
        private SocialPlayerRow _selectedReceivedRequest;

        public ObservableCollection<SocialPlayerRow> Friends { get; } =
            new ObservableCollection<SocialPlayerRow>();

        public ObservableCollection<SocialPlayerRow> SearchResults { get; } =
            new ObservableCollection<SocialPlayerRow>();

        public ObservableCollection<SocialPlayerRow> SentRequests { get; } =
            new ObservableCollection<SocialPlayerRow>();

        public ObservableCollection<SocialPlayerRow> ReceivedRequests { get; } =
            new ObservableCollection<SocialPlayerRow>();

        public bool IsFriendsListVisible
        {
            get
            {
                return _section == Section.Friends;
            }
        }

        public bool IsAddFriendsVisible
        {
            get
            {
                return _section == Section.Search;
            }
        }

        public bool IsFriendRequestsVisible
        {
            get
            {
                return _section == Section.Received;
            }
        }

        public bool HasNoFriends
        {
            get
            {
                return _snapshotLoaded && Friends.Count == 0;
            }
        }

        public bool HasNoSentRequests
        {
            get
            {
                return _snapshotLoaded && SentRequests.Count == 0;
            }
        }

        public bool HasNoReceivedRequests
        {
            get
            {
                return _snapshotLoaded && ReceivedRequests.Count == 0;
            }
        }

        public bool HasSelectedReceivedRequest
        {
            get
            {
                return SelectedReceivedRequest != null;
            }
        }

        public BitmapImage SelectedRequestAvatar
        {
            get
            {
                if (SelectedReceivedRequest?.PlayerId == _picturePlayerId
                    && _requestPicture != null)
                {
                    return _requestPicture;
                }

                return SelectedReceivedRequest?.Avatar;
            }
        }

        public string SearchText
        {
            get
            {
                return _searchText;
            }
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    InvalidateSearch();
                }
            }
        }

        public SocialPlayerRow SelectedFriend
        {
            get
            {
                return _selectedFriend;
            }
            set
            {
                if (SetProperty(ref _selectedFriend, value))
                {
                    UpdateCommands();
                }
            }
        }

        public SocialPlayerRow SelectedResult
        {
            get
            {
                return _selectedResult;
            }
            set
            {
                if (SetProperty(ref _selectedResult, value))
                {
                    OnPropertyChanged(nameof(SearchActionText));
                    UpdateCommands();
                }
            }
        }

        public SocialPlayerRow SelectedReceivedRequest
        {
            get
            {
                return _selectedReceivedRequest;
            }
            set
            {
                if (SetProperty(ref _selectedReceivedRequest, value))
                {
                    OnPropertyChanged(nameof(HasSelectedReceivedRequest));
                    OnPropertyChanged(nameof(SelectedRequestAvatar));
                    LoadSelectedRequestPicture();
                    UpdateCommands();
                }
            }
        }

        public string SearchActionText
        {
            get
            {
                SocialRelationship relationship =
                    SelectedResult?.Relationship ?? SocialRelationship.None;
                return LanguageManager.Instance[SocialRelationshipLabels.RequestAction(
                    relationship)];
            }
        }

        public string StatusMessage
        {
            get
            {
                if (_heartbeatFailed)
                {
                    return LanguageManager.Instance["Global_msgConnectionError"];
                }

                if (_snapshotErrorKey != null)
                {
                    return LanguageManager.Instance[_snapshotErrorKey];
                }

                if (!_snapshotLoaded)
                {
                    return LanguageManager.Instance["Friends_lblLoading"];
                }

                return _subscriptionFailed
                    ? LanguageManager.Instance["Friends_lblUpdatesUnavailable"] : string.Empty;
            }
        }

        public string SearchMessage
        {
            get
            {
                if (_searchMessageKey != null)
                {
                    return LanguageManager.Instance[_searchMessageKey];
                }

                if (_searchJob != null)
                {
                    return string.Empty;
                }

                return _searchCompleted && SearchResults.Count == 0
                    ? LanguageManager.Instance["Friends_lblPlayerNotFound"] : string.Empty;
            }
        }

        public RelayCommand ShowFriendsListCommand { get; }
        public RelayCommand ShowAddFriendsCommand { get; }
        public RelayCommand ShowFriendRequestsCommand { get; }
        public RelayCommand GoBackCommand { get; }
        public RelayCommand RefreshCommand { get; }
        public RelayCommand SearchCommand { get; }
        public RelayCommand ViewProfileCommand { get; }
        public RelayCommand SearchActionCommand { get; }
        public RelayCommand RemoveFriendCommand { get; }
        public RelayCommand CancelRequestCommand { get; }
        public RelayCommand AcceptRequestCommand { get; }
        public RelayCommand RejectRequestCommand { get; }

        internal FriendsViewModel(
            PlayerSession session, IFrameNavigationService navigation,
                SessionLifecycle sessionLifecycle,
            SocialClient client, IDialogService dialogs, ProfilePictureImageService pictures)
        {
            _session = session;
            _sessionKey = session.SessionKey;
            _navigation = navigation;
            _sessionLifecycle = sessionLifecycle;
            _client = client;
            _dialogs = dialogs;
            _pictures = pictures;
            _logger = LoggerFactoryProvider.CreateLogger<FriendsViewModel>();

            void ShowFriends()
            {
                Show(Section.Friends);
            }

            ShowFriendsListCommand = new RelayCommand(ShowFriends);

            void ShowSearch()
            {
                Show(Section.Search);
            }

            ShowAddFriendsCommand = new RelayCommand(ShowSearch);

            void ShowReceived()
            {
                Show(Section.Received);
            }

            ShowFriendRequestsCommand = new RelayCommand(ShowReceived);
            GoBackCommand = new RelayCommand(_navigation.GoBack, CanGoBack);
            RefreshCommand = new RelayCommand(Refresh, CanRefresh);
            SearchCommand = new RelayCommand(Search, CanSearch);
            ViewProfileCommand = new RelayCommand(ViewProfile, CanViewProfile);
            SearchActionCommand = new RelayCommand(ApplySearchAction, CanApplySearchAction);
            RemoveFriendCommand = new RelayCommand(RemoveFriend, CanRemoveFriend);
            CancelRequestCommand = new RelayCommand(CancelRequest, CanCancelRequest);
            AcceptRequestCommand = new RelayCommand(AcceptRequest, CanResolveRequest);
            RejectRequestCommand = new RelayCommand(RejectRequest, CanResolveRequest);
        }

        internal void Activate()
        {
            if (_active || !_session.HasAccountSession || _session.SessionKey != _sessionKey)
            {
                return;
            }

            _active = true;
            _reconciling = true;
            _sessionLifecycle.HeartbeatCompleted += OnHeartbeatCompleted;
            _session.SessionChanged += Deactivate;
            Connect();
            UpdateCommands();
        }

        internal void Deactivate()
        {
            if (!_active)
            {
                return;
            }

            _active = false;
            _sessionLifecycle.HeartbeatCompleted -= OnHeartbeatCompleted;
            _session.SessionChanged -= Deactivate;
            StopSubscription();
            CancelReads();
            _changeJob?.Cancel();
            _requestPictureJob?.Cancel();
            _changeJob = null;
            _requestPictureJob = null;
            _picturePlayerId = null;
            _requestPicture = null;
            _confirmationOpen = false;
        }

        private static bool CloseSubscription(SocialSubscription subscription)
        {
            subscription.Close();
            return true;
        }

        private static void CompleteClose(bool closed, SocialSubscription subscription)
        {
        }

        private static SocialPlayerRow FindPlayer(
            ObservableCollection<SocialPlayerRow> rows, int? playerId)
        {
            foreach (SocialPlayerRow row in rows)
            {
                if (row.PlayerId == playerId)
                {
                    return row;
                }
            }

            return null;
        }

        private static string SocialReadError(Exception error)
        {
            if (error is FaultException<AccessIssue> access)
            {
                return SocialActionFeedback.AccessMessage(access.Detail);
            }

            return FailureDialogs.IsConnectionFailure(error)
                ? "Global_msgConnectionError"
                : "MessageFriends_msgLoadFriendsError";
        }

        private static void UpdateCommands()
        {
            CommandManager.InvalidateRequerySuggested();
        }

        private bool HasCurrentSession()
        {
            return _active && _session.SessionKey == _sessionKey;
        }

        private void Show(Section section)
        {
            if (_section == section)
            {
                return;
            }

            _section = section;
            OnPropertyChanged(nameof(IsFriendsListVisible));
            OnPropertyChanged(nameof(IsAddFriendsVisible));
            OnPropertyChanged(nameof(IsFriendRequestsVisible));
            if (section != Section.Search)
            {
                RefreshLists();
            }
            else
            {
                RequestSearch();
            }
        }

        private void Connect()
        {
            _subscription = new SocialSubscription();
            _subscription.Changed += QueueSocialChange;
            _subscription.Disconnected += QueueDisconnection;
            _subscriptionJob = new BackgroundJob<SocialSubscription, bool>(
                OpenSubscription, _subscription, CompleteSubscription, FailSubscription);
            BackgroundWork.Start(_subscriptionJob);
        }

        private bool OpenSubscription(SocialSubscription subscription)
        {
            return subscription.Open(_sessionKey);
        }

        private void CompleteSubscription(bool connected, SocialSubscription subscription)
        {
            if (!ReferenceEquals(_subscription, subscription) || !HasCurrentSession())
            {
                return;
            }

            _subscriptionJob = null;
            _subscriptionFailed = !connected;
            if (!connected)
            {
                StopSubscription();
            }

            RefreshLists();
        }

        private void FailSubscription(Exception error, SocialSubscription subscription)
        {
            _logger.LogWarning("Social updates could not connect ({ErrorType}).",
                error.GetType().Name);
            CompleteSubscription(false, subscription);
        }

        private void StopSubscription()
        {
            SocialSubscription subscription = _subscription;
            if (subscription == null)
            {
                return;
            }

            _subscription = null;
            subscription.RequestStop();
            subscription.Changed -= QueueSocialChange;
            subscription.Disconnected -= QueueDisconnection;
            _subscriptionJob?.Cancel();
            _subscriptionJob = null;

            BackgroundJob<SocialSubscription, bool> cleanup =
                new BackgroundJob<SocialSubscription, bool>(
                CloseSubscription, subscription, CompleteClose, FailClose);
            BackgroundWork.Start(cleanup);
        }

        private void FailClose(Exception error, SocialSubscription subscription)
        {
            _logger.LogWarning("Social subscription could not close ({ErrorType}).",
                error.GetType().Name);
        }

        private void QueueSocialChange(SocialSubscription subscription)
        {
            Application.Current.Dispatcher.BeginInvoke(
                new Action<SocialSubscription>(RefreshFromSubscription), subscription);
        }

        private void RefreshFromSubscription(SocialSubscription subscription)
        {
            if (ReferenceEquals(_subscription, subscription) && HasCurrentSession())
            {
                if (_subscriptionJob == null)
                {
                    RefreshLists();
                }
            }
        }

        private void QueueDisconnection(SocialSubscription subscription)
        {
            Application.Current.Dispatcher.BeginInvoke(
                new Action<SocialSubscription>(HandleDisconnection), subscription);
        }

        private void HandleDisconnection(SocialSubscription subscription)
        {
            if (!ReferenceEquals(_subscription, subscription) || _subscriptionJob != null)
            {
                return;
            }

            _subscriptionFailed = true;
            StopSubscription();
            OnPropertyChanged(nameof(StatusMessage));
        }

        private void OnHeartbeatCompleted(bool connected)
        {
            if (!HasCurrentSession())
            {
                return;
            }

            if (!connected)
            {
                _heartbeatFailed = true;
                StopSubscription();
            }
            else
            {
                bool needsRefresh = _heartbeatFailed || _snapshotErrorKey != null
                    || (_submittedSearch != null && _searchMessageKey != null);
                _heartbeatFailed = false;
                if (_subscription == null)
                {
                    Connect();
                }
                else if (needsRefresh)
                {
                    RefreshLists();
                }
            }

            OnPropertyChanged(nameof(StatusMessage));
            UpdateCommands();
        }

        private void Refresh()
        {
            if (!CanRefresh())
            {
                return;
            }

            if (_subscription == null)
            {
                Connect();
                return;
            }

            RefreshLists();
        }

        private void RefreshLists()
        {
            _snapshotPending = true;
            StartSnapshot();
            RequestSearch();
            OnPropertyChanged(nameof(StatusMessage));
        }

        private void StartSnapshot()
        {
            if (!_snapshotPending || _snapshotJob != null || _changeJob != null)
            {
                return;
            }

            _snapshotPending = false;
            _snapshotJob = new BackgroundJob<string, SocialSnapshot>(
                GetSnapshot, _sessionKey, CompleteSnapshot, FailSnapshot);
            BackgroundWork.Start(_snapshotJob);
        }

        private SocialSnapshot GetSnapshot(string sessionKey)
        {
            SocialSnapshot snapshot = _client.GetSnapshot(sessionKey);
            ValidateSnapshot(snapshot);
            return snapshot;
        }

        internal static void ValidateSnapshot(SocialSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new InvalidOperationException();
            }

            ValidatePlayers(snapshot.Friends);
            ValidateRequests(snapshot.Received);
            ValidateRequests(snapshot.Sent);
        }

        private static void ValidatePlayers(List<SocialPlayer> players)
        {
            if (players == null || players.Contains(null))
            {
                throw new InvalidOperationException();
            }
        }

        private static void ValidateRequests(IEnumerable<SocialRequest> requests)
        {
            if (requests == null)
            {
                throw new InvalidOperationException();
            }

            foreach (SocialRequest request in requests)
            {
                if (request?.Player == null)
                {
                    throw new InvalidOperationException();
                }
            }
        }

        private void CompleteSnapshot(SocialSnapshot snapshot, string sessionKey)
        {
            _snapshotJob = null;
            int? friendId = SelectedFriend?.PlayerId;
            int? requestId = SelectedReceivedRequest?.RequestId;
            // A new snapshot can carry a changed or removed avatar for the same player.
            _requestPictureJob?.Cancel();
            _requestPictureJob = null;
            _picturePlayerId = null;
            _requestPicture = null;
            FillPlayers(Friends, snapshot.Friends);
            FillRequests(ReceivedRequests, snapshot.Received);
            FillRequests(SentRequests, snapshot.Sent);
            SelectedFriend = FindPlayer(Friends, friendId);
            SelectedReceivedRequest = FindRequest(requestId);
            _snapshotErrorKey = null;
            _snapshotLoaded = true;
            OnPropertyChanged(nameof(HasNoFriends));
            OnPropertyChanged(nameof(HasNoReceivedRequests));
            OnPropertyChanged(nameof(HasNoSentRequests));
            OnPropertyChanged(nameof(StatusMessage));
            CompleteRefresh();
            StartSnapshot();
        }

        private void FailSnapshot(Exception error, string sessionKey)
        {
            _snapshotJob = null;
            _snapshotErrorKey = SocialReadError(error);
            if (FailureDialogs.IsConnectionFailure(error))
            {
                _subscriptionFailed = true;
                StopSubscription();
            }

            _logger.LogWarning("Social lists could not load ({ErrorType}).", error.GetType().Name);
            OnPropertyChanged(nameof(StatusMessage));
            UpdateCommands();
        }

        private void FillPlayers(
            ObservableCollection<SocialPlayerRow> rows, IEnumerable<SocialPlayer> players)
        {
            rows.Clear();
            foreach (SocialPlayer player in players)
            {
                rows.Add(new SocialPlayerRow(player, GetAvatar(player.Picture)));
            }
        }

        private void FillRequests(
            ObservableCollection<SocialPlayerRow> rows, IEnumerable<SocialRequest> requests)
        {
            rows.Clear();
            foreach (SocialRequest request in requests)
            {
                SocialPlayer player = request.Player;
                rows.Add(new SocialPlayerRow(
                    player, GetAvatar(player.Picture), request.IdRequest, request.Timestamp));
            }
        }

        private BitmapImage GetAvatar(byte[] content)
        {
            if (content != null)
            {
                return _pictures.GetProfilePicture(content);
            }

            if (_defaultAvatar == null)
            {
                _defaultAvatar = _pictures.GetProfilePicture(null);
            }

            return _defaultAvatar;
        }

        private void LoadSelectedRequestPicture()
        {
            int? playerId = SelectedReceivedRequest?.PlayerId;
            if (!playerId.HasValue || playerId == _picturePlayerId
                || (_requestPictureJob != null && _requestPictureJob.State == playerId))
            {
                return;
            }

            _requestPictureJob?.Cancel();
            _requestPictureJob = new BackgroundJob<int, PlayerProfile>(
                GetRequestProfile, playerId.Value, CompleteRequestPicture, FailRequestPicture);
            BackgroundWork.Start(_requestPictureJob);
        }

        private PlayerProfile GetRequestProfile(int playerId)
        {
            PlayerProfile profile = _client.GetPublicProfile(_sessionKey, playerId);
            if (profile?.Picture == null)
            {
                throw new InvalidOperationException();
            }

            return profile;
        }

        private void CompleteRequestPicture(PlayerProfile profile, int playerId)
        {
            _requestPictureJob = null;
            if (SelectedReceivedRequest?.PlayerId == playerId)
            {
                _picturePlayerId = playerId;
                _requestPicture = GetAvatar(profile.Picture?.ImageData);
                OnPropertyChanged(nameof(SelectedRequestAvatar));
            }
        }

        private void FailRequestPicture(Exception error, int playerId)
        {
            _requestPictureJob = null;
            if (SelectedReceivedRequest?.PlayerId == playerId)
            {
                _picturePlayerId = playerId;
                _requestPicture = GetAvatar(Array.Empty<byte>());
                OnPropertyChanged(nameof(SelectedRequestAvatar));
            }

            _logger.LogDebug("Friend request avatar could not load ({ErrorType}).",
                error.GetType().Name);
        }

        private SocialPlayerRow FindRequest(int? requestId)
        {
            foreach (SocialPlayerRow row in ReceivedRequests)
            {
                if (row.RequestId == requestId)
                {
                    return row;
                }
            }

            return null;
        }

        private void Search()
        {
            if (!CanSearch())
            {
                return;
            }

            _submittedSearch = SearchText.Trim();
            _searchMessageKey = null;
            RequestSearch();
        }

        private void InvalidateSearch()
        {
            _searchRevision++;
            _submittedSearch = null;
            _searchPending = false;
            _searchCompleted = false;
            _searchMessageKey = null;
            SearchResults.Clear();
            SelectedResult = null;
            OnPropertyChanged(nameof(SearchMessage));
            UpdateCommands();
        }

        private void RequestSearch()
        {
            if (_submittedSearch == null || !IsAddFriendsVisible)
            {
                return;
            }

            _searchPending = true;
            StartSearch();
        }

        private void StartSearch()
        {
            if (!_searchPending || _searchJob != null || _changeJob != null)
            {
                return;
            }

            _searchPending = false;
            _searchJob = new BackgroundJob<(string, int), List<SocialPlayer>>(
                SearchOnWorker, (_submittedSearch, _searchRevision), CompleteSearch, FailSearch);
            BackgroundWork.Start(_searchJob);
            OnPropertyChanged(nameof(SearchMessage));
            UpdateCommands();
        }

        private List<SocialPlayer> SearchOnWorker((string Text, int Revision) search)
        {
            List<SocialPlayer> players = _client.SearchPlayers(_sessionKey, search.Text);
            ValidatePlayers(players);
            return players;
        }

        private void CompleteSearch(List<SocialPlayer> players, (string Text, int Revision) search)
        {
            _searchJob = null;
            if (search.Revision == _searchRevision)
            {
                int? playerId = SelectedResult?.PlayerId;
                FillPlayers(SearchResults, players);
                SelectedResult = FindPlayer(SearchResults, playerId);
                _searchCompleted = true;
                _searchMessageKey = null;
            }

            ContinueAfterSearch();
        }

        private void FailSearch(Exception error, (string Text, int Revision) search)
        {
            _searchJob = null;
            if (search.Revision == _searchRevision)
            {
                SearchResults.Clear();
                SelectedResult = null;
                _searchCompleted = false;
                if (error is FaultException<AccessIssue> access)
                {
                    _searchMessageKey = SocialActionFeedback.AccessMessage(access.Detail);
                    _submittedSearch = null;
                    _searchPending = false;
                }
                else if (error is FaultException<SocialOutcome> fault
                    && fault.Detail == SocialOutcome.InvalidSearch)
                {
                    _searchMessageKey = "Friends_lblInvalidSearch";
                    _submittedSearch = null;
                    _searchPending = false;
                }
                else
                {
                    _logger.LogWarning("Social search failed ({ErrorType}).", error.GetType().Name);
                    _searchMessageKey = FailureDialogs.IsConnectionFailure(error)
                        ? "Global_msgConnectionError"
                        : "Friends_lblSearchFailure";
                }
            }

            ContinueAfterSearch();
        }

        private void ContinueAfterSearch()
        {
            OnPropertyChanged(nameof(SearchMessage));
            CompleteRefresh();
            StartSearch();
        }

        private void CompleteRefresh()
        {
            if (!_snapshotPending && _snapshotJob == null && _snapshotErrorKey == null)
            {
                _reconciling = false;
            }

            UpdateCommands();
        }

        private bool CanGoBack()
        {
            return _changeJob == null && !_confirmationOpen;
        }

        private bool CanRefresh()
        {
            return HasCurrentSession() && CanGoBack() && _subscriptionJob == null
                && _snapshotJob == null;
        }

        private bool CanSearch()
        {
            return HasCurrentSession() && CanGoBack() && !string.IsNullOrWhiteSpace(SearchText)
                && (_searchJob == null || _submittedSearch == null);
        }

        private bool CanViewProfile(object parameter)
        {
            return HasCurrentSession() && CanGoBack() && parameter is SocialPlayerRow;
        }

        private void ViewProfile(object parameter)
        {
            if (CanViewProfile(parameter) && parameter is SocialPlayerRow player)
            {
                _navigation.NavigateTo<PlayerProfileViewModel>(player.PlayerId);
            }
        }

        private bool CanChange()
        {
            return HasCurrentSession() && CanGoBack() && _snapshotLoaded
                && !_heartbeatFailed && _snapshotErrorKey == null && !_reconciling;
        }

        private bool CanApplySearchAction()
        {
            return CanChange() && _searchJob == null && SelectedResult != null
                && (SelectedResult.Relationship == SocialRelationship.None
                    || (SelectedResult.Relationship == SocialRelationship.Incoming
                        && SelectedResult.RequestId.HasValue));
        }

        private void ApplySearchAction()
        {
            if (CanApplySearchAction())
            {
                if (SelectedResult.Relationship == SocialRelationship.Incoming)
                {
                    Change(SocialAction.Accept, SelectedResult, SelectedResult.RequestId.Value);
                }
                else
                {
                    Change(SocialAction.Send, SelectedResult, SelectedResult.PlayerId);
                }
            }
        }

        private bool CanRemoveFriend()
        {
            return CanChange() && SelectedFriend != null;
        }

        private void RemoveFriend()
        {
            if (CanRemoveFriend())
            {
                Change(SocialAction.Remove, SelectedFriend, SelectedFriend.PlayerId);
            }
        }

        private bool CanCancelRequest(object parameter)
        {
            return CanChange() && parameter is SocialPlayerRow request
                && request.RequestId.HasValue;
        }

        private void CancelRequest(object parameter)
        {
            if (CanCancelRequest(parameter) && parameter is SocialPlayerRow request)
            {
                Change(SocialAction.Cancel, request, request.RequestId.Value);
            }
        }

        private bool CanResolveRequest()
        {
            return CanChange() && SelectedReceivedRequest?.RequestId != null;
        }

        private void AcceptRequest()
        {
            if (CanResolveRequest())
            {
                Change(SocialAction.Accept,
                    SelectedReceivedRequest, SelectedReceivedRequest.RequestId.Value);
            }
        }

        private void RejectRequest()
        {
            if (CanResolveRequest())
            {
                Change(SocialAction.Reject,
                    SelectedReceivedRequest, SelectedReceivedRequest.RequestId.Value);
            }
        }

        private void Change(SocialAction action, SocialPlayerRow player, int id)
        {
            DialogRequest confirmation = SocialActionFeedback.Confirmation(action, player.Username);
            (SocialAction, int) change = (action, id);
            if (confirmation == null)
            {
                StartChange(change);
                return;
            }

            _confirmationOpen = true;
            UpdateCommands();

            void ConfirmFriendshipChange()
            {
                ConfirmChange(change);
            }

            confirmation.OnAccept = ConfirmFriendshipChange;
            confirmation.OnCancel = CloseConfirmation;
            _dialogs.ShowDialog(confirmation);
        }

        private void ConfirmChange((SocialAction Action, int Id) change)
        {
            CloseConfirmation();
            if (CanChange())
            {
                StartChange(change);
            }
        }

        private void CloseConfirmation()
        {
            _confirmationOpen = false;
            UpdateCommands();
        }

        private void StartChange((SocialAction Action, int Id) change)
        {
            _reconciling = true;
            CancelReads();
            _changeJob = new BackgroundJob<(SocialAction, int), SocialOutcome>(
                ChangeOnWorker, change, CompleteChange, FailChange);
            BackgroundWork.Start(_changeJob);
            UpdateCommands();
        }

        private void CancelReads()
        {
            _snapshotJob?.Cancel();
            _snapshotJob = null;
            _snapshotPending = false;
            _searchJob?.Cancel();
            _searchJob = null;
            _searchPending = false;
        }

        private SocialOutcome ChangeOnWorker((SocialAction Action, int Id) change)
        {
            return _client.Apply(_sessionKey, change.Action, change.Id);
        }

        private void CompleteChange(SocialOutcome outcome, (SocialAction Action, int Id) change)
        {
            ReconcileChange(SocialActionFeedback.Result(change.Action, outcome));
        }

        private void FailChange(Exception error, (SocialAction Action, int Id) change)
        {
            _logger.LogWarning("Social change failed ({ErrorType}).", error.GetType().Name);
            ReconcileChange(SocialActionFeedback.Failure(error));
        }

        private void ReconcileChange(DialogRequest feedback)
        {
            _changeJob = null;
            SelectedResult = null;
            RefreshLists();
            UpdateCommands();
            if (feedback != null)
            {
                _dialogs.ShowDialog(feedback);
            }
        }

        private enum Section
        {
            Friends,
            Search,
            Received
        }
    }
}
