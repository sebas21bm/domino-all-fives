using System;
using System.ServiceModel;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.Contracts.Services;
using NUnit.Framework;

namespace DominoAllFives.Server.AdditionalTest
{
    [TestFixture]
    [NonParallelizable]
    public sealed class LobbyServiceWcfTests
    {
        [Test]
        public void OpenLobbySession_InvalidKey_ReturnsTypedAccessFaultOverNamedPipe()
        {
            // Arrange
            string address = "net.pipe://localhost/DominoAllFives/LobbyTest/"
                + Guid.NewGuid().ToString("N");
            NetNamedPipeBinding binding =
                new NetNamedPipeBinding(NetNamedPipeSecurityMode.None);
            using (ServiceHost host = new ServiceHost(
                typeof(LobbyService),
                new Uri(address)))
            {
                host.AddServiceEndpoint(typeof(ILobbyService), binding, string.Empty);
                host.Open();
                DuplexChannelFactory<ILobbyService> factory =
                    new DuplexChannelFactory<ILobbyService>(
                        new InstanceContext(new Callback()),
                        binding,
                        new EndpointAddress(address));
                ILobbyService channel = factory.CreateChannel();
                try
                {
                    void OpenInvalidSession()
                    {
                        channel.OpenLobbySession("invalid-session-key");
                    }

                    // Act
                    TestDelegate openSession = OpenInvalidSession;

                    // Assert
                    Assert.That(
                        openSession,
                        Throws.TypeOf<FaultException<AccessIssue>>()
                            .With.Property("Detail").EqualTo(AccessIssue.SessionRequired));
                }
                finally
                {
                    ((ICommunicationObject)channel).Abort();
                    factory.Abort();
                }
            }
        }

        [Test]
        public void JoinLobby_GuestReentersAndLogsOut_ReleasesWaitingSeat()
        {
            // Arrange
            const int HostId = 90152;
            LobbyManager manager = LobbyManager.Instance;
            Lobby lobby = manager.CreateLobby(new Player
            {
                PlayerId = HostId,
                Username = "Host"
            },
                new LobbySettings
                {
                    MaxPlayers = 2,
                    TargetPoints = 100
                });
            GuestSession guest = SessionManager.CreateGuestSession();
            Uri address = new Uri(
                "net.pipe://localhost/lobby-guest/" + Guid.NewGuid().ToString("N"));
            NetNamedPipeBinding binding = new NetNamedPipeBinding(NetNamedPipeSecurityMode.None);
            using (ServiceHost host = new ServiceHost(typeof(LobbyService), address))
            {
                host.AddServiceEndpoint(typeof(ILobbyService), binding, string.Empty);
                DuplexChannelFactory<ILobbyService> factory =
                    new DuplexChannelFactory<ILobbyService>(
                    new InstanceContext(new Callback()), binding, new EndpointAddress(address));
                ILobbyService channel = factory.CreateChannel();
                try
                {
                    host.Open();
                    channel.OpenLobbySession(guest.SessionKey);
                    channel.JoinLobby(lobby.LobbyCode);
                    channel.LeaveLobby();

                    // Act
                    channel.JoinLobby(lobby.LobbyCode);
                    Player member = channel.GetLobby(lobby.LobbyCode).Participants[1];
                    SessionManager.RemoveSession(guest.SessionKey);

                    // Assert
                    Assert.That((member.PlayerId, member.IsGuest, member.Username,
                        manager.GetLobby(lobby.LobbyCode).Participants.Count),
                        Is.EqualTo((guest.ParticipationId, true, guest.Username, 1)));
                }
                finally
                {
                    ((ICommunicationObject)channel).Abort();
                    factory.Abort();
                    SessionManager.RemoveSession(guest.SessionKey);
                    manager.CloseLobby(HostId);
                }
            }
        }

        private sealed class Callback : ILobbyCallback
        {
            public void OnLobbyChanged(Lobby lobby)
            {
            }

            public void OnLobbyClosed()
            {
            }

            public void OnPlayerExpelled(bool isBanned)
            {
            }

            public void OnMatchStarted(int matchId)
            {
            }
        }
    }
}
