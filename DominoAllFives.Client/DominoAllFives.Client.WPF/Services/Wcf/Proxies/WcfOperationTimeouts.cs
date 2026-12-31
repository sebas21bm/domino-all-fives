using System;

namespace DominoAllFives.Client.WPF.Services.Wcf
{
    internal static class WcfOperationTimeouts
    {
        internal static readonly TimeSpan emailDelivery = TimeSpan.FromSeconds(25);
    }
}
