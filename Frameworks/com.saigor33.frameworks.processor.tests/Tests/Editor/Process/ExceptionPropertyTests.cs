using System;
using System.Collections;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class ExceptionPropertyTests
    {
        RecordingExceptionLogger _logger;
        SerialProcessorWrapper _serialProcessorWrapper;

        [SetUp]
        public void SetUp()
        {
            _logger = new RecordingExceptionLogger();
            var serialProcessor = new SerialProcessor(new ProcessFactory(_logger));
            _serialProcessorWrapper = new SerialProcessorWrapper(serialProcessor);
        }

        [Test]
        public void ThrowsWhileProcessIsNotFinished()
        {
            IProcessHandler handler = _serialProcessorWrapper.StartProcess(WaitingProcess);

            Assert.Throws<Exception>(() => _ = handler.isFailed);
            Assert.Throws<Exception>(() => _ = handler.exception);
        }

        [Test]
        public void ReturnsStoredFailure()
        {
            var expectedException = new InvalidOperationException("test exception");
            IProcessHandler handler = _serialProcessorWrapper.StartProcess(
                () => ThrowingProcess(expectedException)
            );

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.True);
            Assert.That(handler.exception, Is.SameAs(expectedException));
            Assert.That(_logger.Exceptions, Has.Count.EqualTo(1));
            Assert.That(_logger.Exceptions[0], Is.SameAs(expectedException));
        }

        [Test]
        public void ThrowsWhenProcessFinishedSuccessfully()
        {
            IProcessHandler handler = _serialProcessorWrapper.StartProcess(OnlyBreakProcess);

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.False);
            Assert.Throws<Exception>(() => _ = handler.exception);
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
            if (exception != null)
            {
                throw exception;
            }

            yield break;
        }
    }
}
