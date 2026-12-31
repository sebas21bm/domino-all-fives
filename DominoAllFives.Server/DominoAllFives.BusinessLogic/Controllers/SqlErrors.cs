using System;
using System.Data.SqlClient;

namespace DominoAllFives.BusinessLogic.Controllers
{
    internal static class SqlErrors
    {
        internal const string ActiveEmailConstraint = "'UQ_Player_Email_Active'";
        internal const string UsernameConstraint = "'UQ_Player_Username'";

        private const int DuplicateIndex = 2601;
        private const int DuplicateKey = 2627;
        private const int CommandTimeout = -2;
        private const int DeadlockVictim = 1205;
        private const int ConnectionReset = 10054;
        private const int NetworkNameUnavailable = 64;

        internal static bool IsUniqueViolation(SqlException error)
        {
            return error.Number == DuplicateIndex || error.Number == DuplicateKey;
        }

        internal static bool IsTransient(Exception error)
        {
            Exception cause = error.GetBaseException();
            if (cause is SqlException sql)
            {
                return sql.Number == CommandTimeout || sql.Number == DeadlockVictim
                    || sql.Number == ConnectionReset || sql.Number == NetworkNameUnavailable;
            }

            return cause is TimeoutException;
        }
    }
}
