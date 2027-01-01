using System;
using DominoAllFives.Client.WPF.Services.Threading;
using NUnit.Framework;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    public class BackgroundJobTests
    {
        [Test]
        public void Execute_WorkFails_DeliversOriginalExceptionToFailureCallback()
        {
            // Arrange
            InvalidOperationException expected = new InvalidOperationException("Worker failure.");
            Exception received = null;
            BackgroundJob<object, bool> job = new BackgroundJob<object, bool>(
                Fail, null, IgnoreCompletion, CaptureFailure);

            // Act
            ((IBackgroundJob)job).Execute();
            ((IBackgroundJob)job).Complete();

            // Assert
            Assert.That((ReferenceEquals(received, expected), ReferenceEquals(job.Error, expected)),
                Is.EqualTo((true, true)));

            bool Fail(object state)
            {
                throw expected;
            }

            void CaptureFailure(Exception ex, object state)
            {
                received = ex;
            }
        }

        [Test]
        public void Execute_WorkSucceeds_DeliversResultAndState()
        {
            // Arrange
            object expectedState = new object();
            object receivedState = null;
            bool receivedResult = false;

            bool CompleteWork(object state)
            {
                return true;
            }

            BackgroundJob<object, bool> job = new BackgroundJob<object, bool>(
                CompleteWork, expectedState, CaptureResult, FailUnexpectedly);

            // Act
            ((IBackgroundJob)job).Execute();
            ((IBackgroundJob)job).Complete();

            // Assert
            Assert.That(new object[]
            {
                receivedResult, ReferenceEquals(receivedState, expectedState), job.Error
            }, Is.EqualTo(new object[]
            {
                true, true, null
            }));

            void CaptureResult(bool result, object state)
            {
                receivedResult = result;
                receivedState = state;
            }
        }

        [Test]
        public void Complete_CancelledFailure_SuppressesFailureCallback()
        {
            // Arrange
            bool callbackInvoked = false;
            BackgroundJob<object, bool> job = new BackgroundJob<object, bool>(
                Fail, null, IgnoreCompletion, CaptureFailure);
            job.Cancel();

            // Act
            ((IBackgroundJob)job).Execute();
            ((IBackgroundJob)job).Complete();

            // Assert
            Assert.That(new object[]
            {
                callbackInvoked, job.Error?.GetType()
            }, Is.EqualTo(new object[]
            {
                false, typeof(NotSupportedException)
            }));

            bool Fail(object state)
            {
                throw new NotSupportedException("Worker failure.");
            }

            void CaptureFailure(Exception ex, object state)
            {
                callbackInvoked = true;
            }
        }

        private static void IgnoreCompletion(bool result, object state)
        {
        }

        private static void FailUnexpectedly(Exception ex, object state)
        {
            throw new InvalidOperationException("Unexpected failure.", ex);
        }
    }
}
