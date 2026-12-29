using System;
using System.ServiceModel;
using ChatService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Callbacks
{
    [CallbackBehavior(
        UseSynchronizationContext = false,
        ConcurrencyMode = ConcurrencyMode.Multiple)]
    internal sealed class ChatCallbackHandler : IChatServiceCallback
    {
        private readonly Action<ChatMessage> _onMessageReceived;

        public ChatCallbackHandler(Action<ChatMessage> onMessageReceived)
        {
            _onMessageReceived = onMessageReceived
                ?? throw new ArgumentNullException(nameof(onMessageReceived));
        }

        public void OnMessageReceived(ChatMessage message)
        {
            _onMessageReceived(message);
        }
    }
}