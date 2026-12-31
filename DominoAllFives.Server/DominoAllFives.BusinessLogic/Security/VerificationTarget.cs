using System;

namespace DominoAllFives.BusinessLogic.Security
{
    internal sealed class VerificationTarget
    {
        internal string Email { get; }
        internal string Purpose { get; }
        internal Guid Context { get; }

        internal VerificationTarget(string email, string purpose, Guid context)
        {
            Email = email;
            Purpose = purpose;
            Context = context;
        }
    }
}
