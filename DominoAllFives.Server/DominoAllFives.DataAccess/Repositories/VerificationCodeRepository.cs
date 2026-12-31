using System.Data;
using System.Data.SqlClient;
using System.Linq;
using DominoAllFives.DataAccess.Models;
using DominoAllFives.Rules;

namespace DominoAllFives.DataAccess.Repositories
{
    /// <summary>Serializes updates to the managed challenge for an email and purpose.</summary>
    public sealed class VerificationCodeRepository
    {
        private const int PurposeColumnLength = 50;

        private readonly DominoAllFivesEntities _context;

        public VerificationCodeRepository(DominoAllFivesEntities context)
        {
            _context = context;
        }

        /// <summary>Locks the row or its key range for the caller's transaction.</summary>
        public VerificationCode FindForUpdate(string email, string purpose)
        {
            const string Query = @"SELECT * FROM dbo.VerificationCode WITH
                (UPDLOCK, HOLDLOCK, INDEX(UX_VerificationCode_Delivery))
                WHERE TargetEmail = @email AND Purpose = @purpose AND ResendAfter IS NOT NULL";
            return _context.VerificationCode.SqlQuery(Query,
                new SqlParameter("@email", SqlDbType.NVarChar, ServiceLimits.EmailLength)
                {
                    Value = email
                },
                new SqlParameter("@purpose", SqlDbType.VarChar, PurposeColumnLength)
                {
                    Value = purpose
                })
                .SingleOrDefault();
        }

        public void Add(VerificationCode challenge)
        {
            _context.VerificationCode.Add(challenge);
        }

        public void InvalidateAccountChallenges(int playerId)
        {
            _context.Database.ExecuteSqlCommand(
                @"UPDATE dbo.VerificationCode SET IsUsed = 1, SendReservation = NULL
                  WHERE IdPlayer = @id AND ResendAfter IS NOT NULL
                    AND Purpose IN ('PasswordRecovery', 'EmailChange')",
                new SqlParameter("@id", playerId));
        }
    }
}
