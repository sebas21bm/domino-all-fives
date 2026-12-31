using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Threading;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFivesService;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.ViewModels
{
    /// <summary>
    /// Provides ranking information for the rankings interface.
    /// </summary>
    public class RankingsViewModel : ViewModelBase
    {
        private IFrameNavigationService _navigationService;
        private IRankingClient _rankingService;
        private IDialogService _dialogService;
        private readonly PlayerSession _playerSession;
        private ProfilePictureImageService _profilePictureImageService;
        private ObservableCollection<PlayerRankingRecord> _leaderboard;
        private string _currentPlayerRank;
        private BackgroundJob<int?, Ranking> _request;
        private string _sessionKey;

        public ObservableCollection<PlayerRankingRecord> Leaderboard
        {
            get
            {
                return _leaderboard;
            }
            set
            {
                SetProperty(ref _leaderboard, value);
            }
        }

        public bool ShowPersonalRank
        {
            get
            {
                return _playerSession.IsAuthenticated;
            }
        }

        public string CurrentPlayerRank
        {
            get
            {
                return _currentPlayerRank;
            }
            set
            {
                SetProperty(ref _currentPlayerRank, value);
            }
        }

        public RelayCommand GoBackCommand { get; }

        public RankingsViewModel(PlayerSession playerSession)
        {
            _playerSession = playerSession;
            _leaderboard = new ObservableCollection<PlayerRankingRecord>();
            _currentPlayerRank = string.Empty;

            void NavigateBack(object unusedParameter)
            {
                _request?.Cancel();
                _navigationService.GoBack();
            }

            GoBackCommand = new RelayCommand(NavigateBack);
        }

        public void Initialize(
            IFrameNavigationService navigationService,
            IRankingClient rankingService,
            ProfilePictureImageService profilePictureImageService,
            IDialogService dialogService)
        {
            _request?.Cancel();
            _sessionKey = _playerSession.SessionKey;
            _navigationService = navigationService;
            _rankingService = rankingService;
            _profilePictureImageService = profilePictureImageService;
            _dialogService = dialogService;
            LoadRanking();
        }

        private void LoadRanking()
        {
            if (!_playerSession.IsAuthenticated && !_playerSession.IsGuest)
            {
                return;
            }

            _request = new BackgroundJob<int?, Ranking>(
                RetrieveRanking,
                _playerSession.PlayerId,
                CompleteRanking,
                HandleRankingFailure);
            BackgroundWork.Start(_request);
        }

        private Ranking RetrieveRanking(int? playerId)
        {
            List<RankingEntry> topPlayers = _rankingService.GetTopWinsRanking();
            if (topPlayers == null || topPlayers.Contains(null))
            {
                throw new InvalidOperationException();
            }

            int currentPlayerRank = playerId.HasValue
                ? _rankingService.GetWinsRankingPositionById(playerId.Value) : 0;
            return new Ranking(topPlayers, currentPlayerRank);
        }

        private void HandleRankingFailure(Exception ex, int? playerId)
        {
            _request = null;
            if (IsCurrentSession(playerId))
            {
                ShowRankingFailure(ex);
            }
        }

        private bool IsCurrentSession(int? playerId)
        {
            return _playerSession.SessionKey == _sessionKey
                && _playerSession.PlayerId == playerId
                && (_playerSession.IsAuthenticated || _playerSession.IsGuest);
        }

        private void CompleteRanking(Ranking rankingResult, int? playerId)
        {
            _request = null;
            if (!IsCurrentSession(playerId))
            {
                return;
            }

            Leaderboard.Clear();
            foreach (RankingEntry entry in rankingResult.TopPlayers)
            {
                Leaderboard.Add(
                    new PlayerRankingRecord
                    {
                        Rank = entry.Rank,
                        Username = entry.Username,
                        StatisticValue = entry.GamesWon,
                        Avatar = _profilePictureImageService.GetProfilePicture(
                            entry.Picture?.ImageData)
                    });
            }

            if (playerId.HasValue)
            {
                CurrentPlayerRank = rankingResult.CurrentPlayerRank > 0
                    ? rankingResult.CurrentPlayerRank.ToString() : "-";
            }
        }

        private void ShowRankingFailure(Exception ex)
        {
            LoggerFactoryProvider.CreateLogger<RankingsViewModel>().LogError(
                ex,
                "Ranking retrieval failed.");
            _dialogService.ShowDialog(
                FailureDialogs.ForTechnicalFailure(FailureDialogs.IsConnectionFailure(ex)));
        }
    }
}
