using System;
using System.Collections;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class RequestCancelTests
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
        public void CancelFinishedFailedProcessKeepsFailure()
        {
            var expectedException = new InvalidOperationException("test exception");
            IProcessHandler handler = _serialProcessorWrapper.StartProcess(
                () => ThrowingProcess(expectedException)
            );

            handler.RequestCancel();

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.True);
            Assert.That(handler.exception, Is.SameAs(expectedException));
            Assert.That(_logger.Exceptions, Has.Count.EqualTo(1));
        }

        [Test]
        public void CancelFinishedSuccessfulProcessIsNoOp()
        {
            IProcessHandler handler = _serialProcessorWrapper.StartProcess(OnlyBreakProcess);

            handler.RequestCancel();

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.False);
        }

        [Test]
        public void CancelWaitingProcessRunsFinally()
        {
            bool finallyCalled = false;
            IProcessHandler handler = _serialProcessorWrapper.StartProcess(
                () => WaitingProcess(() => finallyCalled = true)
            );

            handler.RequestCancel();

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(finallyCalled, Is.True);
            Assert.That(handler.isFailed, Is.False);
        }

        IEnumerator OnlyBreakProcess()
        {
            yield break;
        }

        IEnumerator ThrowingProcess(Exception exception, bool throwException = true)
        {
            // The if is required to keep this method an iterator: the throw must happen
            // inside MoveNext, not when the method is called. A reachable yield break also
            // keeps the compiler from reporting unreachable code.
            if (throwException)
            {
                throw exception;
            }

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
