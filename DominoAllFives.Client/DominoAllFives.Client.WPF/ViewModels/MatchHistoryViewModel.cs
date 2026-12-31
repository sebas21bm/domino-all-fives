using System;
using System.Collections.Generic;
using System.ServiceModel;
using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.Threading;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFives.Rules;
using DominoAllFivesService;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.ViewModels
{
    /// <summary>Loads completed matches for the signed-in player's profile.</summary>
    public sealed class MatchHistoryViewModel : ViewModelBase
    {
        private readonly PlayerSession _session;
        private readonly IMatchHistoryClient _client;
        private readonly Action<string, string> _endSession;
        private readonly string _sessionKey;
        private BackgroundJob<string, MatchHistory> _request;
        private int _beforeMatchId;

        public bool HasMore { get; private set; }
        public RelayCommand MoreCommand { get; }
        public RelayCommand GoBackCommand { get; }
        public RelayCommand RetryCommand { get; }
        public string Status { get; private set; }
        public bool CanRetry { get; private set; }
        public IReadOnlyList<MatchHistoryEntry> MatchHistoryEntries { get; private set; }
            = Array.Empty<MatchHistoryEntry>();

        public MatchHistoryViewModel(PlayerSession session, IMatchHistoryClient client,
            IFrameNavigationService navigation, Action<string, string> endSession)
        {
            _session = session;
            _client = client;
            _endSession = endSession;
            _sessionKey = session.SessionKey;

            void ReturnToMenu()
            {
                _request?.Cancel();
                navigation.GoBack();
            }

            GoBackCommand = new RelayCommand(ReturnToMenu);

            bool CanLoadMore()
            {
                return HasMore;
            }

            MoreCommand = new RelayCommand(LoadHistory, CanLoadMore);

            bool CanRetryLoad()
            {
                return CanRetry;
            }

            RetryCommand = new RelayCommand(LoadHistory, CanRetryLoad);
            LoadHistory();
        }

        private void LoadHistory()
        {
            if (!_session.HasAccountSession || _session.SessionKey != _sessionKey)
            {
                SetStatus("MessageAuthentication_msgSessionExpired", false);
                return;
            }

            if (_request != null)
            {
                return;
            }

            HasMore = false;
            OnPropertyChanged(nameof(HasMore));
            MoreCommand.RaiseCanExecuteChanged();
            SetStatus(string.Empty, false);

            MatchHistory FetchHistory(string key)
            {
                MatchHistory history = _client.GetMatchHistory(key, _beforeMatchId);
                ValidatePage(history);
                return history;
            }

            _request = new BackgroundJob<string, MatchHistory>(
                FetchHistory, _sessionKey, CompleteHistory, HandleFailure);
            BackgroundWork.Start(_request);
        }

        private static void ValidatePage(MatchHistory history)
        {
            if (history?.Matches == null)
            {
                throw new InvalidOperationException();
            }

            foreach (MatchRecord match in history.Matches)
            {
                if (match?.Participants == null || match.Participants.Contains(null))
                {
                    throw new InvalidOperationException();
                }
            }
        }

        private void CompleteHistory(MatchHistory history, string sessionKey)
        {
            _request = null;
            if (sessionKey != _session.SessionKey)
            {
                return;
            }

            int nextCursor = _beforeMatchId;
            List<MatchHistoryEntry> entries = new List<MatchHistoryEntry>(MatchHistoryEntries);
            foreach (MatchRecord match in history.Matches)
            {
                if (entries.Count - MatchHistoryEntries.Count == ServiceLimits.HistoryPageSize)
                {
                    HasMore = true;
                    break;
                }

                nextCursor = match.MatchId;
                entries.Add(new MatchHistoryEntry(match, LanguageManager.Instance.CurrentCulture));
            }

            _beforeMatchId = nextCursor;
            MatchHistoryEntries = entries;
            OnPropertyChanged(nameof(HasMore));
            MoreCommand.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(MatchHistoryEntries));
            SetStatus(entries.Count == 0 ? "History_msgEmpty" : string.Empty, false);
        }

        private void HandleFailure(Exception error, string sessionKey)
        {
            _request = null;
            if (sessionKey != _session.SessionKey)
            {
                return;
            }

            if (error is FaultException<AccessIssue>)
            {
                _endSession(sessionKey, "MessageAuthentication_msgSessionExpired");
                return;
            }

            LoggerFactoryProvider.CreateLogger<MatchHistoryViewModel>().LogWarning(
                error, "Match history retrieval failed.");
            bool connectionFailed = error is TimeoutException
                || (error is CommunicationException && !(error is FaultException));
            SetStatus(connectionFailed ? "Global_msgConnectionError" : "History_msgError", true);
        }

        private void SetStatus(string key, bool canRetry)
        {
            Status = key.Length == 0 ? string.Empty : LanguageManager.Instance[key];
            CanRetry = canRetry;
            OnPropertyChanged(nameof(Status));
            OnPropertyChanged(nameof(CanRetry));
            RetryCommand.RaiseCanExecuteChanged();
        }
    }
}
