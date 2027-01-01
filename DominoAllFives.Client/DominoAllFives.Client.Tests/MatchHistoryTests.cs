using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels;
using DominoAllFivesService;
using NUnit.Framework;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    public sealed class MatchHistoryTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void Retry_InvalidPage_RetainsCursorAndSession(bool incompleteRecord)
        {
            // Arrange
            PlayerSession session = new PlayerSession();
            session.Start(1, "Orange", "es-MX", "test-session");
            HistoryClient client = new HistoryClient { IncompleteRecord = incompleteRecord };

            MatchHistoryViewModel CreateOnUi()
            {
                return new MatchHistoryViewModel(session, client, new MatchWorkerNavigation(),
                    ClearSession);
            }

            void ClearSession(string key, string message)
            {
                session.Clear();
            }

            MatchHistoryViewModel model = WpfTestHost.Invoke(CreateOnUi);

            bool CanRetryOnUi()
            {
                return WpfTestHost.Invoke(CanRetry);
            }

            bool CanRetry()
            {
                return model.CanRetry;
            }

            bool retryAvailable = SpinWait.SpinUntil(CanRetryOnUi, TimeSpan.FromSeconds(5));

            void Retry()
            {
                model.RetryCommand.Execute(null);
            }

            // Act
            WpfTestHost.Invoke(Retry);

            bool HasStatusOnUi()
            {
                return WpfTestHost.Invoke(HasExpectedStatus);
            }

            bool HasExpectedStatus()
            {
                return model.Status == LanguageManager.Instance["History_msgEmpty"];
            }

            // Assert
            bool completed = SpinWait.SpinUntil(HasStatusOnUi, TimeSpan.FromSeconds(5));
            Assert.That(new object[]
            {
                retryAvailable, completed, model.CanRetry, model.MatchHistoryEntries.Count,
                client.Cursor, client.SessionKeys
            }, Is.EqualTo(new object[]
            {
                true, true, false, 0, 0, new[] { "test-session", "test-session" }
            }));
        }

        [Test]
        public void OpenHistory_GuestSession_DoesNotSendRequest()
        {
            // Arrange
            PlayerSession session = new PlayerSession();
            session.StartGuest(Guid.NewGuid(), "GUEST", "guest-session", -1);
            HistoryClient client = new HistoryClient();

            MatchHistoryViewModel CreateOnUi()
            {
                return new MatchHistoryViewModel(session, client, new MatchWorkerNavigation(),
                    ClearSession);
            }

            void ClearSession(string key, string message)
            {
                session.Clear();
            }

            // Act
            MatchHistoryViewModel model = WpfTestHost.Invoke(CreateOnUi);

            // Assert
            Assert.That(new object[]
            {
                model.MatchHistoryEntries.Count, model.CanRetry, client.SessionKeys.Count
            }, Is.EqualTo(new object[]
            {
                0, false, 0
            }));
        }

        [TestCase(false, "Pineapple")]
        [TestCase(true, "GUEST")]
        public void DisplayHistory_UsesConfirmedWinnerAndOnlyAccountScores(
            bool guestWon, string winner)
        {
            // Arrange
            MatchRecord record = new MatchRecord
            {
                GuestWon = guestWon,
                Participants = new List<MatchParticipantRecord>
                {
                    new MatchParticipantRecord
                    {
                        Position = 2,
                        Username = "Orange",
                        Score = 60
                    },
                    new MatchParticipantRecord
                    {
                        Position = guestWon ? 2 : 1,
                        Username = "Pineapple",
                        Score = guestWon ? 60 : 105
                    }
                }
            };

            // Act
            MatchHistoryEntry entry = new MatchHistoryEntry(record, CultureInfo.InvariantCulture);

            // Assert
            Assert.That(new object[]
            {
                entry.WinnerName, entry.Participants.Count, entry.Participants[1].Score
            }, Is.EqualTo(new object[]
            {
                winner, 2, guestWon ? 60 : 105
            }));
        }

        [TestCase("es-MX")]
        [TestCase("pt-BR")]
        [TestCase("en-US")]
        public void DisplayHistory_UsesLocalCompletionDateWithoutSeconds(string language)
        {
            // Arrange
            CultureInfo culture = CultureInfo.GetCultureInfo(language);
            DateTime local = new DateTime(2026, 12, 29, 17, 4, 51, DateTimeKind.Local);
            MatchRecord record = new MatchRecord
            {
                PlayedAt = local.ToUniversalTime(),
                GuestWon = true,
                Participants = new List<MatchParticipantRecord>()
            };

            // Act
            MatchHistoryEntry entry = new MatchHistoryEntry(record, culture);

            // Assert
            Assert.That(new object[]
            {
                entry.MatchDate, entry.MatchTime
            }, Is.EqualTo(new object[]
            {
                local.ToString("d", culture), "17:04"
            }));
        }

        [Test]
        public void LoadMore_UsesLastVisibleId_AppendsRemainingMatch()
        {
            // Arrange
            PlayerSession session = new PlayerSession();
            session.Start(1, "Orange", "es-MX", "session");
            HistoryClient client = new HistoryClient
            {
                Paginated = true
            };

            MatchHistoryViewModel CreateOnUi()
            {
                return new MatchHistoryViewModel(session, client,
                    new MatchWorkerNavigation(), ClearSession);
            }

            void ClearSession(string key, string message)
            {
                session.Clear();
            }

            MatchHistoryViewModel model = WpfTestHost.Invoke(CreateOnUi);

            bool HasMoreOnUi()
            {
                return WpfTestHost.Invoke(HasMore);
            }

            bool HasMore()
            {
                return model.HasMore;
            }

            if (!SpinWait.SpinUntil(HasMoreOnUi, TimeSpan.FromSeconds(5)))
            {
                throw new TimeoutException("Timed out waiting for HasMoreOnUi.");
            }
            int firstPageSize = model.MatchHistoryEntries.Count;

            void LoadMore()
            {
                model.MoreCommand.Execute(null);
            }

            // Act
            WpfTestHost.Invoke(LoadMore);

            bool HasEntriesOnUi()
            {
                return WpfTestHost.Invoke(HasExpectedCount);
            }

            bool HasExpectedCount()
            {
                return model.MatchHistoryEntries.Count == 11;
            }

            if (!SpinWait.SpinUntil(HasEntriesOnUi, TimeSpan.FromSeconds(5)))
            {
                throw new TimeoutException("Timed out waiting for HasEntriesOnUi.");
            }

            // Assert
            Assert.That(new object[]
            {
                firstPageSize, model.HasMore, client.Cursor
            }, Is.EqualTo(new object[]
            {
                10, false, 2
            }));
        }

        private sealed class HistoryClient : IMatchHistoryClient
        {
            public bool IncompleteRecord { get; set; }
            public bool Paginated { get; set; }
            public int Cursor { get; private set; }
            public List<string> SessionKeys { get; } = new List<string>();

            public MatchHistory GetMatchHistory(string sessionKey, int beforeMatchId)
            {
                SessionKeys.Add(sessionKey);
                Cursor = beforeMatchId;
                if (IncompleteRecord && SessionKeys.Count == 1)
                {
                    return new MatchHistory
                    {
                        Matches = new List<MatchRecord>
                        {
                            new MatchRecord
                            {
                                MatchId = 7,
                                Participants = new List<MatchParticipantRecord>()
                            },
                            new MatchRecord { MatchId = 6, Participants = null }
                        }
                    };
                }

                if (Paginated)
                {
                    MatchHistory page = new MatchHistory
                    {
                        Matches = new List<MatchRecord>()
                    };
                    for (int id = Cursor == 0 ? 11 : Cursor - 1; id > 0; id--)
                    {
                        page.Matches.Add(new MatchRecord
                        {
                            MatchId = id,
                            Participants = new List<MatchParticipantRecord>()
                        });
                    }

                    return page;
                }

                return new MatchHistory
                {
                    Matches = SessionKeys.Count == 1 ? null : new List<MatchRecord>()
                };
            }
        }
    }
}
