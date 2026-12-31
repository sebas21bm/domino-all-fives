using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.BusinessLogic.Managers
{
    /// <summary>
    /// Stores a bounded in-memory ring buffer of recent chat messages per active lobby or match.
    /// </summary>
    public sealed class ChatMessageHistory
    {
        public const int DefaultCapacity = 50;

        private readonly ConcurrentDictionary<Tuple<ChatScope, int>, ContextBuffer> _contexts =
            new ConcurrentDictionary<Tuple<ChatScope, int>, ContextBuffer>();
        private readonly int _capacity;

        public ChatMessageHistory(int capacity = DefaultCapacity)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            _capacity = capacity;
        }

        public int AddMessage(ChatMessage message)
        {
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            if (message.ContextId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(message));
            }

            Tuple<ChatScope, int> contextKey = Tuple.Create(message.Scope, message.ContextId);
            ContextBuffer buffer = _contexts.GetOrAdd(contextKey, CreateBuffer);
            int sequenceNumber = buffer.AddMessage(message);
            message.SequenceNumber = sequenceNumber;
            return sequenceNumber;
        }

        public List<ChatMessage> GetMessagesAfter(
            ChatScope scope,
            int contextId,
            int lastSequenceNumber)
        {
            if (contextId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(contextId));
            }

            if (lastSequenceNumber < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lastSequenceNumber));
            }

            Tuple<ChatScope, int> contextKey = Tuple.Create(scope, contextId);
            if (!_contexts.TryGetValue(contextKey, out ContextBuffer buffer))
            {
                return new List<ChatMessage>();
            }

            return buffer.GetMessagesAfter(lastSequenceNumber);
        }

        public void ClearContext(ChatScope scope, int contextId)
        {
            if (contextId <= 0)
            {
                return;
            }

            Tuple<ChatScope, int> contextKey = Tuple.Create(scope, contextId);
            _contexts.TryRemove(contextKey, out ContextBuffer _);
        }

        private static ChatMessage CreateCopy(ChatMessage source, int sequenceNumber)
        {
            return new ChatMessage
            {
                SequenceNumber = sequenceNumber,
                ContextId = source.ContextId,
                Scope = source.Scope,
                SenderId = source.SenderId,
                SenderUsername = source.SenderUsername,
                Content = source.Content
            };
        }

        private ContextBuffer CreateBuffer(Tuple<ChatScope, int> contextKey)
        {
            return new ContextBuffer(_capacity);
        }

        private sealed class ContextBuffer
        {
            private readonly object _syncLock = new object();
            private readonly ChatMessage[] _entries;
            private int _writeIndex;
            private int _count;
            private int _lastSequenceNumber;

            public ContextBuffer(int capacity)
            {
                _entries = new ChatMessage[capacity];
            }

            public int AddMessage(ChatMessage message)
            {
                lock (_syncLock)
                {
                    _lastSequenceNumber++;
                    _entries[_writeIndex] = CreateCopy(message, _lastSequenceNumber);
                    _writeIndex = (_writeIndex + 1) % _entries.Length;
                    if (_count < _entries.Length)
                    {
                        _count++;
                    }

                    return _lastSequenceNumber;
                }
            }

            public List<ChatMessage> GetMessagesAfter(int lastSequenceNumber)
            {
                lock (_syncLock)
                {
                    List<ChatMessage> missed = new List<ChatMessage>();
                    if (_count == 0 || lastSequenceNumber >= _lastSequenceNumber)
                    {
                        return missed;
                    }

                    int startIndex = _count < _entries.Length ? 0 : _writeIndex;
                    for (int offset = 0; offset < _count; offset++)
                    {
                        int index = (startIndex + offset) % _entries.Length;
                        ChatMessage entry = _entries[index];
                        if (entry.SequenceNumber > lastSequenceNumber)
                        {
                            missed.Add(CreateCopy(entry, entry.SequenceNumber));
                        }
                    }

                    return missed;
                }
            }
        }
    }
}