using System;

namespace DominoAllFives.Server.Infrastructure
{
    internal sealed class SessionCallbackRegistration<TCallback> where TCallback : class
    {
        public TCallback Callback { get; }
        public string SessionKey { get; }

        public SessionCallbackRegistration(TCallback callback, string sessionKey)
        {
            Callback = callback ?? throw new ArgumentNullException(nameof(callback));
            SessionKey = sessionKey;
        }
    }
}
