using System;
using System.Collections.Generic;
using System.Globalization;
using System.ServiceModel;
using System.Threading;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels;
using DominoAllFivesService;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class LoginViewModelTests
    {
        private const int CompletionTimeoutMilliseconds = 5000;

        private CultureInfo _culture;
        private CultureInfo _uiCulture;
        private CultureInfo _defaultCulture;
        private CultureInfo _defaultUiCulture;
        private SessionClient _client;
        private DialogService _dialogs;
        private PlayerSession _session;
        private LanguageManager _languages;
        private TestLogger<LoginViewModel> _logger;
        private int _navigations;
        private int _savedPreferences;

        [SetUp]
        public void SetUp()
        {
            WpfTestHost.EnsureStarted();
            _culture = Thread.CurrentThread.CurrentCulture;
            _uiCulture = Thread.CurrentThread.CurrentUICulture;
            _defaultCulture = CultureInfo.DefaultThreadCurrentCulture;
            _defaultUiCulture = CultureInfo.DefaultThreadCurrentUICulture;
            _logger = new TestLogger<LoginViewModel>();
            _client = new SessionClient();
            _dialogs = new DialogService();
            _session = new PlayerSession();
            _navigations = 0;
            _savedPreferences = 0;

            string ReadLanguage()
            {
                return "es-MX";
            }

            void RecordPreference(string _)
            {
                _savedPreferences++;
            }

            _languages = new LanguageManager(ReadLanguage, RecordPreference);
        }

        [TearDown]
        public void RestoreCulture()
        {
            Thread.CurrentThread.CurrentCulture = _culture;
            Thread.CurrentThread.CurrentUICulture = _uiCulture;
            CultureInfo.DefaultThreadCurrentCulture = _defaultCulture;
            CultureInfo.DefaultThreadCurrentUICulture = _defaultUiCulture;
        }

        [TestCase(AccountIssue.InvalidCredentials, "MessageAuthentication_msgInvalidCredentials")]
        [TestCase(AccountIssue.Banned, "MessageAuthentication_msgBannedAccount")]
        [TestCase(AccountIssue.ActiveSession, "MessageAuthentication_msgSessionActive")]
        [TestCase(AccountIssue.LoginTemporarilyBlocked,
            "MessageAuthentication_msgLoginTemporarilyBlocked")]
        public void Login_BusinessFault_ShowsLocalizedWarning(AccountIssue issue, string messageKey)
        {
            // Arrange
            _client.Error = new FaultException<AccountIssue>(issue);
            // Act
            ExecuteLogin(CreateViewModel());
            // Assert
            Assert.That(ReadFailure(true, issue.ToString()),
                Is.EqualTo(ExpectedFailure(messageKey, DialogType.Warning, LogLevel.Debug)));
        }

        [Test]
        public void Login_Success_StartsSessionAndAppliesAccountLanguage()
        {
            // Arrange
            _client.Account = CreateAccount();

            // Act
            ExecuteLogin(CreateViewModel());

            // Assert
            Assert.That(new object[]
            {
                _session.PlayerId, _session.Username, _session.PreferredLanguageId, _session.SessionKey,
                _languages.CurrentLanguageCode, _savedPreferences
            }, Is.EqualTo(new object[]
            {
                42, "player", "en-US", "valid-session-key", "en-US", 0
            }));
        }

        [Test]
        public void Login_Success_ForwardsEnteredCredentials()
        {
            // Arrange
            _client.Account = CreateAccount();

            // Act
            ExecuteLogin(CreateViewModel());

            // Assert
            Assert.That((_client.Credentials.EmailOrUsername, _client.Credentials.Password),
                Is.EqualTo(("player", "password")));
        }

        [Test]
        public void Login_Success_NavigatesOnceWithoutDialog()
        {
            // Arrange
            _client.Account = CreateAccount();

            // Act
            ExecuteLogin(CreateViewModel());

            // Assert
            Assert.That((_navigations, _dialogs.Requests.Count), Is.EqualTo((1, 0)));
        }

        private static PlayerAccount CreateAccount()
        {
            return new PlayerAccount
            {
                PlayerId = 42,
                Username = "player",
                PreferredLanguageId = "en-US",
                SessionKey = "valid-session-key"
            };
        }

        [Test]
        public void Login_TechnicalFault_ShowsTechnicalMessage()
        {
            // Arrange
            _client.Error = new FaultException("Internal details must not be displayed");
            // Act
            ExecuteLogin(CreateViewModel());
            // Assert
            Assert.That(ReadFailure(true),
                Is.EqualTo(ExpectedFailure("Global_msgDefaultError", DialogType.Error, LogLevel.Error)));
        }

        [Test]
        public void Login_Timeout_ShowsConnectionMessage()
        {
            // Arrange
            _client.Error = new TimeoutException();
            // Act
            ExecuteLogin(CreateViewModel());
            // Assert
            Assert.That(ReadFailure(true),
                Is.EqualTo(ExpectedFailure(
                    "MessageAuthentication_msgConnectionError", DialogType.Error, LogLevel.Error)));
        }

        [Test]
        public void Login_EndpointUnavailable_ShowsConnectionMessage()
        {
            // Arrange
            _client.Error = new EndpointNotFoundException();
            // Act
            ExecuteLogin(CreateViewModel());
            // Assert
            Assert.That(ReadFailure(true),
                Is.EqualTo(ExpectedFailure(
                    "MessageAuthentication_msgConnectionError", DialogType.Error, LogLevel.Error)));
        }

        [Test]
        public void Login_UnknownBusinessFault_ShowsTechnicalMessage()
        {
            // Arrange
            _client.Error = new FaultException<AccountIssue>((AccountIssue)999);
            // Act
            ExecuteLogin(CreateViewModel());
            // Assert
            Assert.That(ReadFailure(),
                Is.EqualTo(ExpectedFailure("Global_msgDefaultError", DialogType.Error)));
        }

        [TestCase(null, null)]
        [TestCase("", "")]
        [TestCase("  ", "  ")]
        public void Login_BlankInput_DoesNotCallService(string email, string password)
        {
            // Arrange
            LoginViewModel viewModel = CreateViewModel();
            viewModel.Email = email;
            viewModel.Password = password;
            // Act
            ExecuteLogin(viewModel);

            // Assert
            Assert.That(new object[]
            {
                viewModel.IsEmailRequiredVisible, viewModel.IsPasswordRequiredVisible, _client.CallCount,
                _session.IsAuthenticated, _navigations, _dialogs.Requests.Count
            }, Is.EqualTo(new object[]
            {
                true, true, 0, false, 0, 0
            }));
        }

        [TestCase(0, "player")]
        [TestCase(-1, "player")]
        [TestCase(42, " ")]
        public void Login_InvalidAccount_ShowsTechnicalMessage(int playerId, string username)
        {
            // Arrange
            _client.Account = new PlayerAccount
            {
                PlayerId = playerId,
                Username = username
            };
            // Act
            ExecuteLogin(CreateViewModel());
            // Assert
            Assert.That(ReadFailure(),
                Is.EqualTo(ExpectedFailure("Global_msgDefaultError", DialogType.Error)));
        }

        [Test]
        public void Login_NullAccount_ShowsTechnicalMessage()
        {
            // Arrange
            // Act
            ExecuteLogin(CreateViewModel());
            // Assert
            Assert.That(ReadFailure(),
                Is.EqualTo(ExpectedFailure("Global_msgDefaultError", DialogType.Error)));
        }

        private static void NoOperation()
        {
        }

        private object[] ReadFailure(bool includeLog = false, string issue = null)
        {
            object[] log = null;
            if (includeLog)
            {
                log = new object[]
                {
                    _logger.Levels,
                    ReferenceEquals(_logger.Exceptions[0], _client.Error),
                    _logger.Messages[0].Contains("password"),
                    issue == null || _logger.Messages[0].Contains(issue)
                };
            }

            return new object[]
            {
                _client.CallCount, _session.IsAuthenticated, _navigations,
                _languages.CurrentLanguageCode, _savedPreferences, _dialogs.Requests.Count,
                _dialogs.Requests[0].MessageKey, _dialogs.Requests[0].Type, log
            };
        }

        private static object[] ExpectedFailure(
            string key, DialogType type, LogLevel? level = null)
        {
            object[] log = level.HasValue
                ? new object[] { new[] { level.Value }, true, false, true }
                : null;
            return new object[] { 1, false, 0, "es-MX", 0, 1, key, type, log };
        }

        private void ExecuteLogin(LoginViewModel viewModel)
        {
            void ExecuteLoginCommand()
            {
                viewModel.LoginCommand.Execute(null);
            }

            WpfTestHost.Invoke(ExecuteLoginCommand);

            bool HasLoginCompleted()
            {
                return WpfTestHost.Invoke(CheckLoginResult);
            }

            bool CheckLoginResult()
            {
                return _navigations > 0 || _dialogs.Requests.Count > 0
                    || viewModel.IsEmailRequiredVisible || viewModel.IsPasswordRequiredVisible;
            }

            bool completed = SpinWait.SpinUntil(
                HasLoginCompleted,
                CompletionTimeoutMilliseconds);
            if (!completed)
            {
                throw new TimeoutException("The login continuation did not complete.");
            }
        }

        private LoginViewModel CreateViewModel()
        {
            void CountNavigation()
            {
                _navigations++;
            }

            LoginViewModel viewModel = new LoginViewModel(
                _session, (CountNavigation, NoOperation, NoOperation, NoOperation))
            {
                Email = " player ",
                Password = "password"
            };
            viewModel.Initialize(_dialogs, _client, _logger, _languages);
            return viewModel;
        }

        private sealed class SessionClient : ISessionClient
        {
            public Exception Error { get; set; }
            public PlayerAccount Account { get; set; }
            public Credentials Credentials { get; private set; }
            public int CallCount { get; private set; }

            public PlayerAccount LoginWithAccount(Credentials credentials)
            {
                CallCount++;
                Credentials = credentials;
                if (Error != null)
                {
                    throw Error;
                }

                return Account;
            }

            public GuestSession LoginAsGuest()
            {
                throw new NotSupportedException();
            }

            public void RenewSession(string sessionKey)
            {
                throw new NotSupportedException();
            }

            public void Logout(string sessionKey)
            {
                throw new NotSupportedException();
            }
        }

        private sealed class DialogService : IDialogService
        {
            public List<DialogRequest> Requests { get; } = new List<DialogRequest>();

            public void ShowDialog(DialogRequest request)
            {
                Requests.Add(request);
            }
        }
    }
}
