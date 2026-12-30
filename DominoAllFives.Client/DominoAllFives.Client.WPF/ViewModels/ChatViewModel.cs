using System;
using System.Collections.ObjectModel;
using System.ServiceModel;
using System.Windows.Threading;

using ChatService;
using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.Threading;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels.Base;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.ViewModels
{
    public sealed class ChatViewModel : ViewModelBase, IDisposable
    {
        private const int MaximumMessageLength = 150;
        private const int MaximumVisibleMessages = 100;

        private readonly ILogger<ChatViewModel> _logger =
            LoggerFactoryProvider.CreateLogger<ChatViewModel>();
        private readonly ChatScope _scope;
        private readonly int _contextId;
        private readonly string _sessionKey;
        private readonly IChatClient _client;
        private readonly Dispatcher _dispatcher;
        private bool _isConnected;
        private bool _isBusy;
        private bool _connectionLost;
        private bool _disposed;
        private bool _isClientDisposalStarted;
        private string _messageText = string.Empty;
        private string _statusMessage = string.Empty;

        public ObservableCollection<ChatMessage> Messages { get; } =
            new ObservableCollection<ChatMessage>();

        public string MessageText
        {
            get
            {
                return _messageText;
            }

            set
            {
                if (!SetProperty(ref _messageText, value ?? string.Empty))
                {
                    return;
                }

                if (!string.IsNullOrEmpty(StatusMessage) && !_connectionLost)
                {
                    StatusMessage = string.Empty;
                }
            }
        }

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

        public bool IsInputEnabled
        {
            get
            {
                return _isConnected && !_disposed;
            }
        }

        public bool ShowReconnectButton
        {
            get
            {
                return _connectionLost && !_disposed;
            }
        }

        public RelayCommand SendCommand { get; }
        public RelayCommand ReconnectCommand { get; }

        public ChatViewModel(
            ChatScope scope,
            int contextId,
            PlayerSession playerSession,
            IChatClient client)
        {
            _scope = scope;
            _contextId = contextId;
            _sessionKey = playerSession.SessionKey;
            _client = client;
            _dispatcher = Dispatcher.CurrentDispatcher;
            _client.MessageReceived += OnMessageReceived;
            _client.ConnectionLost += OnConnectionLost;
            SendCommand = new RelayCommand(Send, CanSend);
            ReconnectCommand = new RelayCommand(Reconnect, CanReconnect);
        }

        public void Initialize()
        {
            if (_isConnected || _isBusy || _disposed)
            {
                return;
            }

            StartOpen();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _client.MessageReceived -= OnMessageReceived;
            _client.ConnectionLost -= OnConnectionLost;
            NotifyStateChanged();
            if (!_isBusy)
            {
                BeginClientDisposal();
            }
        }

        private static bool DisposeClientOnWorker(IChatClient client)
        {
            client.Dispose();
            return true;
        }

        private static void OnClientDisposed(bool result, IChatClient client)
        {
        }

        private static string GetText(string key)
        {
            return Localization.Resources.ResourceManager.GetString(key)
                ?? throw new InvalidOperationException("Missing localization resource: " + key);
        }

        private bool CanSend()
        {
            return IsInputEnabled && !_isBusy;
        }

        private bool CanReconnect()
        {
            return ShowReconnectButton && !_isBusy;
        }

        private void Send()
        {
            if (!CanSend())
            {
                return;
            }

            string trimmed = MessageText.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                StatusMessage = GetText("Chat_msgEmpty");
                return;
            }

            if (trimmed.Length > MaximumMessageLength)
            {
                StatusMessage = GetText("Chat_msgTooLong");
                return;
            }

            StatusMessage = string.Empty;
            ChatMessage message = new ChatMessage
            {
                Scope = _scope,
                ContextId = _contextId,
                Content = trimmed
            };
            StartSend(message);
        }

        private void Reconnect()
        {
            if (!CanReconnect())
            {
                return;
            }

            StatusMessage = string.Empty;
            StartOpen();
        }

        private void StartOpen()
        {
            if (_disposed || _isBusy)
            {
                return;
            }

            _isBusy = true;
            NotifyStateChanged();
            BackgroundJob<string, bool> job = new BackgroundJob<string, bool>(
                OpenOnWorker,
                _sessionKey,
                OnOpenCompleted,
                OnOpenFailed);
            BackgroundWork.Start(job);
        }

        private void StartSend(ChatMessage message)
        {
            if (_disposed || _isBusy)
            {
                return;
            }

            _isBusy = true;
            NotifyStateChanged();
            BackgroundJob<ChatMessage, bool> job = new BackgroundJob<ChatMessage, bool>(
                SendOnWorker,
                message,
                OnSendCompleted,
                OnSendFailed);
            BackgroundWork.Start(job);
        }

        private bool OpenOnWorker(string sessionKey)
        {
            _client.Open(sessionKey);
            return true;
        }

        private bool SendOnWorker(ChatMessage message)
        {
            _client.SendMessage(message);
            return true;
        }

        private void OnOpenCompleted(bool result, string sessionKey)
        {
            _isBusy = false;
            if (_disposed)
            {
                BeginClientDisposal();
                return;
            }

            _isConnected = true;
            _connectionLost = false;
            StatusMessage = string.Empty;
            NotifyStateChanged();
        }

        private void OnSendCompleted(bool result, ChatMessage message)
        {
            _isBusy = false;
            if (_disposed)
            {
                BeginClientDisposal();
                return;
            }

            MessageText = string.Empty;
            StatusMessage = string.Empty;
            NotifyStateChanged();
        }

        private void OnOpenFailed(Exception ex, string sessionKey)
        {
            HandleOperationFailed(ex);
        }

        private void OnSendFailed(Exception ex, ChatMessage message)
        {
            HandleOperationFailed(ex);
        }

        private void HandleOperationFailed(Exception ex)
        {
            _isBusy = false;
            if (_disposed)
            {
                _logger.LogWarning(ex, "Chat operation failed after the view was disposed.");
                BeginClientDisposal();
                return;
            }

            if (ex is FaultException<ChatIssue> chatFault)
            {
                _logger.LogDebug(ex, "Chat message rejected with {ChatIssue}.", chatFault.Detail);
                HandleChatFault(chatFault.Detail);
            }
            else if (ex is FaultException<AccessIssue> accessFault)
            {
                _logger.LogDebug(
                    ex,
                    "Chat operation rejected with {AccessIssue}.",
                    accessFault.Detail);
                _isConnected = false;
                if (accessFault.Detail == AccessIssue.SessionRequired)
                {
                    StatusMessage = GetText("Chat_msgSessionRequired");
                }
                else
                {
                    _connectionLost = true;
                    StatusMessage = GetText("Chat_msgConnectionLost");
                }
            }
            else if (ex is CommunicationException || ex is TimeoutException)
            {
                _logger.LogWarning(ex, "Chat connection failed.");
                _isConnected = false;
                _connectionLost = true;
                StatusMessage = GetText("Chat_msgConnectionLost");
            }
            else
            {
                _logger.LogError(ex, "Unexpected chat operation failure.");
                StatusMessage = GetText("Chat_msgSendFailed");
            }

            NotifyStateChanged();
        }

        private void HandleChatFault(ChatIssue issue)
        {
            switch (issue)
            {
                case ChatIssue.EmptyMessage:
                    StatusMessage = GetText("Chat_msgEmpty");
                    break;
                case ChatIssue.MessageTooLong:
                    StatusMessage = GetText("Chat_msgTooLong");
                    break;
                case ChatIssue.ContentNotAllowed:
                    StatusMessage = GetText("Chat_msgContentNotAllowed");
                    break;
                case ChatIssue.PlayerNotInChat:
                    StatusMessage = GetText("Chat_msgNotInChat");
                    break;
                default:
                    StatusMessage = GetText("Chat_msgSendFailed");
                    break;
            }
        }

        private void OnMessageReceived(ChatMessage message)
        {
            _dispatcher.BeginInvoke(new Action<ChatMessage>(AcceptMessage), message);
        }

        private void AcceptMessage(ChatMessage message)
        {
            if (_disposed
                || message == null
                || message.Scope != _scope
                || message.ContextId != _contextId)
            {
                return;
            }

            if (Messages.Count >= MaximumVisibleMessages)
            {
                Messages.RemoveAt(0);
            }

            Messages.Add(message);
        }

        private void OnConnectionLost()
        {
            _dispatcher.BeginInvoke(new Action(HandleConnectionLost));
        }

        private void HandleConnectionLost()
        {
            if (_disposed)
            {
                return;
            }

            _isConnected = false;
            _connectionLost = true;
            StatusMessage = GetText("Chat_msgConnectionLost");
            NotifyStateChanged();
        }

        private void BeginClientDisposal()
        {
            if (_isClientDisposalStarted)
            {
                return;
            }

            _isClientDisposalStarted = true;
            BackgroundJob<IChatClient, bool> job = new BackgroundJob<IChatClient, bool>(
                DisposeClientOnWorker,
                _client,
                OnClientDisposed,
                OnClientDisposalFailed);
            BackgroundWork.Start(job);
        }

        private void OnClientDisposalFailed(Exception ex, IChatClient client)
        {
            _logger.LogWarning(ex, "Chat connection could not be closed cleanly.");
        }

        private void NotifyStateChanged()
        {
            OnPropertyChanged(nameof(IsInputEnabled));
            OnPropertyChanged(nameof(ShowReconnectButton));
            SendCommand.RaiseCanExecuteChanged();
            ReconnectCommand.RaiseCanExecuteChanged();
        }
    }
}