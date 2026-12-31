using System;
using System.Collections.Generic;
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
            ChatServiceClient service = new ChatServiceClient(
                new InstanceContext(_callback),
                EndpointName);
            ICommunicationObject channel = service;
            bool opened = false;
            try
            {
                service.OpenChatSession(sessionKey);
                channel.Faulted += OnConnectionEnded;
                channel.Closed += OnConnectionEnded;
                if (channel.State == CommunicationState.Closed
                    || channel.State == CommunicationState.Faulted)
                {
                    throw new CommunicationException("The chat channel is unavailable.");
                }

                _service = service;
                opened = true;
            }
            finally
            {
                if (!opened)
                {
                    channel.Faulted -= OnConnectionEnded;
                    channel.Closed -= OnConnectionEnded;
                    Close(channel);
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

        private void OnConnectionEnded(object sender, EventArgs eventArgs)
        {
            if (!_disposed && ReferenceEquals(sender, _service))
            {
                ConnectionLost?.Invoke();
            }
        }

        private void ResetConnection()
        {
            ICommunicationObject channel = _service;
            _service = null;
            if (channel == null)
            {
                return;
            }

            channel.Faulted -= OnConnectionEnded;
            channel.Closed -= OnConnectionEnded;
            Close(channel);
        }
    }
}