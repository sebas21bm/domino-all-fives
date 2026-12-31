using System;
using System.Diagnostics;
using System.ServiceModel;
using System.Windows.Input;
using System.Windows.Threading;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services.Threading;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels;
using DominoAllFivesService;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.Services
{
    /// <summary>Renews the current server session independently of the active page.</summary>
    internal sealed class SessionLifecycle
    {
        private static readonly TimeSpan heartbeatInterval = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan sessionLifetime = TimeSpan.FromSeconds(90);

        private readonly PlayerSession _session;
        private readonly ISessionClient _client;
        private readonly IFrameNavigationService _navigation;
        private readonly IDialogService _dialogs;
        private readonly DispatcherTimer _heartbeat;
        private readonly Stopwatch _timeSinceRenewal = new Stopwatch();
        private readonly ILogger<SessionLifecycle> _logger =
            LoggerFactoryProvider.CreateLogger<SessionLifecycle>();
        private BackgroundJob<string, bool> _renewal;
        private string _logoutSessionKey;
        private bool _stopped;

        internal string LobbySessionKey { get; set; }

        internal bool IsLoggingOut
        {
            get
            {
                return _logoutSessionKey != null && _logoutSessionKey == _session.SessionKey;
            }
        }

        internal SessionLifecycle(
            PlayerSession session,
            ISessionClient client,
            IFrameNavigationService navigation,
            IDialogService dialogs)
        {
            _session = session;
            _client = client;
            _navigation = navigation;
            _dialogs = dialogs;
            _heartbeat = new DispatcherTimer
            {
                Interval = heartbeatInterval
            };
            _heartbeat.Tick += RenewCurrentSession;
            _session.SessionChanged += UpdateHeartbeat;
            UpdateHeartbeat();
        }

        internal event Action<bool> HeartbeatCompleted;

        internal bool CanLogout()
        {
            return !_stopped && !IsLoggingOut && _session.HasServerSession;
        }

        internal void Logout()
        {
            if (!CanLogout())
            {
                return;
            }

            string sessionKey = _session.SessionKey;
            _logoutSessionKey = sessionKey;
            CommandManager.InvalidateRequerySuggested();
            UpdateHeartbeat();
            BackgroundJob<string, bool> job = new BackgroundJob<string, bool>(
                LogoutOnWorker, sessionKey, CompleteLogout, HandleLogoutFailure);
            BackgroundWork.Start(job);
        }

        internal string StopMonitoring()
        {
            if (_stopped)
            {
                return null;
            }

            _stopped = true;
            _session.SessionChanged -= UpdateHeartbeat;
            _heartbeat.Tick -= RenewCurrentSession;
            UpdateHeartbeat();
            return IsLoggingOut ? null : _session.SessionKey;
        }

        internal void LogoutOnShutdown(string sessionKey)
        {
            if (sessionKey == null)
            {
                return;
            }

            try
            {
                _client.Logout(sessionKey);
            }
            catch (CommunicationException ex)
            {
                if (!IsInvalidSession(ex))
                {
                    _logger.LogWarning(ex, "Server logout could not be confirmed during shutdown.");
                }
            }
            catch (TimeoutException ex)
            {
                _logger.LogWarning(ex, "Server logout timed out during shutdown.");
            }
        }

        internal bool HandleExpiredGuestSession(string sessionKey, Exception error)
        {
            if (!_session.IsGuest || _session.SessionKey != sessionKey)
            {
                return false;
            }

            bool sessionRequired = error is FaultException<LobbyService.AccessIssue> lobbyFault
                    && lobbyFault.Detail == LobbyService.AccessIssue.SessionRequired
                || error is FaultException<MatchService.AccessIssue> matchFault
                    && matchFault.Detail == MatchService.AccessIssue.SessionRequired;
            if (sessionRequired)
            {
                EndSession(sessionKey, "MessageAuthentication_msgSessionExpired");
            }

            return sessionRequired;
        }

        internal void EndSession(string sessionKey, string messageKey)
        {
            if (_stopped || _session.SessionKey != sessionKey)
            {
                return;
            }

            if (LobbySessionKey == sessionKey
                && (messageKey == "MessageAuthentication_msgSessionExpired"
                || messageKey == "MessageAuthentication_msgHeartbeatLost"))
            {
                messageKey = "Lobby_msgSessionLost";
            }

            LobbySessionKey = null;
            _session.Clear();
            LanguageManager.Instance.RestoreDeviceLanguage();
            _navigation.NavigateAsRoot<HomePageViewModel>();
            if (messageKey != null)
            {
                _dialogs.ShowDialog(new DialogRequest
                {
                    Type = DialogType.Warning,
                    TitleKey = "Global_msgDefaultErrorTitle",
                    MessageKey = messageKey
                });
            }
        }

        private static bool IsInvalidSession(Exception error)
        {
            return error is FaultException<AccountIssue> fault
                && fault.Detail == AccountIssue.InvalidSession;
        }

        private void UpdateHeartbeat()
        {
            _renewal?.Cancel();
            _renewal = null;
            _heartbeat.Stop();
            _timeSinceRenewal.Reset();
            if (!_stopped && !IsLoggingOut && _session.HasServerSession)
            {
                _timeSinceRenewal.Start();
                _heartbeat.Start();
            }
        }

        private void RenewCurrentSession(object sender, EventArgs eventArgs)
        {
            if (!CanLogout())
            {
                return;
            }

            if (_renewal != null)
            {
                EndUnreachableSession(_session.SessionKey);
                return;
            }

            _renewal = new BackgroundJob<string, bool>(
                RenewOnWorker, _session.SessionKey, CompleteRenewal, HandleRenewalFailure);
            BackgroundWork.Start(_renewal);
        }

        private bool RenewOnWorker(string sessionKey)
        {
            _client.RenewSession(sessionKey);
            return true;
        }

        private void CompleteRenewal(bool renewed, string sessionKey)
        {
            if (_session.SessionKey == sessionKey)
            {
                _renewal = null;
                _timeSinceRenewal.Restart();
                HeartbeatCompleted?.Invoke(true);
            }
        }

        private void HandleRenewalFailure(Exception error, string sessionKey)
        {
            if (_session.SessionKey != sessionKey)
            {
                return;
            }

            _renewal = null;
            if (IsInvalidSession(error))
            {
                EndSession(sessionKey, "MessageAuthentication_msgSessionExpired");
                return;
            }

            _logger.LogWarning(error, "The current session could not be renewed.");
            HeartbeatCompleted?.Invoke(false);
            EndUnreachableSession(sessionKey);
        }

        private void EndUnreachableSession(string sessionKey)
        {
            if (_timeSinceRenewal.Elapsed >= sessionLifetime)
            {
                EndSession(sessionKey, "MessageAuthentication_msgHeartbeatLost");
            }
        }

        private bool LogoutOnWorker(string sessionKey)
        {
            _client.Logout(sessionKey);
            return true;
        }

        private void CompleteLogout(bool loggedOut, string sessionKey)
        {
            if (_logoutSessionKey == sessionKey)
            {
                _logoutSessionKey = null;
                EndSession(sessionKey, null);
            }
        }

        private void HandleLogoutFailure(Exception error, string sessionKey)
        {
            if (_logoutSessionKey != sessionKey)
            {
                return;
            }

            _logoutSessionKey = null;
            if (IsInvalidSession(error))
            {
                EndSession(sessionKey, null);
                return;
            }

            _logger.LogWarning(error, "Server logout could not be confirmed.");
            EndSession(sessionKey, "MessageAuthentication_msgLogoutUnconfirmed");
        }
    }
}
