using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.ServiceModel;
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

        public string Email => _registration.Email;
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

        public VerifyEmailViewModel(
            AccountRegistration registration, PlayerSession playerSession,
            Action onRegistered, Action onBack, Action onLogin)
        {
            _registration = registration;
            _playerSession = playerSession;
            _onRegistered = onRegistered;
            _onBack = onBack;
            _onLogin = onLogin;
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += UpdateWait;
            Digits = new ObservableCollection<string>(new string[CodeLength]);
            VerifyCodeCommand = new RelayCommand(VerifyCode, CanVerifyCode);
            ResendCodeCommand = new RelayCommand(SendCode, CanSendCode);
            CancelCommand = new RelayCommand(GoBack, () => !_isBusy);
            Digits.CollectionChanged += (sender, args) => VerifyCodeCommand.RaiseCanExecuteChanged();
        }

        public void Initialize(IRegistrationClient client, IDialogService dialogService,
            ILogger<VerifyEmailViewModel> logger)
        {
            _registrationClient = client;
            _dialogService = dialogService;
            _logger = logger;
        }

        private void SendCode()
        {
            if (!CanSendCode())
            {
                return;
            }

            Guid context = Guid.NewGuid();
            BackgroundJob<Guid, int> job = new BackgroundJob<Guid, int>(
                request => _registrationClient.SendRegistrationCode(_registration, request),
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

        private void FailSend(Exception ex, Guid context)
        {
            SetBusy(false);
            if (ex is FaultException<RegistrationIssue> fault)
            {
                if (RegistrationFailureDialogs.RequiresAccountEdit(fault.Detail))
                {
                    GoBack();
                }

                _dialogService.ShowDialog(RegistrationFailureDialogs.ForIssue(fault.Detail));
                return;
            }

            _logger.LogError("The registration code request failed. Error type: {ErrorType}.",
                ex.GetType().Name);
            if (FailureDialogs.IsConnectionFailure(ex))
            {
                // A lost reply may follow successful SMTP acceptance and activation.
                _verificationContext = context;
                ClearDigits();
                StartWait(DefaultWaitSeconds);
                ShowConnectionFailure("MessageVerification_msgSendOutcomeUnknown");
                return;
            }

            _dialogService.ShowDialog(FailureDialogs.ForTechnicalFailure(false));
        }

        private void VerifyCode()
        {
            if (!CanVerifyCode())
            {
                return;
            }

            Guid context = _verificationContext;
            BackgroundJob<string, PlayerAccount> job = new BackgroundJob<string, PlayerAccount>(
                code => _registrationClient.Register(_registration, context, code),
                string.Concat(Digits), CompleteRegistration, FailRegistration);
            SetBusy(true);
            BackgroundWork.Start(job);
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
                "MessageVerification_msgEmailVerifiedTitle", "MessageVerification_msgEmailVerified");
            dialog.OnAccept = _onRegistered;
            dialog.OnCancel = _onRegistered;
            _dialogService.ShowDialog(dialog);
        }

        private void FailRegistration(Exception ex, string code)
        {
            if (ex is FaultException<RegistrationIssue> fault)
            {
                if (fault.Detail == RegistrationIssue.VerificationRequired
                    || fault.Detail == RegistrationIssue.VerificationExpired
                    || fault.Detail == RegistrationIssue.VerificationAttemptsExhausted)
                {
                    _verificationContext = Guid.Empty;
                }

                ClearDigits();
                SetBusy(false);
                if (RegistrationFailureDialogs.RequiresAccountEdit(fault.Detail))
                {
                    GoBack();
                }
                else if (fault.Detail == RegistrationIssue.VerificationUnavailable)
                {
                    ShowUnknownRegistrationOutcome(connectionFailure: false);
                    return;
                }

                _dialogService.ShowDialog(RegistrationFailureDialogs.ForIssue(fault.Detail));
                return;
            }

            _logger.LogError("Registration could not complete. Error type: {ErrorType}.",
                ex.GetType().Name);
            if (FailureDialogs.IsConnectionFailure(ex))
            {
                ShowUnknownRegistrationOutcome(connectionFailure: true);
                return;
            }

            SetBusy(false);
            _dialogService.ShowDialog(FailureDialogs.Create(DialogType.Error,
                "MessageAccount_msgAccountCreationErrorTitle", "MessageAccount_msgRegistrationPersistenceError"));
        }

        private void ShowUnknownRegistrationOutcome(bool connectionFailure = false)
        {
            _registrationOutcomeUnknown = true;
            _timer.Stop();
            ClearDigits();
            SetBusy(false);
            DialogRequest dialog = FailureDialogs.Create(DialogType.Warning,
                connectionFailure ? "Global_msgConnectionErrorTitle" : "MessageAccount_msgAccountCreationErrorTitle",
                "MessageAccount_msgRegistrationOutcomeUnknown");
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
            return !_isBusy && !_registrationOutcomeUnknown && _verificationContext != Guid.Empty
                && Digits.All(digit => digit?.Length == 1 && digit[0] >= '0' && digit[0] <= '9');
        }

        private bool CanSendCode()
        {
            return !_isBusy && !_registrationOutcomeUnknown && DateTime.UtcNow >= _resendAfter;
        }

        private void SetBusy(bool isBusy)
        {
            _isBusy = isBusy;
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
