using System;
using System.ServiceModel;
using System.Threading;
using DominoAllFives.Contracts.Services;
using NUnit.Framework;
using Proxy = global::DominoAllFivesService;

namespace DominoAllFives.Server.AdditionalTest
{
    [TestFixture]
    public sealed class SocialServiceWcfTests
    {
        [Test]
        public void SocialOperations_GuestSession_ReturnsRegisteredAccountRequiredThroughProxy()
        {
            DominoService service = new DominoService();
            string guestKey = service.LoginAsGuest().SessionKey;
            using (SocialCallbackProbe probe = new SocialCallbackProbe())
            using (SocialWcfHost host = new SocialWcfHost())
            {
                Proxy.SocialServiceClientBase client = host.CreateClient(probe);
                try
                {
                    Action[] operations =
                    {
                        () => client.OpenSocialSession(guestKey),
                        () => client.GetSocialSnapshot(guestKey),
                        () => client.SearchPlayers(guestKey, "alex"),
                        () => client.GetPublicProfile(guestKey, 1),
                        () => client.SendFriendRequest(guestKey, 1),
                        () => client.AcceptFriendRequest(guestKey, 1),
                        () => client.RejectFriendRequest(guestKey, 1),
                        () => client.CancelFriendRequest(guestKey, 1),
                        () => client.RemoveFriend(guestKey, 1)
                    };
                    Proxy.AccessIssue?[] results = new Proxy.AccessIssue?[operations.Length];
                    for (int index = 0; index < operations.Length; index++)
                    {
                        results[index] = GetAccessIssue(operations[index]);
                    }

                    Assert.That(results, Is.All.EqualTo(Proxy.AccessIssue.RegisteredAccountRequired));
                }
                finally
                {
                    client.Abort();
                    service.Logout(guestKey);
                }
            }
        }

        private static Proxy.AccessIssue? GetAccessIssue(Action operation)
        {
            try
            {
                operation();
                return null;
            }
            catch (FaultException<Proxy.AccessIssue> exception)
            {
                return exception.Detail;
            }
        }
    }

    internal sealed class SocialWcfHost : IDisposable
    {
        private readonly ServiceHost _host;
        private readonly EndpointAddress _address;

        public SocialWcfHost()
        {
            Uri address = new Uri("net.pipe://localhost/social-test/" + Guid.NewGuid().ToString("N"));
            _address = new EndpointAddress(address);
            _host = new ServiceHost(typeof(DominoService), address);
            _host.AddServiceEndpoint(typeof(ISocialService), CreateBinding(), string.Empty);
            _host.Open();
        }

        public Proxy.SocialServiceClientBase CreateClient(SocialCallbackProbe probe)
        {
            return new Proxy.SocialServiceClientBase(new InstanceContext(probe), CreateBinding(), _address);
        }

        public void Dispose()
        {
            _host.Abort();
        }

        private static NetNamedPipeBinding CreateBinding()
        {
            return new NetNamedPipeBinding(NetNamedPipeSecurityMode.None)
            {
                OpenTimeout = TimeSpan.FromSeconds(5),
                CloseTimeout = TimeSpan.FromSeconds(5),
                SendTimeout = TimeSpan.FromSeconds(5),
                MaxReceivedMessageSize = 16 * 1024 * 1024,
                MaxBufferSize = 16 * 1024 * 1024
            };
        }
    }

    [CallbackBehavior(UseSynchronizationContext = false)]
    internal sealed class SocialCallbackProbe : Proxy.ISocialServiceCallback, IDisposable
    {
        private readonly SemaphoreSlim _changes = new SemaphoreSlim(0);
        private readonly bool _abortOnChange;

        public SocialCallbackProbe(bool abortOnChange = false)
        {
            _abortOnChange = abortOnChange;
        }

        public void OnSocialChanged()
        {
            try
            {
                if (_abortOnChange)
                {
                    OperationContext.Current.Channel.Abort();
                }
            }
            finally
            {
                _changes.Release();
            }
        }

        public bool WaitForChange()
        {
            return WaitForChange(TimeSpan.FromSeconds(5));
        }

        public bool WaitForChange(TimeSpan timeout)
        {
            return _changes.Wait(timeout);
        }

        public void Dispose()
        {
            _changes.Dispose();
        }
    }
}
