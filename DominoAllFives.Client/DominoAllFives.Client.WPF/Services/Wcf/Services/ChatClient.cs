using System;
using System.ServiceModel;
using ChatService;
using DominoAllFives.Client.WPF.Services.Wcf.Callbacks;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    public sealed class ChatClient : IChatClient
    {
        private const string EndpointName = "ChatEndpoint";

        private static readonly ILogger<ChatClient> logger =
            LoggerFactoryProvider.CreateLogger<ChatClient>();

        private readonly ChatCallbackHandler _callback;
        private ChatServiceClient _service;
        private EventHandler _connectionEnded;
        private bool _disposed;

        public ChatClient()
        {
            _callback = new ChatCallbackHandler(OnMessageReceived);
        }

        public event Action<ChatMessage> MessageReceived;
        public event Action ConnectionLost;

        public void Open(string sessionKey)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(ChatClient));
            }

            ResetConnection();
            try
            {
                ChatServiceClient service = new ChatServiceClient(
                    new InstanceContext(_callback),
                    EndpointName);
                ConnectionNotification notification = new ConnectionNotification(this, service);
                _service = service;
                ICommunicationObject channel = service;
                _connectionEnded = notification.OnConnectionEnded;
                channel.Faulted += _connectionEnded;
                channel.Closed += _connectionEnded;
                service.OpenChatSession(sessionKey);
            }
            catch (CommunicationException)
            {
                ResetConnection();
                throw;
            }
            catch (TimeoutException)
            {
                ResetConnection();
                throw;
            }
        }

        public void SendMessage(ChatMessage message)
        {
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            GetOpenService().SendMessage(message);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            ResetConnection();
        }

        private static void Close(ICommunicationObject channel)
        {
            if (channel.State == CommunicationState.Closed)
            {
                return;
            }

            if (channel.State == CommunicationState.Faulted)
            {
                logger.LogDebug("Aborting faulted chat WCF channel.");
                channel.Abort();
                return;
            }

            try
            {
                channel.Close();
            }
            catch (CommunicationException ex)
            {
                logger.LogWarning(ex, "The chat WCF channel could not be closed cleanly.");
                channel.Abort();
            }
            catch (TimeoutException ex)
            {
                logger.LogWarning(ex, "The chat WCF channel timed out while closing.");
                channel.Abort();
            }
        }

        private ChatServiceClient GetOpenService()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(ChatClient));
            }

            return _service ?? throw new InvalidOperationException("No active chat session.");
        }

        private void OnMessageReceived(ChatMessage message)
        {
            MessageReceived?.Invoke(message);
        }

        private void ResetConnection()
        {
            ICommunicationObject channel = _service;
            _service = null;
            if (channel == null)
            {
                return;
            }

            channel.Faulted -= _connectionEnded;
            channel.Closed -= _connectionEnded;
            _connectionEnded = null;
            Close(channel);
        }

        private void NotifyConnectionLost(ChatServiceClient service)
        {
            if (ReferenceEquals(service, _service))
            {
                ConnectionLost?.Invoke();
            }
        }

        private sealed class ConnectionNotification
        {
            private readonly ChatClient _owner;
            private readonly ChatServiceClient _service;

            public ConnectionNotification(ChatClient owner, ChatServiceClient service)
            {
                _owner = owner;
                _service = service;
            }

            public void OnConnectionEnded(object sender, EventArgs eventArgs)
            {
                _owner.NotifyConnectionLost(_service);
            }
        }
    }
}