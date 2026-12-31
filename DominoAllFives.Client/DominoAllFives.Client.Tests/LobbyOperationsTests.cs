using System;
using System.Threading;
using DominoAllFives.Client.WPF.Services.Wcf;
using LobbyService;
using NUnit.Framework;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    public sealed class LobbyOperationsTests
    {
        private static readonly TimeSpan waitTimeout = TimeSpan.FromSeconds(5);

        [Test]
        public void Enter_RecursiveOperation_RejectsReentry()
        {
            // Arrange
            LobbyOperations operations = new LobbyOperations();
            using (operations.Enter())
            {
                // Act
                void EnterAgain()
                {
                    operations.Enter().Dispose();
                }

                // Assert
                Assert.Throws<InvalidOperationException>(EnterAgain);
            }
        }

        [Test]
        public void Enter_PreviousOperationFailed_ReleasesProxy()
        {
            // Arrange
            LobbyOperations operations = new LobbyOperations();

            // Act
            void Retry()
            {
                try
                {
                    using (operations.Enter())
                    {
                        throw new TimeoutException();
                    }
                }
                catch (TimeoutException)
                {
                    operations.Enter().Dispose();
                }
            }

            // Assert
            Assert.DoesNotThrow(Retry);
        }

        [Test]
        public void Enter_ConcurrentOperations_RunOneAtATime()
        {
            // Arrange
            LobbyOperations operations = new LobbyOperations();
            using (ManualResetEventSlim started = new ManualResetEventSlim())
            {
                int active = 1;
                int previous = -1;
                void EnterOnWorker()
                {
                    started.Set();
                    using (operations.Enter())
                    {
                        previous = Volatile.Read(ref active);
                    }
                }

                Thread worker = new Thread(EnterOnWorker) { IsBackground = true };

                // Act
                bool waiting;
                using (operations.Enter())
                {
                    worker.Start();
                    waiting = started.Wait(waitTimeout) && SpinWait.SpinUntil(
                        IsWaiting, waitTimeout);
                    Volatile.Write(ref active, 0);
                }

                bool IsWaiting()
                {
                    return (worker.ThreadState & ThreadState.WaitSleepJoin) != 0;
                }

                bool finished = worker.Join(waitTimeout);

                // Assert
                Assert.That((waiting, finished, previous), Is.EqualTo((true, true, 0)));
            }
        }

        [Test]
        public void LobbyProxy_Invitations_ExposesOnlyPlayerBasedDelivery()
        {
            // Arrange
            string operation = nameof(DominoAllFivesService.IInvitationService.SendLobbyInvitation);

            // Act
            bool removed = typeof(ILobbyService).GetMethod(operation) == null
                && typeof(LobbyServiceClient).GetMethod(operation) == null;

            // Assert
            Assert.That(removed, Is.True);
        }
    }
}
