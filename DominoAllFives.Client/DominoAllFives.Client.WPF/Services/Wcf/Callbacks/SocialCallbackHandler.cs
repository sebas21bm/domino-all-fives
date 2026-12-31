using System;
using System.ServiceModel;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Callbacks
{
    [CallbackBehavior(UseSynchronizationContext = false,
        ConcurrencyMode = ConcurrencyMode.Multiple)]
    internal sealed class SocialCallbackHandler : ISocialServiceCallback
    {
        internal event Action Changed;

        public void OnSocialChanged()
        {
            Changed?.Invoke();
        }
    }
}
