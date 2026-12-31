using System;
using System.Collections.Generic;

using ChatService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Interfaces
{
    /// <summary>
    /// Provides real-time chat operations and notifications independently of WCF transport.
    /// </summary>
    public interface IChatClient : IDisposable
    {
        event Action<ChatMessage> MessageReceived;
        event Action ConnectionLost;

        void Open(string sessionKey);
        void SendMessage(ChatMessage message);
        List<ChatMessage> GetMissedMessages(
            ChatScope scope,
            int contextId,
            int lastSequenceNumber);
    }
}