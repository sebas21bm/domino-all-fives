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
using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Windows.Media.Imaging;

namespace DominoAllFives.Client.WPF.ViewModels
{
    /// <summary>Shows the public profile and its available friendship action.</summary>
    public sealed class PlayerProfileViewModel : ViewModelBase
    {
        private readonly PlayerSession _session;
        private readonly string _sessionKey;
        private readonly int _playerId;
        private readonly IPlayerProfileClient _client;
        private readonly IFrameNavigationService _navigation;
        private readonly IDialogService _dialogs;
        private readonly ProfilePictureImageService _pictures;
        private readonly ILogger<PlayerProfileViewModel> _logger;
        private BackgroundJob<int, PlayerProfile> _profileJob;
        private BackgroundJob<string, SocialPlayer> _relationshipJob;
        private BackgroundJob<(SocialAction Action, int Id), SocialOutcome> _changeJob;
        private PlayerProfile _profile;
        private SocialPlayer _relationship;
        private string _statusKey;
        private bool _active;

        public string Username
        {
            get
            {
                return _profile?.Username;
            }
        }

        public BitmapImage AvatarSource { get; private set; }

        public int? Wins
        {
            get
            {
                return _profile?.Statistics.GamesWon;
            }
        }

        public int? TotalPoints
        {
            get
            {
                return _profile?.Statistics.TotalPointsScored;
            }
        }

        public int? GamesPlayed
        {
            get
            {
                return _profile?.Statistics.GamesPlayed;
            }
        }

        public bool HasProfile
        {
            get
            {
                return _profile != null;
            }
        }

        public bool HasRelationship
        {
            get
            {
                return _relationship != null;
            }
        }

        public string FriendshipActionText
        {
            get
            {
                if (!HasRelationship)
                {
                    return string.Empty;
                }

                string key = SocialRelationshipLabels.RequestAction(_relationship.Relationship);
                return LanguageManager.Instance[key];
            }
        }

        public string StatusMessage
        {
            get
            {
                return LanguageManager.Instance[_statusKey];
            }
        }

        public RelayCommand GoBackCommand { get; }
        public RelayCommand ReloadCommand { get; }
        public RelayCommand FriendshipActionCommand { get; }

        internal PlayerProfileViewModel(
            int playerId,
            PlayerSession session,
            IFrameNavigationService navigation,
            IPlayerProfileClient client,
            IDialogService dialogs,
            ProfilePictureImageService pictures)
        {
            _playerId = playerId;
            _session = session;
            _sessionKey = session.SessionKey;
            _navigation = navigation;
            _client = client;
            _dialogs = dialogs;
            _pictures = pictures;
            _logger = LoggerFactoryProvider.CreateLogger<PlayerProfileViewModel>();
            GoBackCommand = new RelayCommand(_navigation.GoBack, CanGoBack);
            ReloadCommand = new RelayCommand(LoadProfile, CanReload);
            FriendshipActionCommand = new RelayCommand(ChangeRelationship, CanChangeRelationship);
        }

        internal void Activate()
        {
            if (_active || !_session.HasAccountSession || _session.SessionKey != _sessionKey)
            {
                return;
            }

            _active = true;
            _session.SessionChanged += Deactivate;
            LoadProfile();
        }

        internal void Deactivate()
        {
            if (!_active)
            {
                return;
            }

            _active = false;
            _session.SessionChanged -= Deactivate;
            _profileJob?.Cancel();
            _relationshipJob?.Cancel();
            _changeJob?.Cancel();
            _profileJob = null;
            _relationshipJob = null;
            _changeJob = null;
        }

        private bool CanGoBack()
        {
            return _changeJob == null;
        }

        private bool CanReload()
        {
            return _active
                && _profileJob == null
                && _relationshipJob == null
                && _changeJob == null;
        }

        private void LoadProfile()
        {
            if (!CanReload())
            {
                return;
            }

            SetRelationship(null);
            SetStatus("Friends_lblLoading");
            _profileJob = new BackgroundJob<int, PlayerProfile>(
                GetProfile,
                _playerId,
                CompleteProfile,
                FailProfile);
            BackgroundWork.Start(_profileJob);
            ReloadCommand.RaiseCanExecuteChanged();
        }

        private PlayerProfile GetProfile(int playerId)
        {
            return _client.GetPublicProfile(_sessionKey, playerId);
        }

        private void CompleteProfile(PlayerProfile profile, int playerId)
        {
            _profileJob = null;
            _profile = profile;
            AvatarSource = _pictures.GetProfilePicture(profile.Picture?.ImageData);
            NotifyProfileChanged();
            LoadRelationship();
        }

        private void FailProfile(Exception error, int playerId)
        {
            _profileJob = null;
            _profile = null;
            AvatarSource = null;
            NotifyProfileChanged();
            ProfileFailureDialogs.HandleRemoteFailure(
                error,
                _logger,
                "Public profile",
                SetProfileFailure);
        }

        private void SetProfileFailure(ProfileIssue? issue, bool connectionFailure)
        {
            if (issue == ProfileIssue.PlayerNotFound)
            {
                SetStatus("Global_msgNotFound");
            }
            else if (connectionFailure)
            {
                SetStatus("Global_msgConnectionError");
            }
            else
            {
                SetStatus("Global_msgDefaultError");
            }
        }

        private void NotifyProfileChanged()
        {
            OnPropertyChanged(nameof(HasProfile));
            OnPropertyChanged(nameof(Username));
            OnPropertyChanged(nameof(AvatarSource));
            OnPropertyChanged(nameof(Wins));
            OnPropertyChanged(nameof(TotalPoints));
            OnPropertyChanged(nameof(GamesPlayed));
            ReloadCommand.RaiseCanExecuteChanged();
        }

        private void LoadRelationship()
        {
            _relationshipJob = new BackgroundJob<string, SocialPlayer>(
                FindRelationship,
                Username,
                CompleteRelationship,
                FailRelationship);
            BackgroundWork.Start(_relationshipJob);
            UpdateCommands();
        }

        private SocialPlayer FindRelationship(string username)
        {
            List<SocialPlayer> matches = _client.SearchPlayers(_sessionKey, username);
            foreach (SocialPlayer player in matches)
            {
                if (player.IdPlayer == _playerId)
                {
                    return player;
                }
            }

            return null;
        }

        private void CompleteRelationship(SocialPlayer player, string username)
        {
            _relationshipJob = null;
            SetRelationship(player);
            SetStatus(null);
        }

        private void FailRelationship(Exception error, string username)
        {
            _relationshipJob = null;
            _logger.LogWarning(
                "Profile relationship could not load ({ErrorType}).",
                error.GetType().Name);
            SetRelationship(null);
            if (error is FaultException<AccessIssue> access)
            {
                SetStatus(SocialActionFeedback.AccessMessage(access.Detail));
                return;
            }

            if (FailureDialogs.IsConnectionFailure(error))
            {
                SetStatus("Global_msgConnectionError");
            }
            else
            {
                SetStatus("Friends_lblSearchFailure");
            }
        }

        private bool CanChangeRelationship()
        {
            return _session.HasAccountSession
                && CanReload()
                && HasRelationship
                && (_relationship.Relationship == SocialRelationship.None
                    || (_relationship.Relationship == SocialRelationship.Incoming
                        && _relationship.RequestId.HasValue));
        }

        private void ChangeRelationship()
        {
            if (!CanChangeRelationship())
            {
                return;
            }

            (SocialAction, int) change = (SocialAction.Send, _playerId);
            if (_relationship.Relationship == SocialRelationship.Incoming)
            {
                change = (SocialAction.Accept, _relationship.RequestId.Value);
            }

            _changeJob = new BackgroundJob<(SocialAction, int), SocialOutcome>(
                ApplyChange,
                change,
                CompleteChange,
                FailChange);
            BackgroundWork.Start(_changeJob);
            UpdateCommands();
        }

        private SocialOutcome ApplyChange((SocialAction Action, int Id) change)
        {
            return _client.Apply(_sessionKey, change.Action, change.Id);
        }

        private void CompleteChange(SocialOutcome outcome, (SocialAction Action, int Id) change)
        {
            Reconcile(SocialActionFeedback.Result(change.Action, outcome));
        }

        private void FailChange(Exception error, (SocialAction Action, int Id) change)
        {
            _logger.LogWarning(
                "Profile social action failed ({ErrorType}).",
                error.GetType().Name);
            Reconcile(SocialActionFeedback.Failure(error));
        }

        private void Reconcile(DialogRequest feedback)
        {
            _changeJob = null;
            SetRelationship(null);
            LoadRelationship();
            if (feedback != null)
            {
                _dialogs.ShowDialog(feedback);
            }
        }

        private void SetRelationship(SocialPlayer player)
        {
            _relationship = player;
            OnPropertyChanged(nameof(HasRelationship));
            OnPropertyChanged(nameof(FriendshipActionText));
            UpdateCommands();
        }

        private void UpdateCommands()
        {
            GoBackCommand.RaiseCanExecuteChanged();
            ReloadCommand.RaiseCanExecuteChanged();
            FriendshipActionCommand.RaiseCanExecuteChanged();
        }

        private void SetStatus(string key)
        {
            _statusKey = key;
            OnPropertyChanged(nameof(StatusMessage));
        }
    }
}