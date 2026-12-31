using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.ServiceModel;
using System.Windows.Controls;
using System.Windows.Threading;
using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.Threading;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFivesService;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.ViewModels
{
    /// <summary>Requests and submits a registration code without blocking the dispatcher.</summary>
    public class VerifyEmailViewModel : ViewModelBase
    {
        private const int CodeLength = 6;
        private const int DefaultWaitSeconds = 120;

        private readonly AccountRegistration _registration;
        private readonly PlayerSession _playerSession;
        private readonly Action _onRegistered;
        private readonly Action _onBack;
        private readonly Action _onLogin;
        private readonly DispatcherTimer _timer;
        private IRegistrationClient _registrationClient;
        private IDialogService _dialogService;
        private ILogger<VerifyEmailViewModel> _logger;
        private Guid _verificationContext;
        private DateTime _resendAfter;
        private bool _isBusy;
        private bool _registrationOutcomeUnknown;
        private string _remainingWait = string.Empty;
        private readonly Func<Guid, string, int> _sendAccountCode;
        private readonly Action<Guid, string, string> _updateAccount;
        private readonly string _accountEmail;

        private readonly Action<Guid, string> _verifyRecovery;
        private bool _codeVerified;

        public bool ShowCurrentPassword
        {
            get
            {
                return IsEmailChange && _verificationContext == Guid.Empty;
            }
        }

        public bool ShowCode
        {
            get
            {
                return !ShowCurrentPassword && !_codeVerified;
            }
        }

        public bool ShowNewPassword
        {
            get
            {
                return _codeVerified;
            }
        }

        public string Email
        {
            get
            {
                return _registration?.Email ?? _accountEmail;
            }
        }

        public bool IsRecovery { get; }

        public bool IsEmailChange
        {
            get
            {
                return _updateAccount != null && !IsRecovery;
            }
        }

        public ObservableCollection<string> Digits { get; }
        public RelayCommand VerifyCodeCommand { get; }
        public RelayCommand ResendCodeCommand { get; }
        public RelayCommand CancelCommand { get; }

        public string RemainingWait
        {
            get
            {
                return _remainingWait;
            }
            private set
            {
                SetProperty(ref _remainingWait, value);
            }
        }

        private string VerificationFlow
        {
            get
            {
                if (IsRecovery)
                {
                    return "Recovery";
                }

                return IsEmailChange ? "EmailChange" : "Registration";
            }
        }

        public VerifyEmailViewModel(
            AccountRegistration registration, PlayerSession playerSession,
            Action onRegistered, Action onBack, Action onLogin)
        {
            _registration = registration;
            _playerSession = playerSession;
            _onRegistered = onRegistered;
            _onBack = onBack;
            _onLogin = onLogin;
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _timer.Tick += UpdateWait;
            Digits = new ObservableCollection<string>(new string[CodeLength]);

            bool CanVerify(object unused)
            {
                return CanVerifyCode();
            }

            VerifyCodeCommand = new RelayCommand(VerifyCode, CanVerify);

            bool CanSend(object unused)
            {
                return CanSendCode();
            }

            ResendCodeCommand = new RelayCommand(SendCode, CanSend);

            bool CanCancel()
            {
                return !_isBusy;
            }

            CancelCommand = new RelayCommand(GoBack, CanCancel);

            void OnDigitsChanged(
                object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs args)
            {
                VerifyCodeCommand.RaiseCanExecuteChanged();
            }

            Digits.CollectionChanged += OnDigitsChanged;
        }

        public VerifyEmailViewModel(string email, bool recovery, Func<Guid, string, int> send,
            Action<Guid, string, string> update, Action onComplete, Action onBack,
            Action<Guid, string> verifyRecovery = null)
            : this(null, null, onComplete, onBack, onBack)
        {
            _accountEmail = email;
            _verifyRecovery = recovery
                ? verifyRecovery ?? throw new ArgumentNullException(nameof(verifyRecovery))
                : null;
            IsRecovery = recovery;
            _sendAccountCode = send;
            _updateAccount = update;
        }

        public void Initialize(IRegistrationClient client, IDialogService dialogService,
            ILogger<VerifyEmailViewModel> logger)
        {
            _registrationClient = client;
            _dialogService = dialogService;
            _logger = logger;
        }

        internal static string RecoveryFailureKey(AccountIssue issue)
        {
            switch (issue)
            {
                case AccountIssue.PlayerNotFound: return "Recovery_msgUnknownEmail";
                case AccountIssue.RecoveryUnavailable: return "Recovery_msgUnavailable";
                case AccountIssue.Banned: return "Recovery_msgBanned";
                default: return null;
            }
        }

        private void SendCode(object parameter)
        {
            if (!CanSendCode())
            {
                return;
            }

            Guid context = Guid.NewGuid();
            string password = (parameter as PasswordBox)?.Password;
            if (IsEmailChange && string.IsNullOrWhiteSpace(password))
            {
                ShowAccountIssue(AccountIssue.IncorrectCurrentPassword);
                return;
            }

            int RequestCode(Guid request)
            {
                return _sendAccountCode == null
                    ? _registrationClient.SendRegistrationCode(_registration, request)
                    : _sendAccountCode(request, password);
            }

            BackgroundJob<Guid, int> job = new BackgroundJob<Guid, int>(
                RequestCode,
                context, CompleteSend, FailSend);
            SetBusy(true);
            BackgroundWork.Start(job);
        }

        private void CompleteSend(int waitSeconds, Guid context)
        {
            _verificationContext = context;
            ClearDigits();
            StartWait(waitSeconds);
            SetBusy(false);
        }

        private bool HandleExpiredSession(Exception error)
        {
            if (!(error is FaultException<AccessIssue> access)
                || access.Detail != AccessIssue.SessionRequired)
            {
                return false;
            }

            _logger.LogWarning("{Flow} rejected because the session expired.", VerificationFlow);
            SetBusy(false);
            ClearDigits();
            GoBack();
            _dialogService.ShowDialog(AccountFailureDialogs.SessionExpired());
            return true;
        }

        private void FailSend(Exception ex, Guid context)
        {
            if (HandleExpiredSession(ex))
            {
                return;
            }

            SetBusy(false);
            if (ex is FaultException<AccountIssue> accountFault)
            {
                if (IsRecovery && RecoveryFailureKey(accountFault.Detail) != null)
                {
                    GoBack();
                }

                ShowAccountIssue(accountFault.Detail);
                return;
            }

            if (ex is FaultException<RegistrationIssue> fault)
            {
                if (fault.Detail == RegistrationIssue.VerificationMailRejected ||
                    fault.Detail == RegistrationIssue.VerificationMailUncertain)
                {
                    StartWait(DefaultWaitSeconds);
                    ResendCodeCommand.RaiseCanExecuteChanged();
                }

                if (RegistrationFailureDialogs.RequiresAccountEdit(fault.Detail))
                {
                    GoBack();
                }

                _dialogService.ShowDialog(RegistrationFailureDialogs.ForIssue(fault.Detail));
                return;
            }

            _logger.LogError("{Flow} Send failed. Type: {ErrorType}. Stack: {StackTrace}",
                VerificationFlow, ex.GetType().Name, ex.StackTrace);
            if (FailureDialogs.IsConnectionFailure(ex))
            {
                // A lost reply may follow successful SMTP acceptance and activation.
                _verificationContext = context;
                SetBusy(false);
                ClearDigits();
                StartWait(DefaultWaitSeconds);
                ShowConnectionFailure("MessageVerification_msgSendOutcomeUnknown");
                return;
            }

            _dialogService.ShowDialog(FailureDialogs.ForTechnicalFailure(false));
        }

        private void VerifyCode(object parameter)
        {
            if (!CanVerifyCode())
            {
                return;
            }

            Guid context = _verificationContext;
            if (IsRecovery && !_codeVerified)
            {
                CheckRecoveryCode(context);
                return;
            }

            if (_updateAccount != null)
            {
                CompleteAccountChange(context, parameter as PasswordBox[]);
                return;
            }

            PlayerAccount RegisterAccount(string code)
            {
                return _registrationClient.Register(_registration, context, code);
            }

            BackgroundJob<string, PlayerAccount> job = new BackgroundJob<string, PlayerAccount>(
                RegisterAccount,
                string.Concat(Digits), CompleteRegistration, FailRegistration);
            SetBusy(true);
            BackgroundWork.Start(job);
        }

        private void CheckRecoveryCode(Guid context)
        {
            bool ValidateRecoveryCode(string code)
            {
                _verifyRecovery(context, code);
                return true;
            }

            void CompleteVerification(bool success, string code)
            {
                _codeVerified = true;
                SetBusy(false);
            }

            void FailVerification(Exception error, string code)
            {
                SetBusy(false);
                if (error is FaultException<AccountIssue> accountFault)
                {
                    ShowAccountIssue(accountFault.Detail);
                }
                else if (error is FaultException<RegistrationIssue> registrationFault)
                {
                    ClearDigits();
                    _dialogService.ShowDialog(
                        RegistrationFailureDialogs.ForIssue(registrationFault.Detail));
                }
                else
                {
                    _logger.LogError(
                        "Recovery verification failed: {ErrorType}. Stack: {StackTrace}",
                        error.GetType().Name, error.StackTrace);
                    _dialogService.ShowDialog(FailureDialogs.ForTechnicalFailure(
                        FailureDialogs.IsConnectionFailure(error)));
                }
            }

            BackgroundJob<string, bool> job = new BackgroundJob<string, bool>(
                ValidateRecoveryCode, string.Concat(Digits),
                    CompleteVerification, FailVerification);
            SetBusy(true);
            BackgroundWork.Start(job);
        }

        private void CompleteAccountChange(Guid context, PasswordBox[] passwords)
        {
            if (passwords == null || passwords.Any(box => box == null))
            {
                return;
            }

            string password = IsRecovery ? passwords[1].Password : passwords[0].Password;
            if (IsRecovery && (password.Length == 0 || password != passwords[2].Password))
            {
                _dialogService.ShowDialog(FailureDialogs.Create(DialogType.Warning,
                    "MessageAccount_msgIncorrectPasswordTitle",
                        "MessageAccount_msgIncorrectPassword"));
                return;
            }

            bool UpdateAccount(string code)
            {
                _updateAccount(context, code, password);
                return true;
            }

            void CompleteUpdate(bool success, string code)
            {
                _timer.Stop();
                DialogRequest dialog = FailureDialogs.Create(DialogType.Success,
                    "MessageVerification_msgEmailVerifiedTitle",
                    IsRecovery ? "MessageAccount_msgRecoveryComplete"
                        : "MessageAccount_msgEmailChangeComplete");
                dialog.OnAccept = _onRegistered;
                dialog.OnCancel = _onRegistered;
                _dialogService.ShowDialog(dialog);
            }

            void FailUpdate(Exception error, string code)
            {
                if (error is FaultException<AccountIssue> fault)
                {
                    SetBusy(false);
                    ShowAccountIssue(fault.Detail);
                }
                else
                {
                    FailRegistration(error, code);
                }
            }

            BackgroundJob<string, bool> job = new BackgroundJob<string, bool>(
                UpdateAccount, string.Concat(Digits), CompleteUpdate, FailUpdate);
            SetBusy(true);
            BackgroundWork.Start(job);
        }

        private void ShowAccountIssue(AccountIssue issue)
        {
            string reason = IsRecovery ? RecoveryFailureKey(issue) : null;
            if (reason != null)
            {
                _dialogService.ShowDialog(
                    FailureDialogs.Create(DialogType.Warning, reason + "Title", reason));
                return;
            }

            if (issue == AccountIssue.PlayerNotFound)
            {
                _dialogService.ShowDialog(FailureDialogs.Create(DialogType.Warning,
                    "MessageAccount_msgAccountNotFoundTitle", "MessageAccount_msgAccountNotFound"));
                return;
            }

            string key = "MessageAccount_msgWrongCurrentPassword";
            if (issue == AccountIssue.EmailUnchanged)
            {
                key = "MessageAccount_msgEmailUnchanged";
            }
            else if (issue == AccountIssue.InvalidPassword)
            {
                key = "MessageAccount_msgUnsafePassword";
            }

            _dialogService.ShowDialog(
                FailureDialogs.Create(DialogType.Warning, key + "Title", key));
        }

        private void CompleteRegistration(PlayerAccount account, string code)
        {
            if (account == null || account.PlayerId <= 0
                || string.IsNullOrWhiteSpace(account.Username)
                || string.IsNullOrWhiteSpace(account.SessionKey))
            {
                _logger.LogError("Registration returned an invalid account.");
                ShowUnknownRegistrationOutcome();
                return;
            }

            _timer.Stop();
            _playerSession.Start(account.PlayerId, account.Username,
                account.PreferredLanguageId, account.SessionKey);
            DialogRequest dialog = FailureDialogs.Create(DialogType.Success,
                "MessageVerification_msgEmailVerifiedTitle",
                    "MessageVerification_msgEmailVerified");
            dialog.OnAccept = _onRegistered;
            dialog.OnCancel = _onRegistered;
            _dialogService.ShowDialog(dialog);
        }

        private void FailRegistration(Exception ex, string code)
        {
            if (HandleExpiredSession(ex))
            {
                return;
            }

            if (ex is FaultException<RegistrationIssue> fault)
            {
                if (fault.Detail == RegistrationIssue.VerificationRequired
                    || fault.Detail == RegistrationIssue.VerificationExpired
                    || fault.Detail == RegistrationIssue.VerificationAttemptsExhausted)
                {
                    _verificationContext = Guid.Empty;
                }

                _codeVerified = false;
                ClearDigits();
                SetBusy(false);
                if (RegistrationFailureDialogs.RequiresAccountEdit(fault.Detail))
                {
                    GoBack();
                }
                else if (_registration != null
                    && fault.Detail == RegistrationIssue.VerificationUnavailable)
                {
                    ShowUnknownRegistrationOutcome(connectionFailure: false);
                    return;
                }

                _dialogService.ShowDialog(RegistrationFailureDialogs.ForIssue(fault.Detail));
                return;
            }

            _logger.LogError("{Flow} Confirm failed. Type: {ErrorType}. Stack: {StackTrace}",
                VerificationFlow, ex.GetType().Name, ex.StackTrace);
            if (FailureDialogs.IsConnectionFailure(ex))
            {
                ShowUnknownRegistrationOutcome(connectionFailure: true);
                return;
            }

            SetBusy(false);
            _dialogService.ShowDialog(_updateAccount == null
                ? FailureDialogs.Create(
                    DialogType.Error, "MessageAccount_msgAccountCreationErrorTitle",
                    "MessageAccount_msgRegistrationPersistenceError")
                : FailureDialogs.ForTechnicalFailure(false));
        }

        private void ShowUnknownRegistrationOutcome(bool connectionFailure = false)
        {
            _registrationOutcomeUnknown = true;
            _timer.Stop();
            ClearDigits();
            SetBusy(false);
            string title = connectionFailure
                ? "Global_msgConnectionErrorTitle"
                : "MessageAccount_msgAccountCreationErrorTitle";
            string message = "MessageAccount_msgRegistrationOutcomeUnknown";
            if (_updateAccount != null)
            {
                message = IsRecovery
                    ? "MessageAccount_msgRecoveryUnknown"
                    : "MessageAccount_msgEmailChangeUnknown";
            }

            DialogRequest dialog = FailureDialogs.Create(DialogType.Warning, title, message);
            dialog.OnAccept = _onLogin;
            dialog.OnCancel = _onLogin;
            _dialogService.ShowDialog(dialog);
        }

        private void ShowConnectionFailure(string messageKey)
        {
            _dialogService.ShowDialog(FailureDialogs.Create(DialogType.Warning,
                "Global_msgConnectionErrorTitle", messageKey));
        }

        private void ClearDigits()
        {
            for (int index = 0; index < Digits.Count; index++)
            {
                Digits[index] = string.Empty;
            }
        }

        private bool CanVerifyCode()
        {
            bool IsDigit(string digit)
            {
                return digit?.Length == 1 && digit[0] >= '0' && digit[0] <= '9';
            }

            return !_isBusy && !_registrationOutcomeUnknown && _verificationContext != Guid.Empty
                && Digits.All(IsDigit);
        }

        private bool CanSendCode()
        {
            return !_isBusy && !_codeVerified
                && !_registrationOutcomeUnknown && DateTime.UtcNow >= _resendAfter;
        }

        private void SetBusy(bool isBusy)
        {
            _isBusy = isBusy;
            OnPropertyChanged(nameof(ShowCurrentPassword));
            OnPropertyChanged(nameof(ShowCode));
            OnPropertyChanged(nameof(ShowNewPassword));
            VerifyCodeCommand.RaiseCanExecuteChanged();
            ResendCodeCommand.RaiseCanExecuteChanged();
            CancelCommand.RaiseCanExecuteChanged();
        }

        private void StartWait(int seconds)
        {
            _resendAfter = DateTime.UtcNow.AddSeconds(seconds);
            _timer.Start();
            UpdateWait(this, EventArgs.Empty);
        }

        private void UpdateWait(object sender, EventArgs args)
        {
            TimeSpan remaining = _resendAfter - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                RemainingWait = string.Empty;
                _timer.Stop();
                ResendCodeCommand.RaiseCanExecuteChanged();
                return;
            }

            RemainingWait = " (" + remaining.ToString(@"mm\:ss", CultureInfo.CurrentCulture) + ")";
        }

        private void GoBack()
        {
            _timer.Stop();
            if (_registrationOutcomeUnknown)
            {
                _onLogin();
                return;
            }

            _onBack();
        }
    }
}
