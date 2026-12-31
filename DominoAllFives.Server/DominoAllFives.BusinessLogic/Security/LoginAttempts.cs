using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.BusinessLogic.Security
{
    /// <summary>
    /// Tracks consecutive incorrect credentials independently of account sanctions.
    /// </summary>
    internal static class LoginAttempts
    {
        internal const int MaximumIdentifierLength = 254;
        private const int FailureLimit = 5;
        private const int UnknownIdentifierCapacity = 4096;

        private static readonly TimeSpan lockoutDuration = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan unknownRetention = TimeSpan.FromMinutes(15);
        private static readonly object attemptsLock = new object();
        private static readonly Dictionary<int, FailureWindow> accounts =
            new Dictionary<int, FailureWindow>();
        private static readonly LinkedList<UnknownAttempt> recentUnknownAttempts =
            new LinkedList<UnknownAttempt>();
        private static readonly Dictionary<string, LinkedListNode<UnknownAttempt>> unknown =
            new Dictionary<string, LinkedListNode<UnknownAttempt>>(StringComparer.Ordinal);
        private static DateTime nextCleanup;

        public static void ValidateAccountAttempt(int playerId)
        {
            lock (attemptsLock)
            {
                DateTime now = DateTime.UtcNow;
                RemoveObsoleteWindows(now);
                if (accounts.TryGetValue(
                    playerId, out FailureWindow window) && window.IsBlocked(now))
                {
                    throw new AccountRuleException(AccountIssue.LoginTemporarilyBlocked);
                }
            }
        }

        // Authentication serializes password verification for a known player with its SQL row lock.
        public static AccountIssue RecordAccountFailure(int playerId)
        {
            lock (attemptsLock)
            {
                accounts.TryGetValue(playerId, out FailureWindow window);
                window = window.RecordFailure(DateTime.UtcNow, DateTime.MaxValue);
                accounts[playerId] = window;
                return window.Issue;
            }
        }

        public static void ResetAccount(int playerId)
        {
            lock (attemptsLock)
            {
                accounts.Remove(playerId);
            }
        }

        public static bool TryRecordUnknownFailure(string identifier, out AccountIssue issue)
        {
            string key = HashUnknownIdentifier(identifier);
            lock (attemptsLock)
            {
                DateTime now = DateTime.UtcNow;
                RemoveObsoleteWindows(now);
                unknown.TryGetValue(key, out LinkedListNode<UnknownAttempt> existing);
                FailureWindow window = existing == null ? default : existing.Value.Window;
                if (window.IsBlocked(now))
                {
                    issue = window.Issue;
                    return false;
                }

                window = window.RecordFailure(now, now.Add(unknownRetention));
                if (existing != null)
                {
                    RemoveUnknownAttempt(existing);
                }
                else if (unknown.Count >= UnknownIdentifierCapacity)
                {
                    RemoveUnknownAttempt(recentUnknownAttempts.Last);
                }

                unknown.Add(key, recentUnknownAttempts.AddFirst(new UnknownAttempt(key, window)));
                issue = window.Issue;
                return true;
            }
        }

        private static void RemoveObsoleteWindows(DateTime now)
        {
            if (now < nextCleanup)
            {
                return;
            }

            nextCleanup = now.Add(lockoutDuration);
            List<int> expiredAccounts = new List<int>();
            foreach (KeyValuePair<int, FailureWindow> entry in accounts)
            {
                if (entry.Value.ExpiresAt <= now)
                {
                    expiredAccounts.Add(entry.Key);
                }
            }

            foreach (int playerId in expiredAccounts)
            {
                accounts.Remove(playerId);
            }

            LinkedListNode<UnknownAttempt> current = recentUnknownAttempts.Last;
            while (current != null)
            {
                LinkedListNode<UnknownAttempt> previous = current.Previous;
                if (current.Value.Window.ExpiresAt <= now)
                {
                    RemoveUnknownAttempt(current);
                }

                current = previous;
            }
        }

        private static void RemoveUnknownAttempt(LinkedListNode<UnknownAttempt> attempt)
        {
            unknown.Remove(attempt.Value.Key);
            recentUnknownAttempts.Remove(attempt);
        }

        private static string HashUnknownIdentifier(string identifier)
        {
            byte[] normalized = Encoding.UTF8.GetBytes(identifier.ToUpperInvariant());
            using (SHA256 hash = SHA256.Create())
            {
                return Convert.ToBase64String(hash.ComputeHash(normalized));
            }
        }

        private readonly struct UnknownAttempt
        {
            public string Key { get; }
            public FailureWindow Window { get; }

            public UnknownAttempt(string key, FailureWindow window)
            {
                Key = key;
                Window = window;
            }
        }

        private readonly struct FailureWindow
        {
            private readonly int _count;
            public DateTime ExpiresAt { get; }
            public AccountIssue Issue
            {
                get
                {
                    return _count >= FailureLimit
                        ? AccountIssue.LoginTemporarilyBlocked
                        : AccountIssue.InvalidCredentials;
                }
            }

            private FailureWindow(int count, DateTime expiresAt)
            {
                _count = count;
                ExpiresAt = expiresAt;
            }

            public bool IsBlocked(DateTime now)
            {
                return _count >= FailureLimit && ExpiresAt > now;
            }

            public FailureWindow RecordFailure(DateTime now, DateTime retainUntil)
            {
                int count = 1;
                if (ExpiresAt > now)
                {
                    count = _count + 1;
                }

                DateTime expiresAt = retainUntil;
                if (count >= FailureLimit)
                {
                    expiresAt = now.Add(lockoutDuration);
                }

                return new FailureWindow(count, expiresAt);
            }
        }
    }
}
