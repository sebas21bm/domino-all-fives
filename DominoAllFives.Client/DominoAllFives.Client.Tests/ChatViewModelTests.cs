using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ServiceModel;
using System.Threading;
using System.Windows.Threading;

using ChatService;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels;
using NUnit.Framework;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    [NonParallelizable]
    public sealed class ChatViewModelTests
    {
        private const int CompletionTimeoutMilliseconds = 5000;
        private const int LobbyContextId = 10;
        private const int MaximumMessageLength = 150;
        private const int MaximumVisibleMessages = 100;

        private FakeChatClient _client;
        private ChatViewModel _viewModel;

        [OneTimeSetUp]
        public void StartDispatcher()
        {
            WpfTestHost.EnsureStarted();
        }

        [SetUp]
        public void SetUp()
        {
            _client = new FakeChatClient();
            _viewModel = WpfTestHost.Invoke(CreateViewModel);
        }

        [TearDown]
        public void TearDown()
        {
            if (_viewModel != null)
            {
                WpfTestHost.Invoke(DisposeViewModel);
                _client.DisposedSignal.Wait(CompletionTimeoutMilliseconds);
                _viewModel = null;
            }

            _client.DisposedSignal.Dispose();
        }

        [Test]
        public void Initialize_ValidSession_EnablesInput()
        {
            // Arrange

            // Act
            InitializeViewModel();

            // Assert
            Assert.That(WpfTestHost.Invoke(GetIsInputEnabled), Is.True);
        }

        [Test]
        public void SendCommand_ValidMessageWithSpaces_SendsTrimmedContent()
        {
            // Arrange
            InitializeViewModel();
            SetMessageText("  Hola mundo  ");

            // Act
            RunAndWaitForStateNotifications(ExecuteSend, 2);

            // Assert
            Assert.That(_client.LastSentMessage.Content, Is.EqualTo("Hola mundo"));
        }

        [Test]
        public void SendCommand_ValidMessage_ClearsMessageTextAfterCompletion()
        {
            // Arrange
            InitializeViewModel();
            SetMessageText("Buena jugada");

            // Act
            RunAndWaitForStateNotifications(ExecuteSend, 2);

            // Assert
            Assert.That(WpfTestHost.Invoke(GetMessageText), Is.Empty);
        }

        [Test]
        public void MessageReceived_MatchingContext_AddsMessageToCollection()
        {
            // Arrange
            InitializeViewModel();
            ChatMessage incoming = CreateIncomingMessage(
                ChatScope.Lobby,
                LobbyContextId,
                "Hola a todos");

            // Act
            _client.RaiseMessageReceived(incoming);
            FlushDispatcher();

            // Assert
            Assert.That(WpfTestHost.Invoke(GetMessageCount), Is.EqualTo(1));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void SendCommand_EmptyOrWhitespaceMessage_SetsEmptyStatusMessage(string content)
        {
            // Arrange
            InitializeViewModel();
            SetMessageText(content);

            // Act
            WpfTestHost.Invoke(ExecuteSend);

            // Assert
            Assert.That(
                WpfTestHost.Invoke(GetStatusMessage),
                Is.EqualTo(LanguageManager.Instance["Chat_msgEmpty"]));
        }

        [Test]
        public void SendCommand_EmptyMessage_DoesNotCallClient()
        {
            // Arrange
            InitializeViewModel();
            SetMessageText("   ");

            // Act
            WpfTestHost.Invoke(ExecuteSend);

            // Assert
            Assert.That(_client.SendCount, Is.EqualTo(0));
        }

        [Test]
        public void SendCommand_MessageExceedingMaximumLength_SetsTooLongStatusMessage()
        {
            // Arrange
            InitializeViewModel();
            SetMessageText(new string('a', MaximumMessageLength + 1));

            // Act
            WpfTestHost.Invoke(ExecuteSend);

            // Assert
            Assert.That(
                WpfTestHost.Invoke(GetStatusMessage),
                Is.EqualTo(LanguageManager.Instance["Chat_msgTooLong"]));
        }

        [Test]
        public void SendCommand_MessageExceedingMaximumLength_DoesNotCallClient()
        {
            // Arrange
            InitializeViewModel();
            SetMessageText(new string('a', MaximumMessageLength + 1));

            // Act
            WpfTestHost.Invoke(ExecuteSend);

            // Assert
            Assert.That(_client.SendCount, Is.EqualTo(0));
        }

        [TestCase(ChatIssue.ContentNotAllowed, "Chat_msgContentNotAllowed")]
        [TestCase(ChatIssue.PlayerNotInChat, "Chat_msgNotInChat")]
        [TestCase(ChatIssue.EmptyMessage, "Chat_msgEmpty")]
        [TestCase(ChatIssue.MessageTooLong, "Chat_msgTooLong")]
        public void SendCommand_ChatFault_DisplaysExpectedStatusMessage(
            ChatIssue issue,
            string resourceKey)
        {
            // Arrange
            InitializeViewModel();
            _client.SendError = new FaultException<ChatIssue>(issue);
            SetMessageText("Mensaje de prueba");

            // Act
            RunAndWaitForStateNotifications(ExecuteSend, 2);

            // Assert
            Assert.That(
                WpfTestHost.Invoke(GetStatusMessage),
                Is.EqualTo(LanguageManager.Instance[resourceKey]));
        }

        [Test]
        public void SendCommand_SessionRequiredFault_DisplaysSessionRequiredMessage()
        {
            // Arrange
            InitializeViewModel();
            _client.SendError = new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            SetMessageText("Hola");

            // Act
            RunAndWaitForStateNotifications(ExecuteSend, 2);

            // Assert
            Assert.That(
                WpfTestHost.Invoke(GetStatusMessage),
                Is.EqualTo(LanguageManager.Instance["Chat_msgSessionRequired"]));
        }

        [Test]
        public void SendCommand_SessionRequiredFault_DisablesInput()
        {
            // Arrange
            InitializeViewModel();
            _client.SendError = new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            SetMessageText("Hola");

            // Act
            RunAndWaitForStateNotifications(ExecuteSend, 2);

            // Assert
            Assert.That(WpfTestHost.Invoke(GetIsInputEnabled), Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SendCommand_ConnectionFailure_DisplaysConnectionLostMessage(
            bool throwCommunicationException)
        {
            // Arrange
            InitializeViewModel();
            _client.SendError = throwCommunicationException
                ? (Exception)new CommunicationException("Connection closed.")
                : new TimeoutException("Send timed out.");
            SetMessageText("Hola");

            // Act
            RunAndWaitForStateNotifications(ExecuteSend, 2);

            // Assert
            Assert.That(
                WpfTestHost.Invoke(GetStatusMessage),
                Is.EqualTo(LanguageManager.Instance["Chat_msgConnectionLost"]));
        }

        [Test]
        public void Initialize_DisconnectedDuringHistoryRead_KeepsInputDisabled()
        {
            // Arrange
            _client.DisconnectDuringRead = true;

            // Act
            RunAndWaitForStateNotifications(_viewModel.Initialize, 3);

            // Assert
            Assert.That(WpfTestHost.Invoke(GetIsInputEnabled), Is.False);
        }

        [Test]
        public void ConnectionLost_ActiveChat_DisplaysConnectionLostMessage()
        {
            // Arrange
            InitializeViewModel();

            // Act
            RunAndWaitForStateNotifications(TriggerConnectionLost, 1);

            // Assert
            Assert.That(
                WpfTestHost.Invoke(GetStatusMessage),
                Is.EqualTo(LanguageManager.Instance["Chat_msgConnectionLost"]));
        }

        [Test]
        public void ConnectionLost_ActiveChat_DisablesInput()
        {
            // Arrange
            InitializeViewModel();

            // Act
            RunAndWaitForStateNotifications(TriggerConnectionLost, 1);

            // Assert
            Assert.That(WpfTestHost.Invoke(GetIsInputEnabled), Is.False);
        }

        [Test]
        public void RecoverConnection_AfterConnectionLost_ReenablesInput()
        {
            // Arrange
            InitializeViewModel();
            RunAndWaitForStateNotifications(TriggerConnectionLost, 1);

            // Act
            RunAndWaitForStateNotifications(ExecuteRecoverConnection, 2);

            // Assert
            Assert.That(WpfTestHost.Invoke(GetIsInputEnabled), Is.True);
        }

        [Test]
        public void RecoverConnection_AfterConnectionLost_ClearsStatusMessage()
        {
            // Arrange
            InitializeViewModel();
            RunAndWaitForStateNotifications(TriggerConnectionLost, 1);

            // Act
            RunAndWaitForStateNotifications(ExecuteRecoverConnection, 2);

            // Assert
            Assert.That(WpfTestHost.Invoke(GetStatusMessage), Is.Empty);
        }

        [Test]
        public void RecoverConnection_WithMissedMessages_RequestsAfterLastSequenceAndAddsMessages()
        {
            // Arrange
            InitializeViewModel();
            _client.RaiseMessageReceived(
                CreateIncomingMessage(ChatScope.Lobby, LobbyContextId, "Primero", 1));
            FlushDispatcher();
            RunAndWaitForStateNotifications(TriggerConnectionLost, 1);
            _client.MissedMessages = new List<ChatMessage>
            {
                CreateIncomingMessage(ChatScope.Lobby, LobbyContextId, "Segundo", 2),
                CreateIncomingMessage(ChatScope.Lobby, LobbyContextId, "Tercero", 3)
            };

            // Act
            RunAndWaitForStateNotifications(ExecuteRecoverConnection, 2);

            // Assert
            Assert.That(new object[]
            {
                _client.LastRequestedSequenceNumber, WpfTestHost.Invoke(GetMessageContents)
            }, Is.EqualTo(new object[]
            {
                1, new List<string> { "Primero", "Segundo", "Tercero" }
            }));
        }

        [Test]
        public void RecoverConnection_DuplicateAndOutOfOrderMessages_DeduplicatesAndPreservesOrder()
        {
            // Arrange
            InitializeViewModel();
            _client.RaiseMessageReceived(
                CreateIncomingMessage(ChatScope.Lobby, LobbyContextId, "Primero", 1));
            FlushDispatcher();
            RunAndWaitForStateNotifications(TriggerConnectionLost, 1);
            _client.RaiseMessageReceived(
                CreateIncomingMessage(ChatScope.Lobby, LobbyContextId, "Tercero", 3));
            FlushDispatcher();
            _client.MissedMessages = new List<ChatMessage>
            {
                CreateIncomingMessage(ChatScope.Lobby, LobbyContextId, "Segundo", 2),
                CreateIncomingMessage(ChatScope.Lobby, LobbyContextId, "Tercero", 3)
            };

            // Act
            RunAndWaitForStateNotifications(ExecuteRecoverConnection, 2);

            // Assert
            Assert.That(new object[]
            {
                _client.LastRequestedSequenceNumber, WpfTestHost.Invoke(GetMessageContents)
            }, Is.EqualTo(new object[]
            {
                1, new List<string> { "Primero", "Segundo", "Tercero" }
            }));
        }

        [Test]
        public void RecoverConnection_ConnectedWithoutForce_DoesNotReopen()
        {
            // Arrange
            InitializeViewModel();

            // Act
            WpfTestHost.Invoke(ExecuteRecoverConnection);

            // Assert
            Assert.That(_client.OpenCount, Is.EqualTo(1));
        }

        [Test]
        public void RecoverConnection_ForceReconnect_ReopensAndRecoversMessages()
        {
            // Arrange
            InitializeViewModel();
            _client.MissedMessages = new List<ChatMessage>
            {
                CreateIncomingMessage(ChatScope.Lobby, LobbyContextId, "Recuperado", 1)
            };

            // Act
            RunAndWaitForStateNotifications(ExecuteForceRecoverConnection, 2);

            // Assert
            Assert.That(new object[]
            {
                _client.OpenCount, WpfTestHost.Invoke(GetMessageContents)
            }, Is.EqualTo(new object[]
            {
                2, new List<string> { "Recuperado" }
            }));
        }

        [TestCase(ChatScope.Match, LobbyContextId)]
        [TestCase(ChatScope.Lobby, 99)]
        public void MessageReceived_DifferentScopeOrContext_IgnoresMessage(
            ChatScope scope,
            int contextId)
        {
            // Arrange
            InitializeViewModel();
            ChatMessage unrelated = CreateIncomingMessage(scope, contextId, "Otro chat");

            // Act
            _client.RaiseMessageReceived(unrelated);
            FlushDispatcher();

            // Assert
            Assert.That(WpfTestHost.Invoke(GetMessageCount), Is.EqualTo(0));
        }

        [Test]
        public void MessageReceived_ExceedingMaximumVisibleMessages_KeepsLatestHundredMessages()
        {
            // Arrange
            InitializeViewModel();

            // Act
            for (int messageIndex = 1; messageIndex <= MaximumVisibleMessages + 1; messageIndex++)
            {
                ChatMessage incoming = CreateIncomingMessage(
                    ChatScope.Lobby,
                    LobbyContextId,
                    "Mensaje " + messageIndex);
                _client.RaiseMessageReceived(incoming);
            }

            FlushDispatcher();

            // Assert
            Assert.That(WpfTestHost.Invoke(GetMessageCount), Is.EqualTo(MaximumVisibleMessages));
        }

        private static ChatMessage CreateIncomingMessage(
            ChatScope scope,
            int contextId,
            string content,
            int sequenceNumber = 0)
        {
            return new ChatMessage
            {
                SequenceNumber = sequenceNumber,
                Scope = scope,
                ContextId = contextId,
                SenderId = 2,
                SenderUsername = "Ana",
                Content = content
            };
        }

        private static void FlushDispatcher()
        {
            void WaitForPendingWork()
            {
                Dispatcher.CurrentDispatcher.Invoke(NoOp, DispatcherPriority.Background);
            }

            WpfTestHost.Invoke(WaitForPendingWork);
        }

        private static void NoOp()
        {
        }

        private ChatViewModel CreateViewModel()
        {
            PlayerSession session = new PlayerSession();
            session.Start(1, "Player1", null, "registered-session");
            return new ChatViewModel(ChatScope.Lobby, LobbyContextId, session, _client);
        }

        private void InitializeViewModel()
        {
            void Initialize()
            {
                _viewModel.Initialize();
            }

            RunAndWaitForStateNotifications(Initialize, 2);
        }

        private void SetMessageText(string text)
        {
            void AssignText()
            {
                _viewModel.MessageText = text;
            }

            WpfTestHost.Invoke(AssignText);
        }

        private void ExecuteSend()
        {
            _viewModel.SendCommand.Execute(null);
        }

        private void ExecuteRecoverConnection()
        {
            _viewModel.RecoverConnection();
        }

        private void ExecuteForceRecoverConnection()
        {
            _viewModel.RecoverConnection(true);
        }

        private void TriggerConnectionLost()
        {
            _client.RaiseConnectionLost();
        }

        private void DisposeViewModel()
        {
            _viewModel.Dispose();
        }

        private bool GetIsInputEnabled()
        {
            return _viewModel.IsInputEnabled;
        }

        private string GetMessageText()
        {
            return _viewModel.MessageText;
        }

        private string GetStatusMessage()
        {
            return _viewModel.StatusMessage;
        }

        private int GetMessageCount()
        {
            return _viewModel.Messages.Count;
        }

        private List<string> GetMessageContents()
        {
            List<string> contents = new List<string>();
            foreach (ChatMessage message in _viewModel.Messages)
            {
                contents.Add(message.Content);
            }

            return contents;
        }

        private void RunAndWaitForStateNotifications(Action action, int expectedNotifications)
        {
            int notifications = 0;
            using (ManualResetEventSlim completed = new ManualResetEventSlim(false))
            {
                void OnPropertyChanged(object sender, PropertyChangedEventArgs eventArgs)
                {
                    if (eventArgs.PropertyName == nameof(ChatViewModel.IsInputEnabled))
                    {
                        notifications++;
                        if (notifications >= expectedNotifications)
                        {
                            completed.Set();
                        }
                    }
                }

                void ExecuteOnUiThread()
                {
                    _viewModel.PropertyChanged += OnPropertyChanged;
                    action();
                }

                void DetachOnUiThread()
                {
                    _viewModel.PropertyChanged -= OnPropertyChanged;
                }

                try
                {
                    WpfTestHost.Invoke(ExecuteOnUiThread);
                    if (!completed.Wait(CompletionTimeoutMilliseconds))
                    {
                        throw new TimeoutException(
                            "The chat operation did not complete within the expected time.");
                    }
                }
                finally
                {
                    WpfTestHost.Invoke(DetachOnUiThread);
                }
            }
        }

        private sealed class FakeChatClient : IChatClient
        {
            private readonly ManualResetEventSlim _disposedSignal =
                new ManualResetEventSlim(false);

            public Exception OpenError { get; set; }
            public Exception SendError { get; set; }
            public List<ChatMessage> MissedMessages { get; set; } = new List<ChatMessage>();
            public int OpenCount { get; private set; }
            public int SendCount { get; private set; }
            public int LastRequestedSequenceNumber { get; private set; } = -1;
            public ChatMessage LastSentMessage { get; private set; }

            public ManualResetEventSlim DisposedSignal
            {
                get
                {
                    return _disposedSignal;
                }
            }

            public event Action<ChatMessage> MessageReceived;
            public bool DisconnectDuringRead { get; set; }

            public event Action ConnectionLost;

            public void Open(string sessionKey)
            {
                OpenCount++;
                if (OpenError != null)
                {
                    throw OpenError;
                }
            }

            public void SendMessage(ChatMessage message)
            {
                SendCount++;
                LastSentMessage = message;
                if (SendError != null)
                {
                    throw SendError;
                }
            }

            public List<ChatMessage> GetMissedMessages(
                ChatScope scope,
                int contextId,
                int lastSequenceNumber)
            {
                if (DisconnectDuringRead)
                {
                    RaiseConnectionLost();
                }

                LastRequestedSequenceNumber = lastSequenceNumber;
                return new List<ChatMessage>(MissedMessages);
            }

            public void RaiseMessageReceived(ChatMessage message)
            {
                MessageReceived?.Invoke(message);
            }

            public void RaiseConnectionLost()
            {
                ConnectionLost?.Invoke();
            }

            public void Dispose()
            {
                _disposedSignal.Set();
            }
        }
    }
}