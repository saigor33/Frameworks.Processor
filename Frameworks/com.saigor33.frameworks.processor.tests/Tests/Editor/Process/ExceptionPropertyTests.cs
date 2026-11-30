using System;
using System.Collections;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class ExceptionPropertyTests
    {
        [Test]
        public void ThrowsWhileProcessIsNotFinished()
        {
            Process process = ProcessTestFactory.CreateProcess(WaitingProcess());

            Assert.Throws<Exception>(() => _ = process.isFailed);
            Assert.Throws<Exception>(() => _ = process.exception);
        }

        [Test]
        public void ReturnsStoredFailure()
        {
            var logger = new RecordingExceptionLogger();
            var expectedException = new InvalidOperationException("test exception");
            Process process = ProcessTestFactory.CreateProcess(
                ThrowingProcess(expectedException),
                logger
            );

            process.Move();

            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.True);
            Assert.That(process.exception, Is.SameAs(expectedException));
            Assert.That(logger.Exceptions, Has.Count.EqualTo(1));
            Assert.That(logger.Exceptions[0], Is.SameAs(expectedException));
        }

        [Test]
        public void ThrowsWhenProcessFinishedSuccessfully()
        {
            Process process = ProcessTestFactory.CreateProcess(OnlyBreakProcess());

            process.Move();

            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.False);
            Assert.Throws<Exception>(() => _ = process.exception);
        }

        IEnumerator WaitingProcess()
        {
            yield return null;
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
    }
}
