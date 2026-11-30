using System;
using System.Collections;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class RequestCancelTests
    {
        [Test]
        public void CancelFinishedFailedProcessKeepsFailure()
        {
            var logger = new RecordingExceptionLogger();
            var expectedException = new InvalidOperationException("test exception");
            Process process = ProcessTestFactory.CreateProcess(
                ThrowingProcess(expectedException),
                logger
            );

            process.Move();
            ProcessState state = process.RequestCancel();

            Assert.That(state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.True);
            Assert.That(process.exception, Is.SameAs(expectedException));
            Assert.That(logger.Exceptions, Has.Count.EqualTo(1));
        }

        [Test]
        public void CancelFinishedSuccessfulProcessIsNoOp()
        {
            Process process = ProcessTestFactory.CreateProcess(OnlyBreakProcess());

            process.Move();
            ProcessState state = process.RequestCancel();

            Assert.That(state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.False);
        }

        [Test]
        public void CancelWaitingProcessRunsFinally()
        {
            bool finallyCalled = false;
            Process process = ProcessTestFactory.CreateProcess(
                WaitingProcess(() => finallyCalled = true)
            );

            process.Move();
            ProcessState state = process.RequestCancel();

            Assert.That(state, Is.EqualTo(ProcessState.Finished));
            Assert.That(finallyCalled, Is.True);
            Assert.That(process.isFailed, Is.False);
        }

        IEnumerator OnlyBreakProcess()
        {
            yield break;
        }

        IEnumerator ThrowingProcess(Exception exception)
        {
            throw exception;
            yield break;
        }

        IEnumerator WaitingProcess(Action onFinally)
        {
            try
            {
                yield return null;
            }
            finally
            {
                onFinally();
            }
        }
    }
}
