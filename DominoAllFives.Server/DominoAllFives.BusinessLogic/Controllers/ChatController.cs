using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.BusinessLogic.Resources;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Models;
using DominoAllFives.DataAccess.Repositories;

using Player = DominoAllFives.Contracts.Domain.Player;
using StoredPlayer = DominoAllFives.DataAccess.Models.Player;

namespace DominoAllFives.BusinessLogic.Controllers
{
    public sealed class ChatController
    {
        private const int MaximumMessageLength = 150;

        private static readonly HashSet<string> blockedWords =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> collapsedBlockedWords =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private readonly LobbyManager _lobbyManager;
        private readonly MatchManager _matchManager;
        private readonly ChatMessageHistory _messageHistory = new ChatMessageHistory();

        static ChatController()
        {
            LoadBlockedWords();
        }

        public ChatController(LobbyManager lobbyManager, MatchManager matchManager)
        {
            _lobbyManager = lobbyManager
                ?? throw new ArgumentNullException(nameof(lobbyManager));
            _matchManager = matchManager
                ?? throw new ArgumentNullException(nameof(matchManager));
        }

        public Player GetAuthenticatedPlayer(string sessionKey)
        {
            int playerId = SessionManager.GetPlayerId(sessionKey);
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                PlayerRepository playerRepository = new PlayerRepository(context);
                StoredPlayer storedPlayer = playerRepository.GetById(playerId);
                if (storedPlayer == null || storedPlayer.IsDeleted || storedPlayer.IsBanned)
                {
                    SessionManager.RemoveSession(sessionKey);
                    throw new KeyNotFoundException();
                }

                return new Player
                {
                    PlayerId = storedPlayer.IdPlayer,
                    Username = storedPlayer.Username,
                    IsGuest = storedPlayer.IsGuest
                };
            }
        }

        public List<int> SendMessage(Player sender, ChatMessage message)
        {
            ValidatePlayer(sender);
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            if (message.ContextId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(message));
            }

            if (sender.IsGuest)
            {
                throw new UnauthorizedAccessException();
            }

            List<int> recipientIds = GetAuthorizedRecipientIds(
                message.Scope,
                message.ContextId,
                sender.PlayerId,
                nameof(message));
            string normalizedContent = ValidateAndNormalizeContent(message.Content);
            message.SenderId = sender.PlayerId;
            message.SenderUsername = sender.Username;
            message.Content = normalizedContent;
            _messageHistory.AddMessage(message);
            return recipientIds;
        }

        public List<ChatMessage> GetMissedMessages(
            Player player,
            ChatScope scope,
            int contextId,
            int lastSequenceNumber)
        {
            ValidatePlayer(player);
            if (contextId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(contextId));
            }

            if (lastSequenceNumber < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lastSequenceNumber));
            }

            if (player.IsGuest)
            {
                throw new UnauthorizedAccessException();
            }

            GetAuthorizedRecipientIds(scope, contextId, player.PlayerId, nameof(scope));
            return _messageHistory.GetMessagesAfter(scope, contextId, lastSequenceNumber);
        }

        public void ClearContext(ChatScope scope, int contextId)
        {
            _messageHistory.ClearContext(scope, contextId);
        }

        private static void ValidatePlayer(Player player)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            if (player.PlayerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(player));
            }

            if (string.IsNullOrWhiteSpace(player.Username))
            {
                throw new ArgumentException(
                    "The player username cannot be empty.",
                    nameof(player));
            }
        }

        private static string ValidateAndNormalizeContent(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                throw new ChatRuleException(ChatIssue.EmptyMessage);
            }

            string trimmedContent = content.Trim();
            if (trimmedContent.Length > MaximumMessageLength)
            {
                throw new ChatRuleException(ChatIssue.MessageTooLong);
            }

            if (ContainsBlockedWord(trimmedContent))
            {
                throw new ChatRuleException(ChatIssue.ContentNotAllowed);
            }

            return trimmedContent;
        }

        private static void LoadBlockedWords()
        {
            string[] lists =
            {
                BlockedWords.Spanish,
                BlockedWords.English,
                BlockedWords.Portuguese
            };
            char[] separators = { ',', ';', '\r', '\n' };

            foreach (string list in lists)
            {
                if (string.IsNullOrWhiteSpace(list))
                {
                    continue;
                }

                string[] entries = list.Split(separators, StringSplitOptions.RemoveEmptyEntries);
                foreach (string entry in entries)
                {
                    string normalized = RemoveDiacritics(entry.Trim());
                    if (normalized.Length > 0)
                    {
                        blockedWords.Add(normalized);
                        collapsedBlockedWords.Add(CollapseRepeatedCharacters(normalized));
                    }
                }
            }
        }

        private static bool ContainsBlockedWord(string content)
        {
            string normalized = RemoveDiacritics(content);
            StringBuilder currentWord = new StringBuilder();
            StringBuilder spacedLetters = new StringBuilder();

            foreach (char character in normalized)
            {
                if (char.IsLetterOrDigit(character))
                {
                    currentWord.Append(character);
                }
                else if (currentWord.Length > 0)
                {
                    if (EvaluateWord(currentWord, spacedLetters))
                    {
                        return true;
                    }
                }
            }

            if (currentWord.Length > 0 && EvaluateWord(currentWord, spacedLetters))
            {
                return true;
            }

            return spacedLetters.Length > 1 && IsBlockedWord(spacedLetters.ToString());
        }

        private static bool EvaluateWord(StringBuilder currentWord, StringBuilder spacedLetters)
        {
            string word = currentWord.ToString();
            currentWord.Clear();

            if (word.Length == 1)
            {
                spacedLetters.Append(word[0]);
                return false;
            }

            if (spacedLetters.Length > 1 && IsBlockedWord(spacedLetters.ToString()))
            {
                return true;
            }

            spacedLetters.Clear();
            return IsBlockedWord(word);
        }

        private static bool IsBlockedWord(string word)
        {
            if (blockedWords.Contains(word))
            {
                return true;
            }

            string collapsed = CollapseRepeatedCharacters(word);
            return collapsed.Length < word.Length && collapsedBlockedWords.Contains(collapsed);
        }

        private static string CollapseRepeatedCharacters(string word)
        {
            StringBuilder result = new StringBuilder(word.Length);
            char previous = '\0';

            foreach (char character in word)
            {
                char lowered = char.ToLowerInvariant(character);
                if (lowered != previous)
                {
                    result.Append(character);
                    previous = lowered;
                }
            }

            return result.ToString();
        }

        private static string RemoveDiacritics(string text)
        {
            string decomposed = text.Normalize(NormalizationForm.FormD);
            StringBuilder builder = new StringBuilder(decomposed.Length);

            foreach (char character in decomposed)
            {
                UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(character);
                if (category != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(character);
                }
            }

            return builder.ToString();
        }

        private List<int> GetAuthorizedRecipientIds(
            ChatScope scope,
            int contextId,
            int playerId,
            string scopeParameterName)
        {
            switch (scope)
            {
                case ChatScope.Lobby:
                    return _lobbyManager.GetChatRecipientIds(contextId, playerId);
                case ChatScope.Match:
                    return _matchManager.GetChatRecipientIds(contextId, playerId);
                default:
                    throw new ArgumentOutOfRangeException(scopeParameterName);
            }
        }
    }
}