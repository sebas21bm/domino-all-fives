using System;
using System.Collections.Generic;
using System.ServiceModel;

using ChatService;
using DominoAllFives.Client.WPF.Services.Wcf.Callbacks;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    public sealed class ChatClient : IChatClient
    {
        private const string EndpointName = "ChatEndpoint";

        private volatile DuplexChannel<ChatServiceClient> _connection;
        private volatile bool _disposed;

        public event Action<ChatMessage> MessageReceived;
        public event Action ConnectionLost;

        public void Open(string sessionKey)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(ChatClient));
            }

            ResetConnection();
            void StartSession(ChatServiceClient proxy)
            {
                proxy.OpenChatSession(sessionKey);
            }

            DuplexChannel<ChatServiceClient> connection = CreateConnection();
            _connection = connection;
            if (_disposed)
            {
                ResetConnection();
                throw new ObjectDisposedException(nameof(ChatClient));
            }

            bool opened = false;
            try
            {
                connection.Open(StartSession);
                opened = true;
            }
            finally
            {
                if (!opened && ReferenceEquals(_connection, connection))
                {
                    _connection = null;
                }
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

        public List<ChatMessage> GetMissedMessages(
            ChatScope scope,
            int contextId,
            int lastSequenceNumber)
        {
            return GetOpenService().GetMissedMessages(scope, contextId, lastSequenceNumber);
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

        private DuplexChannel<ChatServiceClient> CreateConnection()
        {
            DuplexChannel<ChatServiceClient> connection = null;

            void ReceiveMessage(ChatMessage message)
            {
                if (connection.IsActive && ReferenceEquals(_connection, connection))
                {
                    MessageReceived?.Invoke(message);
                }
            }

            void NotifyDisconnect()
            {
                if (!_disposed && ReferenceEquals(_connection, connection))
                {
                    ConnectionLost?.Invoke();
                }
            }

            ChatCallbackHandler callback = new ChatCallbackHandler(ReceiveMessage);
            ChatServiceClient service = new ChatServiceClient(
                new InstanceContext(callback), EndpointName);
            connection = new DuplexChannel<ChatServiceClient>(service, NotifyDisconnect);
            return connection;
        }

        private ChatServiceClient GetOpenService()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(ChatClient));
            }

            DuplexChannel<ChatServiceClient> connection = _connection;
            if (connection == null)
            {
                throw new InvalidOperationException("No active chat session.");
            }

            if (!connection.IsActive)
            {
                throw new CommunicationException("No active chat session.");
            }

            return connection.Proxy;
        }

        private void ResetConnection()
        {
            DuplexChannel<ChatServiceClient> connection = _connection;
            _connection = null;
            connection?.Release();
        }
    }
}
