using System;
using System.Collections;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class ProcessCancelTests
    {
        RecordingExceptionLogger _logger;
        SerialProcessor _serialProcessor;
        SerialProcessorWrapper _serialProcessorWrapper;

        [SetUp]
        public void SetUp()
        {
            _logger = new RecordingExceptionLogger();
            _serialProcessor = new SerialProcessor(new ProcessFactory(_logger));
            _serialProcessorWrapper = new SerialProcessorWrapper(_serialProcessor);
        }

        [Test]
        public void CancelQueuedProcessDoesNotExecuteBodyOrFactory()
        {
            bool blockerFinallyCalled = false;
            bool secondBodyCalled = false;

            IProcessHandler blocker = _serialProcessorWrapper.StartProcess(
                () => BlockerProcess(() => blockerFinallyCalled = true)
            );
            IProcessHandler second = _serialProcessorWrapper.StartProcess(
                () => SecondProcess(() => secondBodyCalled = true)
            );

            second.RequestCancel();

            Assert.That(second.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(secondBodyCalled, Is.False);
            Assert.That(blocker.state, Is.EqualTo(ProcessState.WaitNextMove));

            blocker.RequestCancel();
            _serialProcessor.Update();

            Assert.That(blockerFinallyCalled, Is.True);
            Assert.That(_serialProcessor.isQueueEmpty, Is.True);
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void SelfCancelDuringMoveRunsFinally()
        {
            IProcessHandler process = null;
            bool finallyCalled = false;

            process = _serialProcessorWrapper.StartProcess(
                () => SelfCancelProcess(() => process, () => finallyCalled = true)
            );

            _serialProcessor.Update();

            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(
                process.isFailed,
                Is.False,
                process.isFailed ? process.exception.ToString() : "process is not failed"
            );
            Assert.That(finallyCalled, Is.True);
            Assert.That(_serialProcessor.isQueueEmpty, Is.True);
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void CancelActiveProcessStartsNextProcessOnUpdate()
        {
            bool firstFinallyCalled = false;
            bool secondStarted = false;

            IProcessHandler first = _serialProcessorWrapper.StartProcess(
                () => BlockerProcess(() => firstFinallyCalled = true)
            );
            IProcessHandler second = _serialProcessorWrapper.StartProcess(
                () => SecondProcess(() => secondStarted = true)
            );

            Assert.That(second.state, Is.EqualTo(ProcessState.WaitNextMove));
            Assert.That(secondStarted, Is.False);

            first.RequestCancel();
            _serialProcessor.Update();

            Assert.That(firstFinallyCalled, Is.True);
            Assert.That(secondStarted, Is.True);
            Assert.That(second.state, Is.EqualTo(ProcessState.WaitNextMove));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        IEnumerator BlockerProcess(Action onFinally)
        {
            try
            {
                yield return null;
                yield return null;
            }
            finally
            {
                onFinally();
            }
        }

        IEnumerator SecondProcess(Action onStart)
        {
            onStart();
            yield return null;
        }

        IEnumerator SelfCancelProcess(Func<IProcessHandler> getHandler, Action onFinally)
        {
            yield return null;

            getHandler().RequestCancel();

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
