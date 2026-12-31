namespace DominoAllFives.Rules
{
    internal static class ServiceLimits
    {
        internal const int ChatMessageLength = 150;
        internal const int EmailLength = 254;
        internal const int HistoryPageSize = 10;
        internal const int VerificationCodeLength = 6;
        internal const int VerificationLifetimeSeconds = 120;
        internal const int ProfilePictureBytes = 1024 * 1024;
    }
}
