using System;
using System.ServiceModel;
using DominoAllFives.Client.WPF.Services.Wcf;
using NUnit.Framework;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    public sealed class WcfInvokerTests
    {
        [TestCase(CommunicationState.Opened, 1, 0)]
        [TestCase(CommunicationState.Faulted, 0, 1)]
        [TestCase(CommunicationState.Closed, 0, 0)]
        public void Invoke_CompletedOperation_ReleasesOnce(
            CommunicationState state, int closes, int aborts)
        {
            // Arrange
            TestChannel channel = new TestChannel { State = state };

            // Act
            int result = WcfInvoker.Invoke<TestChannel, int>(channel.Create, channel.Read);

            // Assert
            Assert.That((result, channel.Calls, channel.Closes, channel.Aborts),
                Is.EqualTo((42, 1, closes, aborts)));
        }

        [TestCase(typeof(CommunicationException))]
        [TestCase(typeof(TimeoutException))]
        public void Invoke_CloseFails_PreservesResult(Type failure)
        {
            // Arrange
            TestChannel channel = new TestChannel
            {
                CloseError = (Exception)Activator.CreateInstance(failure)
            };

            // Act
            int result = WcfInvoker.Invoke<TestChannel, int>(channel.Create, channel.Read);

            // Assert
            Assert.That((result, channel.Calls, channel.Closes, channel.Aborts),
                Is.EqualTo((42, 1, 1, 1)));
        }

        [TestCase(typeof(CommunicationException))]
        [TestCase(typeof(TimeoutException))]
        [TestCase(typeof(InvalidOperationException))]
        public void Invoke_OperationAndAbortFail_PreservesOriginalFault(Type failure)
        {
            // Arrange
            FaultException original = new FaultException("Test fault");
            TestChannel channel = new TestChannel
            {
                OperationError = original,
                AbortError = (Exception)Activator.CreateInstance(failure)
            };

            // Act
            void Invoke()
            {
                WcfInvoker.Invoke<TestChannel>(channel.Create, channel.Execute);
            }

            // Assert
            Assert.That(Invoke, Throws.Exception.SameAs(original));
        }

        [Test]
        public void Invoke_OperationFails_AbortsWithoutClosingOrRetrying()
        {
            // Arrange
            TestChannel channel = new TestChannel { OperationError = new TimeoutException() };

            // Act
            void Invoke()
            {
                WcfInvoker.Invoke<TestChannel, int>(channel.Create, channel.Read);
            }

            // Assert
            Assert.That(Invoke, Throws.TypeOf<TimeoutException>().And.Matches<Exception>(
                channel.WasAbortedOnce));
        }

        [Test]
        public void Invoke_VoidOperation_ClosesOnce()
        {
            // Arrange
            TestChannel channel = new TestChannel();

            // Act
            WcfInvoker.Invoke<TestChannel>(channel.Create, channel.Execute);

            // Assert
            Assert.That((channel.Calls, channel.Closes, channel.Aborts), Is.EqualTo((1, 1, 0)));
        }

        [Test]
        public void DuplexChannel_FaultThenClose_ReportsDisconnectOnce()
        {
            // Arrange
            TestChannel proxy = new TestChannel();
            DuplexChannel<TestChannel> channel = new DuplexChannel<TestChannel>(
                proxy, proxy.CountDisconnect);
            channel.Open(proxy.Execute);

            // Act
            proxy.Fail();
            proxy.Close();
            channel.Release();

            // Assert
            Assert.That((proxy.Disconnects, channel.IsActive), Is.EqualTo((1, false)));
        }

        [Test]
        public void DuplexChannel_RepeatedRelease_IgnoresLateNotifications()
        {
            // Arrange
            TestChannel proxy = new TestChannel();
            DuplexChannel<TestChannel> channel = new DuplexChannel<TestChannel>(
                proxy, proxy.CountDisconnect);
            channel.Open(proxy.Execute);
            EventHandler lateFault = proxy.CaptureFault();

            // Act
            channel.Release();
            channel.Release();
            lateFault(proxy, EventArgs.Empty);

            // Assert
            Assert.That((proxy.Disconnects, proxy.Closes, proxy.Aborts), Is.EqualTo((0, 1, 0)));
        }

        [Test]
        public void DuplexChannel_UnexpectedOpenFailure_AbortsOnceAndPreservesError()
        {
            // Arrange
            TestChannel proxy = new TestChannel
            {
                OperationError = new InvalidOperationException()
            };
            DuplexChannel<TestChannel> channel = new DuplexChannel<TestChannel>(
                proxy, proxy.CountDisconnect);

            // Act
            void Open()
            {
                try
                {
                    channel.Open(proxy.Execute);
                }
                finally
                {
                    channel.Release();
                }
            }

            // Assert
            Assert.That(Open, Throws.Exception.Matches<Exception>(proxy.WasAbortedOnce));
        }

        private sealed class TestChannel : ICommunicationObject
        {
            public CommunicationState State { get; set; } = CommunicationState.Opened;
            public Exception OperationError { get; set; }
            public Exception CloseError { get; set; }
            public Exception AbortError { get; set; }
            public int Calls { get; private set; }
            public int Closes { get; private set; }
            public int Aborts { get; private set; }

            public event EventHandler Closed;
            public event EventHandler Faulted;
            public event EventHandler Closing;
            public event EventHandler Opening;
            public event EventHandler Opened;

            public int Disconnects { get; private set; }

            public void CountDisconnect()
            {
                Disconnects++;
            }

            public EventHandler CaptureFault()
            {
                return Faulted;
            }

            public TestChannel Create()
            {
                return this;
            }

            public int Read(TestChannel proxy)
            {
                Execute(proxy);
                return 42;
            }

            public void Execute(TestChannel proxy)
            {
                proxy.Calls++;
                if (OperationError != null)
                {
                    throw OperationError;
                }
            }

            public bool WasAbortedOnce(Exception error)
            {
                return error == OperationError && Calls == 1 && Aborts == 1 && Closes == 0;
            }

            public void Abort()
            {
                Aborts++;
                if (AbortError != null)
                {
                    throw AbortError;
                }

                State = CommunicationState.Closed;
                Closed?.Invoke(this, EventArgs.Empty);
            }

            public void Close()
            {
                Closes++;
                Closing?.Invoke(this, EventArgs.Empty);
                if (CloseError != null)
                {
                    throw CloseError;
                }

                State = CommunicationState.Closed;
                Closed?.Invoke(this, EventArgs.Empty);
            }

            public void Open()
            {
                Opening?.Invoke(this, EventArgs.Empty);
                State = CommunicationState.Opened;
                Opened?.Invoke(this, EventArgs.Empty);
            }

            public void Fail()
            {
                State = CommunicationState.Faulted;
                Faulted?.Invoke(new object(), EventArgs.Empty);
            }

            public void Open(TimeSpan timeout)
            {
                Open();
            }

            public void Close(TimeSpan timeout)
            {
                Close();
            }

            public IAsyncResult BeginOpen(AsyncCallback callback, object state)
            {
                throw new NotSupportedException();
            }

            public IAsyncResult BeginClose(AsyncCallback callback, object state)
            {
                throw new NotSupportedException();
            }

            public IAsyncResult BeginOpen(TimeSpan timeout, AsyncCallback callback, object state)
            {
                throw new NotSupportedException();
            }

            public IAsyncResult BeginClose(TimeSpan timeout, AsyncCallback callback, object state)
            {
                throw new NotSupportedException();
            }

            public void EndOpen(IAsyncResult result)
            {
                throw new NotSupportedException();
            }

            public void EndClose(IAsyncResult result)
            {
                throw new NotSupportedException();
            }
        }
    }
}
