using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity.Core.EntityClient;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.BusinessLogic.Security;
using DominoAllFives.BusinessLogic.Storage;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Models;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using Proxy = global::DominoAllFivesService;
using StoredPlayer = DominoAllFives.DataAccess.Models.Player;

namespace DominoAllFives.Server.AdditionalTest
{
    [TestFixture]
    [NonParallelizable]
    public sealed class SocialSqlTests
    {
        private const string TestDatabaseVariable = "DOMINO_REGISTRATION_TEST_DATABASE";
        private const string DisposablePrefix = "DominoRegistrationPhase1_";
        private const string Password = "Social.Test-2026";
        private const string Pending = "Pending";
        private const string Accepted = "Accepted";
        private const string Rejected = "Rejected";
        private const string Cancelled = "Cancelled";
        private const int Limit = 99;

        private readonly List<int> _activePlayers = new List<int>();
        private string _usernamePrefix;
        private string _passwordHash;

        [OneTimeSetUp]
        public void RequireDisposableLocalDatabase()
        {
            string database = Environment.GetEnvironmentVariable(TestDatabaseVariable);
            ConnectionStringSettings configured =
                ConfigurationManager.ConnectionStrings["DominoAllFivesEntities"];
            if (string.IsNullOrWhiteSpace(database) || configured == null)
            {
                Assert.Ignore("Requires an explicitly configured disposable social database.");
            }

            EntityConnectionStringBuilder entity =
                new EntityConnectionStringBuilder(configured.ConnectionString);
            SqlConnectionStringBuilder sql = new SqlConnectionStringBuilder(
                entity.ProviderConnectionString);
            string expectedSource = @"(localdb)\" + database;
            if (!database.StartsWith(DisposablePrefix, StringComparison.Ordinal)
                || !string.Equals(
                    sql.DataSource, expectedSource, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(sql.InitialCatalog, database, StringComparison.Ordinal)
                || !sql.IntegratedSecurity
                || !string.IsNullOrEmpty(sql.AttachDBFilename))
            {
                Assert.Fail("The configured SQL database is outside the disposable test instance.");
            }

            _passwordHash = PasswordHasher.HashPassword(Password);
        }

        [SetUp]
        public void SetUsernamePrefix()
        {
            _usernamePrefix = "social" + Guid.NewGuid().ToString("N").Substring(0, 12);
        }

        [TearDown]
        public void EndSessions()
        {
            foreach (int playerId in _activePlayers)
            {
                SessionManager.RemovePlayerSession(playerId);
            }

            _activePlayers.Clear();
        }

        [Test]
        public void SearchPlayers_PartialUsername_ReturnsMatchingVisiblePlayersAndTheirRelationships()
        {
            // Arrange
            StoredPlayer actor = AddPlayer("Actor");
            StoredPlayer friend = AddPlayer("Friend");
            StoredPlayer incoming = AddPlayer("Incoming");
            StoredPlayer outgoing = AddPlayer("Outgoing");
            StoredPlayer unrelated = AddPlayer("Unrelated");
            AddPlayer("Deleted", true);
            string actorKey = OpenSession(actor);
            SeedFriendship(actor, friend);
            int incomingId = SeedRequest(incoming, actor);
            int outgoingId = SeedRequest(actor, outgoing);

            // Act
            SocialPlayer[] matches = new DominoService().SearchPlayers(
                actorKey, _usernamePrefix.ToUpperInvariant());

            // Assert
            Assert.That(
                matches.Select(match => (match.IdPlayer, match.Relationship, match.RequestId)),
                Is.EquivalentTo(new[]
                {
                    (friend.IdPlayer, SocialRelationship.Friends, (int?)null),
                    (incoming.IdPlayer, SocialRelationship.Incoming, (int?)incomingId),
                    (outgoing.IdPlayer, SocialRelationship.Outgoing, (int?)outgoingId),
                    (unrelated.IdPlayer, SocialRelationship.None, (int?)null)
                }));
        }

        [Test]
        public void SocialPictures_StoredValidAndMalformedImages_ReturnsBoundedThumbnailAndEmptyFallback()
        {
            // Arrange
            StoredPlayer viewer = AddPlayer("Viewer");
            StoredPlayer valid = AddPlayer("Valid");
            StoredPlayer malformed = AddPlayer("Malformed");
            SeedFriendship(viewer, valid);
            SeedFriendship(viewer, malformed);
            string viewerKey = OpenSession(viewer);
            ProfilePictureStorage storage =
                new ProfilePictureStorage(NullLogger<ProfilePictureStorage>.Instance);
            string validName = storage.GenerateFileName(valid.IdPlayer, "social-test.png");
            string malformedName = storage.GenerateFileName(malformed.IdPlayer, "social-test.png");
            try
            {
                using (Bitmap picture = new Bitmap(96, 48))
                using (MemoryStream stream = new MemoryStream())
                {
                    picture.SetPixel(24, 12, Color.CornflowerBlue);
                    picture.Save(stream, ImageFormat.Png);
                    storage.SaveProfilePicture(validName, stream.ToArray());
                }

                byte[] malformedPng = { 137, 80, 78, 71, 13, 10, 26, 10 };
                storage.SaveProfilePicture(malformedName, malformedPng);
                using (DominoAllFivesEntities db = new DominoAllFivesEntities())
                {
                    db.Player.Single(
                        player => player.IdPlayer == valid.IdPlayer).ProfilePicture = validName;
                    db.Player.Single(player =>
                        player.IdPlayer == malformed.IdPlayer).ProfilePicture = malformedName;
                    db.SaveChanges();
                }

                // Act
                DominoService service = new DominoService();
                SocialPlayer[] friends = service.GetSocialSnapshot(viewerKey).Friends;
                SocialPlayer[] search = service.SearchPlayers(viewerKey, _usernamePrefix);
                byte[] friendThumbnail = friends.Single(
                    player => player.IdPlayer == valid.IdPlayer).Picture;
                byte[] searchThumbnail = search.Single(
                    player => player.IdPlayer == valid.IdPlayer).Picture;
                SocialPlayer malformedFriend = friends.Single(
                    player => player.IdPlayer == malformed.IdPlayer);
                SocialPlayer malformedResult = search.Single(
                    player => player.IdPlayer == malformed.IdPlayer);

                using (MemoryStream friendStream = new MemoryStream(friendThumbnail))
                using (MemoryStream searchStream = new MemoryStream(searchThumbnail))
                using (Image friendPicture = Image.FromStream(friendStream))
                using (Image searchPicture = Image.FromStream(searchStream))
                {

                    // Assert
                    Assert.That((friendPicture.Width, friendPicture.Height, searchPicture.Width,
                            searchPicture.Height,
                                malformedFriend.Picture.Length, malformedResult.Picture.Length),
                        Is.EqualTo((48, 24, 48, 24, 0, 0)));
                }
            }
            finally
            {
                try
                {
                    storage.DeleteProfilePicture(validName);
                }
                finally
                {
                    storage.DeleteProfilePicture(malformedName);
                }
            }
        }

        [Test]
        public void GetPublicProfile_ActiveGuest_ReadsAccountStatistics()
        {
            // Arrange
            StoredPlayer player = AddPlayer("Public");
            DominoService service = new DominoService();
            GuestSession guest = service.LoginAsGuest();
            try
            {

                // Act
                PlayerProfile profile = service.GetPublicProfile(guest.SessionKey, player.IdPlayer);

                // Assert
                Assert.That((profile.Username, profile.Statistics.GamesWon),
                    Is.EqualTo((player.Username, 2)));
            }
            finally
            {
                service.Logout(guest.SessionKey);
            }
        }

        [Test]
        public void GetPublicProfile_ExistingPlayer_SerializesOnlyPublicProfileData()
        {
            // Arrange
            StoredPlayer viewer = AddPlayer("Viewer");
            StoredPlayer player = AddPlayer("Public");
            string viewerKey = OpenSession(viewer);

            // Act
            PlayerProfile profile = new DominoService().GetPublicProfile(
                viewerKey, player.IdPlayer);
            DataContractSerializer serializer = new DataContractSerializer(typeof(PlayerProfile));

            string serialized;
            using (MemoryStream stream = new MemoryStream())
            {
                serializer.WriteObject(stream, profile);
                serialized = System.Text.Encoding.UTF8.GetString(stream.ToArray());
            }

            bool hasPrivateData = serialized.Contains(player.Email)
                || serialized.Contains(player.PasswordHash)
                || serialized.Contains(viewerKey)
                || serialized.Contains("IdPlayer");

            // Assert
            Assert.That((profile.Username, profile.Statistics.GamesWon, hasPrivateData),
                Is.EqualTo((player.Username, 2, false)));
        }

        [Test]
        public void GetPublicProfile_DeletedPlayer_ReturnsPlayerNotFound()
        {
            // Arrange
            StoredPlayer viewer = AddPlayer("Viewer");
            StoredPlayer deleted = AddPlayer("Deleted", true);
            string viewerKey = OpenSession(viewer);

            // Act
            PlayerProfile GetPublicProfile()
            {
                return new DominoService().GetPublicProfile(viewerKey, deleted.IdPlayer);
            }

            // Assert
            Assert.That(GetPublicProfile,
                Throws.TypeOf<FaultException<ProfileIssue>>().With.Property("Detail")
                    .EqualTo(ProfileIssue.PlayerNotFound));
        }

        [Test]
        public void GetSocialSnapshot_BannedActorWithAnExistingLease_ReturnsPermissionDenied()
        {
            // Arrange
            StoredPlayer actor = AddPlayer("Actor");
            string actorKey = OpenSession(actor);
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                StoredPlayer stored = db.Player.Single(player => player.IdPlayer == actor.IdPlayer);
                stored.IsBanned = true;
                db.SaveChanges();
            }

            // Act
            SocialSnapshot GetSnapshot()
            {
                return new DominoService().GetSocialSnapshot(actorKey);
            }

            // Assert
            Assert.That(GetSnapshot,
                Throws.TypeOf<FaultException<AccessIssue>>().With.Property("Detail")
                    .EqualTo(AccessIssue.PermissionDenied));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SendFriendRequest_RegisteredTarget_PersistsForLaterRead(bool initiallyOnline)
        {
            // Arrange
            StoredPlayer actor = AddPlayer("Sender");
            StoredPlayer target = AddPlayer("Receiver");
            string actorKey = OpenSession(actor);
            string targetKey = initiallyOnline ? OpenSession(target) : null;
            DominoService service = new DominoService();

            // Act
            SocialOutcome outcome = service.SendFriendRequest(actorKey, target.IdPlayer);
            bool onlineWhenSent = SessionManager.GetPresence(
                target.IdPlayer) == PlayerPresence.Online;
            if (!initiallyOnline)
            {
                targetKey = OpenSession(target);
            }

            SocialSnapshot received = service.GetSocialSnapshot(targetKey);
            SocialSnapshot sent = service.GetSocialSnapshot(actorKey);

            // Assert
            Assert.That((outcome, onlineWhenSent, sent.Sent.Single().IdRequest,
                    sent.Sent.Single().Player.IdPlayer, received.Received.Single().Player.IdPlayer),
                Is.EqualTo((SocialOutcome.Success,
                    initiallyOnline, received.Received.Single().IdRequest,
                    target.IdPlayer, actor.IdPlayer)));
        }

        [Test]
        public void SendFriendRequest_SelfDuplicateCrossedDeletedAndFriends_RejectsEachInvalidState()
        {
            // Arrange
            StoredPlayer actor = AddPlayer("Sender");
            StoredPlayer target = AddPlayer("Receiver");
            StoredPlayer deleted = AddPlayer("Deleted", true);
            string actorKey = OpenSession(actor);
            string targetKey = OpenSession(target);
            DominoService service = new DominoService();

            // Act
            SocialOutcome self = service.SendFriendRequest(actorKey, actor.IdPlayer);
            SocialOutcome unavailable = service.SendFriendRequest(actorKey, deleted.IdPlayer);
            SocialOutcome sent = service.SendFriendRequest(actorKey, target.IdPlayer);
            SocialOutcome duplicate = service.SendFriendRequest(actorKey, target.IdPlayer);
            SocialOutcome crossed = service.SendFriendRequest(targetKey, actor.IdPlayer);
            int requestId = service.GetSocialSnapshot(targetKey).Received.Single().IdRequest;
            SocialOutcome accepted = service.AcceptFriendRequest(targetKey, requestId);
            SocialOutcome friends = service.SendFriendRequest(actorKey, target.IdPlayer);

            // Assert
            Assert.That((self, unavailable, sent, duplicate, crossed, accepted, friends),
                Is.EqualTo((SocialOutcome.CannotAddSelf,
                    SocialOutcome.PlayerUnavailable, SocialOutcome.Success,
                    SocialOutcome.RequestAlreadyPending,
                        SocialOutcome.IncomingRequestPending, SocialOutcome.Success,
                    SocialOutcome.AlreadyFriends)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task SendFriendRequest_ConcurrentDuplicateOrCrossed_StoresOnePendingRequest(
            bool crossed)
        {
            // Arrange
            StoredPlayer first = AddPlayer("First");
            StoredPlayer second = AddPlayer("Second");
            string firstKey = OpenSession(first);
            string secondKey = OpenSession(second);
            int secondTarget = crossed ? first.IdPlayer : second.IdPlayer;
            string secondActor = crossed ? secondKey : firstKey;

            SocialOutcome FirstSendRequest()
            {
                return new DominoService().SendFriendRequest(firstKey, second.IdPlayer);
            }

            SocialOutcome SecondSendRequest()
            {
                return new DominoService().SendFriendRequest(secondActor, secondTarget);
            }

            // Act
            SocialOutcome[] results = await Race(
                FirstSendRequest,
                SecondSendRequest);
            string[] states = ReadRequestStates(first, second);

            SocialOutcome collision = crossed
                ? SocialOutcome.IncomingRequestPending
                : SocialOutcome.RequestAlreadyPending;

            // Assert
            Assert.That((results.Count(outcome => outcome == SocialOutcome.Success),
                    results.Count(outcome => outcome == collision), string.Join(",", states)),
                Is.EqualTo((1, 1, Pending)));
        }

        [Test]
        public async Task SendFriendRequest_ConcurrentLastOutgoingSlot_EnforcesIndependentPendingLimit()
        {
            // Arrange
            StoredPlayer sender = AddPlayer("Sender");
            StoredPlayer first = AddPlayer("First");
            StoredPlayer second = AddPlayer("Second");
            StoredPlayer recorded = AddPlayer("Recorded");
            SeedRequest(sender, recorded, Rejected);
            SeedRequest(sender, recorded, Cancelled);
            SeedRequest(sender, recorded, Accepted);
            SeedPendingRequests(sender, AddPlayers(Limit - 1));
            string senderKey = OpenSession(sender);

            SocialOutcome FirstSendRequest()
            {
                return new DominoService().SendFriendRequest(senderKey, first.IdPlayer);
            }

            SocialOutcome SecondSendRequest()
            {
                return new DominoService().SendFriendRequest(senderKey, second.IdPlayer);
            }

            // Act
            SocialOutcome[] results = await Race(
                FirstSendRequest,
                SecondSendRequest);
            int pending = new DominoService().GetSocialSnapshot(senderKey).Sent.Length;

            // Assert
            Assert.That((results.Count(outcome => outcome == SocialOutcome.Success),
                    results.Count(outcome => outcome == SocialOutcome.OutgoingRequestLimitReached),
                        pending),
                Is.EqualTo((1, 1, Limit)));
        }

        [Test]
        public void ResolveFriendRequest_ThirdPartiesAndWrongRoles_LeavePendingRequestUnchanged()
        {
            // Arrange
            StoredPlayer sender = AddPlayer("Sender");
            StoredPlayer receiver = AddPlayer("Receiver");
            StoredPlayer third = AddPlayer("Third");
            string senderKey = OpenSession(sender);
            string receiverKey = OpenSession(receiver);
            string thirdKey = OpenSession(third);
            int requestId = SeedRequest(sender, receiver);
            DominoService service = new DominoService();

            // Act
            SocialOutcome[] results =
            {
                service.AcceptFriendRequest(thirdKey, requestId),
                service.RejectFriendRequest(thirdKey, requestId),
                service.CancelFriendRequest(thirdKey, requestId),
                service.AcceptFriendRequest(senderKey, requestId),
                service.RejectFriendRequest(senderKey, requestId),
                service.CancelFriendRequest(receiverKey, requestId)
            };

            // Assert
            Assert.That((results.All(outcome => outcome == SocialOutcome.RequestUnavailable),
                    ReadRequestStates(sender, receiver).Single(), CountFriendships(sender)),
                Is.EqualTo((true, Pending, 0)));
        }

        [Test]
        public void ResolveFriendRequest_RejectionAndCancellation_AllowNewRequestAndPreserveHistory()
        {
            // Arrange
            StoredPlayer sender = AddPlayer("Sender");
            StoredPlayer receiver = AddPlayer("Receiver");
            string senderKey = OpenSession(sender);
            string receiverKey = OpenSession(receiver);
            int initialId = SeedRequest(sender, receiver);
            DominoService service = new DominoService();

            // Act
            SocialOutcome rejected = service.RejectFriendRequest(receiverKey, initialId);
            SocialOutcome resent = service.SendFriendRequest(senderKey, receiver.IdPlayer);
            int secondId = service.GetSocialSnapshot(senderKey).Sent.Single().IdRequest;
            SocialOutcome cancelled = service.CancelFriendRequest(senderKey, secondId);
            SocialOutcome repeated = service.CancelFriendRequest(senderKey, secondId);
            SocialOutcome sentAgain = service.SendFriendRequest(senderKey, receiver.IdPlayer);

            // Assert
            Assert.That((rejected, resent, cancelled, repeated, sentAgain,
                    string.Join(",", ReadRequestStates(sender, receiver)),
                        CountFriendships(sender)),
                Is.EqualTo((SocialOutcome.Success, SocialOutcome.Success, SocialOutcome.Success,
                    SocialOutcome.RequestUnavailable,
                        SocialOutcome.Success, "Rejected,Cancelled,Pending", 0)));
        }

        [Test]
        public void AcceptFriendRequest_ValidPendingRequest_CreatesOneCanonicalFriendship()
        {
            // Arrange
            StoredPlayer receiver = AddPlayer("Receiver");
            StoredPlayer sender = AddPlayer("Sender");
            string receiverKey = OpenSession(receiver);
            string senderKey = OpenSession(sender);
            int requestId = SeedRequest(sender, receiver);
            DominoService service = new DominoService();

            // Act
            SocialOutcome accepted = service.AcceptFriendRequest(receiverKey, requestId);
            SocialOutcome stale = service.CancelFriendRequest(senderKey, requestId);
            bool canonical;
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                canonical = db.Database.SqlQuery<int>(
                    "SELECT IdPlayer1 FROM dbo.Friendship WHERE IdPlayer2 = @p0", sender.IdPlayer)
                    .Single() == receiver.IdPlayer;
            }

            // Assert
            Assert.That((accepted, stale, canonical, ReadRequestStates(sender, receiver).Single(),
                    service.GetSocialSnapshot(senderKey).Friends.Single().IdPlayer,
                    service.GetSocialSnapshot(receiverKey).Friends.Single().IdPlayer),
                Is.EqualTo((SocialOutcome.Success, SocialOutcome.RequestUnavailable, true, Accepted,
                    receiver.IdPlayer, sender.IdPlayer)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AcceptFriendRequest_EitherPlayerAtFriendLimit_LeavesRequestPending(
            bool senderAtLimit)
        {
            // Arrange
            StoredPlayer sender = AddPlayer("Sender");
            StoredPlayer receiver = AddPlayer("Receiver");
            StoredPlayer full = senderAtLimit ? sender : receiver;
            SeedFriendships(full, AddPlayers(Limit));
            string receiverKey = OpenSession(receiver);
            string senderKey = OpenSession(sender);
            int requestId = SeedRequest(sender, receiver);
            DominoService service = new DominoService();
            StoredPlayer other = AddPlayer("Other");

            // Act
            SocialOutcome accepted = service.AcceptFriendRequest(receiverKey, requestId);
            SocialOutcome sent = service.SendFriendRequest(senderKey, other.IdPlayer);
            SocialOutcome directedAtFull = service.SendFriendRequest(
                OpenSession(other), full.IdPlayer);
            SocialOutcome expectedSent =
                senderAtLimit ? SocialOutcome.FriendLimitReached : SocialOutcome.Success;

            // Assert
            Assert.That((accepted, sent,
                directedAtFull, ReadRequestStates(sender, receiver).Single(),
                    CountFriendships(full)),
                Is.EqualTo((SocialOutcome.FriendLimitReached,
                    expectedSent, SocialOutcome.FriendLimitReached,
                    Pending, Limit)));
        }

        [Test]
        public async Task AcceptFriendRequest_CompetingForLastFriendSlot_OnlyOneIsAccepted()
        {
            // Arrange
            StoredPlayer recipient = AddPlayer("Receiver");
            StoredPlayer first = AddPlayer("First");
            StoredPlayer second = AddPlayer("Second");
            SeedFriendships(recipient, AddPlayers(Limit - 1));
            int firstRequest = SeedRequest(first, recipient);
            int secondRequest = SeedRequest(second, recipient);
            string recipientKey = OpenSession(recipient);

            SocialOutcome FirstAcceptRequest()
            {
                return new DominoService().AcceptFriendRequest(recipientKey, firstRequest);
            }

            SocialOutcome SecondAcceptRequest()
            {
                return new DominoService().AcceptFriendRequest(recipientKey, secondRequest);
            }

            // Act
            SocialOutcome[] results = await Race(
                FirstAcceptRequest,
                SecondAcceptRequest);
            string[] states =
            {
                ReadRequestStates(first, recipient).Single(),
                ReadRequestStates(second, recipient).Single()
            };

            // Assert
            Assert.That((results.Count(outcome => outcome == SocialOutcome.Success),
                    results.Count(outcome => outcome == SocialOutcome.FriendLimitReached),
                    states.Count(state => state == Accepted), CountFriendships(recipient)),
                Is.EqualTo((1, 1, 1, Limit)));
        }

        [TestCase("cancel")]
        [TestCase("reject")]
        [TestCase("accept")]
        public async Task AcceptFriendRequest_ConcurrentResolution_OnlyOneMutationCommits(
            string alternative)
        {
            // Arrange
            StoredPlayer sender = AddPlayer("Sender");
            StoredPlayer receiver = AddPlayer("Receiver");
            string senderKey = OpenSession(sender);
            string receiverKey = OpenSession(receiver);
            int requestId = SeedRequest(sender, receiver);

            SocialOutcome AcceptInitialRequest()
            {
                return new DominoService().AcceptFriendRequest(receiverKey, requestId);
            }

            Func<SocialOutcome> resolve = AcceptInitialRequest;
            if (alternative == "cancel")
            {
                SocialOutcome CancelRequest()
                {
                    return new DominoService().CancelFriendRequest(senderKey, requestId);
                }

                resolve = CancelRequest;
            }
            else if (alternative == "reject")
            {
                SocialOutcome RejectRequest()
                {
                    return new DominoService().RejectFriendRequest(receiverKey, requestId);
                }

                resolve = RejectRequest;
            }

            SocialOutcome AcceptRequest()
            {
                return new DominoService().AcceptFriendRequest(receiverKey, requestId);
            }

            // Act
            SocialOutcome[] results = await Race(
                AcceptRequest, resolve);
            string state = ReadRequestStates(sender, receiver).Single();
            bool consistent = state != Pending
                && CountFriendships(sender) == (state == Accepted ? 1 : 0);

            // Assert
            Assert.That((results.Count(outcome => outcome == SocialOutcome.Success),
                    results.Count(outcome => outcome == SocialOutcome.RequestUnavailable),
                        consistent),
                Is.EqualTo((1, 1, true)));
        }

        [Test]
        public void AcceptFriendRequest_PersistenceFailure_RollsBackBothChanges()
        {
            // Arrange
            StoredPlayer sender = AddPlayer("Sender");
            StoredPlayer receiver = AddPlayer("Receiver");
            int requestId = SeedRequest(sender, receiver);
            string receiverKey = OpenSession(receiver);
            DominoService service = new DominoService();
            const string constraint = "CK_Phase3TestRejectAccepted";

            bool persistenceFault;
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                db.Database.ExecuteSqlCommand(
                    "ALTER TABLE dbo.FriendRequest ADD CONSTRAINT " + constraint
                    + " CHECK ([State] <> 'Accepted' OR IdFriendRequest <> "
                    + requestId.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")");
                try
                {

                    // Act
                    service.AcceptFriendRequest(receiverKey, requestId);
                    persistenceFault = false;
                }
                catch (FaultException)
                {
                    persistenceFault = true;
                }
                finally
                {
                    db.Database.ExecuteSqlCommand(
                        "ALTER TABLE dbo.FriendRequest DROP CONSTRAINT " + constraint);
                }
            }

            // Assert
            Assert.That((persistenceFault,
                CountFriendships(sender), ReadRequestStates(sender, receiver).Single()),
                Is.EqualTo((true, 0, Pending)));
        }

        [Test]
        public void GetSocialSnapshot_StoredRelationships_SortsFriendsAndRequests()
        {
            // Arrange
            StoredPlayer actor = AddPlayer("Actor");
            StoredPlayer zelda = AddPlayer("Zelda");
            StoredPlayer alice = AddPlayer("Alice");
            StoredPlayer firstSender = AddPlayer("FirstSender");
            StoredPlayer secondSender = AddPlayer("SecondSender");
            StoredPlayer firstTarget = AddPlayer("FirstTarget");
            StoredPlayer secondTarget = AddPlayer("SecondTarget");
            string actorKey = OpenSession(actor);
            DateTime newer = DateTime.UtcNow;
            DateTime older = newer.AddDays(-1);
            SeedFriendship(actor, zelda);
            SeedFriendship(actor, alice);
            int receivedNewer = SeedRequest(secondSender, actor, timestamp: newer);
            int receivedOlder = SeedRequest(firstSender, actor, timestamp: older);
            int sentNewer = SeedRequest(actor, secondTarget, timestamp: newer);
            int sentOlder = SeedRequest(actor, firstTarget, timestamp: older);

            // Act
            SocialSnapshot snapshot = new DominoService().GetSocialSnapshot(actorKey);

            // Assert
            Assert.That((string.Join(",", snapshot.Friends.Select(friend => friend.Username)),
                    string.Join(",", snapshot.Received.Select(request => request.IdRequest)),
                    string.Join(",", snapshot.Sent.Select(request => request.IdRequest))),
                Is.EqualTo((string.Join(",", alice.Username, zelda.Username),
                    string.Join(",", receivedOlder, receivedNewer),
                        string.Join(",", sentOlder, sentNewer))));
        }

        [Test]
        public void RemoveFriend_SecondPlayerRemovesRelationship_AllowsNewRequest()
        {
            // Arrange
            StoredPlayer first = AddPlayer("First");
            StoredPlayer second = AddPlayer("Second");
            string firstKey = OpenSession(first);
            string secondKey = OpenSession(second);
            SeedFriendship(first, second);
            SeedRequest(first, second, Accepted);
            DominoService service = new DominoService();

            // Act
            SocialOutcome removed = service.RemoveFriend(secondKey, first.IdPlayer);
            SocialOutcome repeated = service.RemoveFriend(firstKey, second.IdPlayer);
            SocialOutcome requested = service.SendFriendRequest(secondKey, first.IdPlayer);

            // Assert
            Assert.That((removed, repeated,
                requested, service.GetSocialSnapshot(firstKey).Friends.Length,
                    service.GetSocialSnapshot(secondKey).Friends.Length,
                    string.Join(",", ReadRequestStates(first, second))),
                Is.EqualTo((SocialOutcome.Success,
                    SocialOutcome.FriendshipUnavailable, SocialOutcome.Success,
                    0, 0, "Accepted,Pending")));
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task DeleteAccount_CompetesWithSendOrAccept_LeavesNoLiveSocialRelationship(
            bool accept)
        {
            // Arrange
            StoredPlayer actor = AddPlayer("Actor");
            StoredPlayer deleting = AddPlayer("Deleting");
            StoredPlayer existingFriend = AddPlayer("ExistingFriend");
            SeedFriendship(deleting, existingFriend);
            int unrelatedPending = SeedRequest(existingFriend, deleting);
            string actorKey = OpenSession(actor);
            string deletingKey = OpenSession(deleting);

            SocialOutcome SendInitialRequest()
            {
                return new DominoService().SendFriendRequest(actorKey, deleting.IdPlayer);
            }

            Func<SocialOutcome> operation = SendInitialRequest;
            if (accept)
            {
                int requestId = SeedRequest(deleting, actor);

                SocialOutcome AcceptRequest()
                {
                    return new DominoService().AcceptFriendRequest(actorKey, requestId);
                }

                operation = AcceptRequest;
            }

            SocialOutcome SendRequest()
            {
                new DominoService().DeleteAccount(deletingKey, Password);
                return SocialOutcome.Success;
            }

            // Act
            SocialOutcome[] results = await Race(operation, SendRequest);
            bool expectedSocialOutcome = results[0] == SocialOutcome.Success
                || results[0] == SocialOutcome.PlayerUnavailable
                || results[0] == SocialOutcome.RequestUnavailable;
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {

                // Assert
                Assert.That((expectedSocialOutcome,
                        db.Player.Single(player => player.IdPlayer == deleting.IdPlayer).IsDeleted,
                        db.PlayerStats.Any(stats => stats.IdPlayer == deleting.IdPlayer),
                        CountFriendships(deleting),
                        ReadRequestStates(actor, deleting).Any(state => state == Pending),
                        db.FriendRequest.Single(
                            request => request.IdFriendRequest == unrelatedPending).State,
                        SessionManager.GetPresence(deleting.IdPlayer)),
                    Is.EqualTo((true, true, true, 0, false, Cancelled, PlayerPresence.Offline)));
            }
        }

        [Test]
        public void SocialUpdates_SendAndAccept_NotifyOnlyParticipantsThroughGeneratedProxy()
        {
            // Arrange
            StoredPlayer sender = AddPlayer("Sender");
            StoredPlayer receiver = AddPlayer("Receiver");
            StoredPlayer unrelated = AddPlayer("Unrelated");
            string senderKey = OpenSession(sender);
            string receiverKey = OpenSession(receiver);
            string unrelatedKey = OpenSession(unrelated);
            using (SocialCallbackProbe senderProbe = new SocialCallbackProbe())
            using (SocialCallbackProbe receiverProbe = new SocialCallbackProbe())
            using (SocialCallbackProbe unrelatedProbe = new SocialCallbackProbe())
            using (SocialWcfHost host = new SocialWcfHost())
            {
                Proxy.SocialServiceClientBase senderClient = host.CreateClient(senderProbe);
                Proxy.SocialServiceClientBase receiverClient = host.CreateClient(receiverProbe);
                Proxy.SocialServiceClientBase unrelatedClient = host.CreateClient(unrelatedProbe);
                try
                {
                    senderClient.OpenSocialSession(senderKey);
                    receiverClient.OpenSocialSession(receiverKey);
                    unrelatedClient.OpenSocialSession(unrelatedKey);

                    // Act
                    Proxy.SocialOutcome sent = senderClient.SendFriendRequest(
                        senderKey, receiver.IdPlayer);
                    bool senderNotified = senderProbe.WaitForChange();
                    bool receiverNotified = receiverProbe.WaitForChange();
                    int requestId = receiverClient.GetSocialSnapshot(
                        receiverKey).Received.Single().IdRequest;
                    Proxy.SocialOutcome accepted = receiverClient.AcceptFriendRequest(
                        receiverKey, requestId);
                    bool senderNotifiedAgain = senderProbe.WaitForChange();
                    bool receiverNotifiedAgain = receiverProbe.WaitForChange();
                    bool unrelatedNotified = unrelatedProbe.WaitForChange(
                        TimeSpan.FromMilliseconds(300));
                    int friendId = senderClient.GetSocialSnapshot(
                        senderKey).Friends.Single().IdPlayer;

                    // Assert
                    Assert.That(
                        (sent, accepted, senderNotified, receiverNotified, senderNotifiedAgain,
                            receiverNotifiedAgain, unrelatedNotified, friendId),
                        Is.EqualTo(
                            (Proxy.SocialOutcome.Success, Proxy.SocialOutcome.Success, true, true,
                            true, true, false, receiver.IdPlayer)));
                }
                finally
                {
                    senderClient.Abort();
                    receiverClient.Abort();
                    unrelatedClient.Abort();
                }
            }
        }

        [Test]
        public void SocialUpdates_LateOldChannelClose_LeavesReplacementSubscribed()
        {
            // Arrange
            StoredPlayer sender = AddPlayer("Sender");
            StoredPlayer receiver = AddPlayer("Receiver");
            string senderKey = OpenSession(sender);
            string receiverKey = OpenSession(receiver);
            using (SocialCallbackProbe oldProbe = new SocialCallbackProbe())
            using (SocialCallbackProbe replacementProbe = new SocialCallbackProbe())
            using (SocialWcfHost host = new SocialWcfHost())
            {
                Proxy.SocialServiceClientBase oldClient = host.CreateClient(oldProbe);
                Proxy.SocialServiceClientBase replacement = host.CreateClient(replacementProbe);
                try
                {
                    oldClient.OpenSocialSession(receiverKey);
                    replacement.OpenSocialSession(receiverKey);

                    // Act
                    oldClient.Close();
                    SocialOutcome outcome = new DominoService().SendFriendRequest(
                        senderKey, receiver.IdPlayer);
                    bool replacementNotified = replacementProbe.WaitForChange();
                    bool oldNotified = oldProbe.WaitForChange(TimeSpan.FromMilliseconds(200));

                    // Assert
                    Assert.That((outcome, replacementNotified, oldNotified,
                            replacement.GetSocialSnapshot(
                                receiverKey).Received.Single().Player.IdPlayer),
                        Is.EqualTo((SocialOutcome.Success, true, false, sender.IdPlayer)));
                }
                finally
                {
                    oldClient.Abort();
                    replacement.Abort();
                }
            }
        }

        [Test]
        public void SocialUpdates_FailedCallbackAndReconnect_PreservesAndReloadsPersistedRequest()
        {
            // Arrange
            StoredPlayer sender = AddPlayer("Sender");
            StoredPlayer receiver = AddPlayer("Receiver");
            string senderKey = OpenSession(sender);
            string receiverKey = OpenSession(receiver);
            using (SocialCallbackProbe faultingProbe = new SocialCallbackProbe(abortOnChange: true))
            using (SocialCallbackProbe freshProbe = new SocialCallbackProbe())
            using (SocialWcfHost host = new SocialWcfHost())
            {
                Proxy.SocialServiceClientBase faulting = host.CreateClient(faultingProbe);
                Proxy.SocialServiceClientBase replacement = host.CreateClient(freshProbe);
                try
                {
                    faulting.OpenSocialSession(receiverKey);

                    // Act
                    SocialOutcome outcome = new DominoService().SendFriendRequest(
                        senderKey, receiver.IdPlayer);
                    bool failedDuringCallback = faultingProbe.WaitForChange();
                    replacement.OpenSocialSession(receiverKey);
                    int senderId = replacement.GetSocialSnapshot(
                        receiverKey).Received.Single().Player.IdPlayer;

                    // Assert
                    Assert.That((outcome, failedDuringCallback,
                        senderId, ReadRequestStates(sender, receiver).Single()),
                        Is.EqualTo((SocialOutcome.Success, true, sender.IdPlayer, Pending)));
                }
                finally
                {
                    faulting.Abort();
                    replacement.Abort();
                }
            }
        }

        [Test]
        public void SocialPresence_LoginLogoutAndRevocation_NotifyOnlyActiveFriends()
        {
            // Arrange
            StoredPlayer observing = AddPlayer("Observing");
            StoredPlayer friend = AddPlayer("Friend");
            StoredPlayer stranger = AddPlayer("Stranger");
            string observingKey = OpenSession(observing);
            string strangerKey = OpenSession(stranger);
            SeedFriendship(observing, friend);
            using (SocialCallbackProbe friendProbe = new SocialCallbackProbe())
            using (SocialCallbackProbe strangerProbe = new SocialCallbackProbe())
            using (SocialWcfHost host = new SocialWcfHost())
            {
                Proxy.SocialServiceClientBase observer = host.CreateClient(friendProbe);
                Proxy.SocialServiceClientBase outsider = host.CreateClient(strangerProbe);
                try
                {
                    observer.OpenSocialSession(observingKey);
                    outsider.OpenSocialSession(strangerKey);
                    bool initiallyOnline = observer.GetSocialSnapshot(
                        observingKey).Friends.Single().IsOnline;
                    DominoService service = new DominoService();

                    // Act
                    string friendKey = service.LoginWithAccount(
                        Credentials.ForLogin(friend.Username, Password)).SessionKey;
                    _activePlayers.Add(friend.IdPlayer);
                    bool loginNotified = friendProbe.WaitForChange();
                    bool loggedIn = observer.GetSocialSnapshot(
                        observingKey).Friends.Single().IsOnline;
                    service.Logout(friendKey);
                    bool logoutNotified = friendProbe.WaitForChange();
                    bool loggedOut = !observer.GetSocialSnapshot(
                        observingKey).Friends.Single().IsOnline;
                    SessionManager.RemoveSession(observingKey);
                    OpenSession(friend);
                    bool revokedNotified = friendProbe.WaitForChange(
                        TimeSpan.FromMilliseconds(300));
                    bool strangerNotified = strangerProbe.WaitForChange(
                        TimeSpan.FromMilliseconds(300));

                    // Assert
                    Assert.That(
                        (initiallyOnline, loginNotified, loggedIn, logoutNotified, loggedOut,
                            revokedNotified, strangerNotified),
                        Is.EqualTo((false, true, true, true, true, false, false)));
                }
                finally
                {
                    observer.Abort();
                    outsider.Abort();
                }
            }
        }

        [Test]
        public void SocialPresence_FriendInAMatch_ContinuesAppearingOnline()
        {
            // Arrange
            StoredPlayer viewer = AddPlayer("Viewer");
            StoredPlayer friend = AddPlayer("Friend");
            string viewerKey = OpenSession(viewer);
            OpenSession(friend);
            SeedFriendship(viewer, friend);
            int matchId = friend.IdPlayer;
            MatchManager matches = MatchManager.Instance;
            matches.CreateMatch(matchId, new[] { viewer.IdPlayer, friend.IdPlayer }, 100);
            try
            {

                // Act
                SocialPlayer online = new DominoService().GetSocialSnapshot(
                    viewerKey).Friends.Single();

                // Assert
                Assert.That((online.IdPlayer,
                    online.IsOnline), Is.EqualTo((friend.IdPlayer, true)));
            }
            finally
            {
                matches.RemoveMatch(matchId);
            }
        }

        [Test]
        [Category("SocialExpiry")]
        public async Task SocialPresence_LeaseExpires_UpdatesStillConnectedFriend()
        {
            // Arrange
            StoredPlayer viewer = AddPlayer("Viewer");
            StoredPlayer friend = AddPlayer("Friend");
            string viewerKey = OpenSession(viewer);
            OpenSession(friend);
            SeedFriendship(viewer, friend);
            using (SocialCallbackProbe probe = new SocialCallbackProbe())
            using (SocialWcfHost host = new SocialWcfHost())
            {
                Proxy.SocialServiceClientBase observer = host.CreateClient(probe);
                try
                {
                    observer.OpenSocialSession(viewerKey);
                    bool initiallyOnline = observer.GetSocialSnapshot(
                        viewerKey).Friends.Single().IsOnline;
                    DateTime deadline = DateTime.UtcNow.AddSeconds(65);
                    bool notified;
                    do
                    {
                        SessionManager.RenewSession(viewerKey);
                        notified = probe.WaitForChange(TimeSpan.Zero);
                        if (!notified)
                        {

                            // Act
                            await Task.Delay(TimeSpan.FromSeconds(1));
                        }
                    } while (!notified && DateTime.UtcNow < deadline);

                    bool finallyOnline = observer.GetSocialSnapshot(
                        viewerKey).Friends.Single().IsOnline;

                    // Assert
                    Assert.That((initiallyOnline,
                        notified, finallyOnline), Is.EqualTo((true, true, false)));
                }
                finally
                {
                    observer.Abort();
                }
            }
        }

        private static int SeedRequest(
            StoredPlayer sender, StoredPlayer receiver,
                string state = Pending, DateTime? timestamp = null)
        {
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                FriendRequest request = new FriendRequest
                {
                    IdSender = sender.IdPlayer,
                    IdReceiver = receiver.IdPlayer,
                    State = state,
                    Timestamp = timestamp ?? DateTime.UtcNow
                };
                db.FriendRequest.Add(request);
                db.SaveChanges();
                return request.IdFriendRequest;
            }
        }

        private static void SeedPendingRequests(
            StoredPlayer sender, IEnumerable<StoredPlayer> receivers)
        {
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                List<FriendRequest> requests = new List<FriendRequest>();
                foreach (StoredPlayer receiver in receivers)
                {
                    requests.Add(new FriendRequest
                    {
                        IdSender = sender.IdPlayer,
                        IdReceiver = receiver.IdPlayer,
                        State = Pending,
                        Timestamp = DateTime.UtcNow
                    });
                }

                db.FriendRequest.AddRange(requests);
                db.SaveChanges();
            }
        }

        private static string[] ReadRequestStates(StoredPlayer first, StoredPlayer second)
        {
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                return db.FriendRequest.Where(request =>
                        (request.IdSender == first.IdPlayer
                            && request.IdReceiver == second.IdPlayer)
                        || (request.IdSender == second.IdPlayer
                        && request.IdReceiver == first.IdPlayer))
                    .OrderBy(request => request.IdFriendRequest)
                    .Select(request => request.State)
                    .ToArray();
            }
        }

        private static void SeedFriendship(StoredPlayer first, StoredPlayer second)
        {
            SeedFriendships(first, new[] { second });
        }

        private static void SeedFriendships(StoredPlayer player, IEnumerable<StoredPlayer> friends)
        {
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            using (System.Data.Entity.DbContextTransaction transaction =
                db.Database.BeginTransaction())
            {
                foreach (StoredPlayer friend in friends)
                {
                    int first = Math.Min(player.IdPlayer, friend.IdPlayer);
                    int second = Math.Max(player.IdPlayer, friend.IdPlayer);
                    db.Database.ExecuteSqlCommand(
                        "INSERT dbo.Friendship (IdPlayer1, IdPlayer2) VALUES (@p0, @p1)",
                            first, second);
                }

                transaction.Commit();
            }
        }

        private static int CountFriendships(StoredPlayer player)
        {
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                return db.Database.SqlQuery<int>(
                    "SELECT COUNT(*) FROM dbo.Friendship WHERE IdPlayer1 = @p0 OR IdPlayer2 = @p0",
                    player.IdPlayer).Single();
            }
        }

        private static async Task<SocialOutcome[]> Race(
            Func<SocialOutcome> first, Func<SocialOutcome> second)
        {
            TaskCompletionSource<bool> start = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            Task<SocialOutcome> firstTask = StartAfterSignal(start.Task, first);
            Task<SocialOutcome> secondTask = StartAfterSignal(start.Task, second);
            start.SetResult(true);
            return await Task.WhenAll(firstTask, secondTask);
        }

        private static async Task<SocialOutcome> StartAfterSignal(
            Task start, Func<SocialOutcome> operation)
        {
            await start.ConfigureAwait(false);
            return operation();
        }

        private StoredPlayer AddPlayer(string suffix, bool deleted = false)
        {
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                StoredPlayer player = NewStoredPlayer(suffix, deleted);
                db.Player.Add(player);
                db.SaveChanges();
                return player;
            }
        }

        private StoredPlayer[] AddPlayers(int count)
        {
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                StoredPlayer[] players = new StoredPlayer[count];
                for (int index = 0; index < count; index++)
                {
                    players[index] = NewStoredPlayer("Seed" + index);
                }

                db.Player.AddRange(players);
                db.SaveChanges();
                return players;
            }
        }

        private StoredPlayer NewStoredPlayer(string suffix, bool deleted = false)
        {
            string username = _usernamePrefix + suffix;
            return new StoredPlayer
            {
                Username = username,
                Email = username + "@example.test",
                PasswordHash = _passwordHash,
                PreferredLanguageId = "en-US",
                IsDeleted = deleted,
                DeletedAt = deleted ? (DateTime?)DateTime.UtcNow : null,
                PlayerStats = new PlayerStats
                {
                    GamesWon = 2,
                    GamesPlayed = 3,
                    TotalPointsScored = 200
                }
            };
        }

        private string OpenSession(StoredPlayer player)
        {
            _activePlayers.Add(player.IdPlayer);
            return SessionManager.CreateSession(player.IdPlayer);
        }
    }
}
