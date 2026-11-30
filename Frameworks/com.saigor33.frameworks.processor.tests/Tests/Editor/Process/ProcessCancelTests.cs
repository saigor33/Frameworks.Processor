using System;
using System.Collections;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class ProcessCancelTests
    {
        RecordingExceptionLogger _logger;
        ProcessFactory _processFactory;
        SerialProcessor _serialProcessor;

        [SetUp]
        public void SetUp()
        {
            _logger = new RecordingExceptionLogger();
            _processFactory = new ProcessFactory(_logger);
            _serialProcessor = new SerialProcessor(_processFactory);
        }

        [Test]
        public void CancelQueuedProcessDoesNotExecuteBodyOrFactory()
        {
            bool blockerFinallyCalled = false;
            bool secondBodyCalled = false;

            Process blocker = _serialProcessor.StartProcess(
                (_, _) => BlockerProcess(() => blockerFinallyCalled = true)
            );
            Process second = _serialProcessor.StartProcess(
                (_, _) => SecondProcess(() => secondBodyCalled = true)
            );

            ProcessState state = second.RequestCancel();

            Assert.That(state, Is.EqualTo(ProcessState.Finished));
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
            Process process = null;
            bool finallyCalled = false;

            process = _serialProcessor.StartProcess((_, _) =>
                SelfCancelProcess(() => process, () => finallyCalled = true)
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

            Process first = _serialProcessor.StartProcess(
                (_, _) => BlockerProcess(() => firstFinallyCalled = true)
            );
            Process second = _serialProcessor.StartProcess(
                (_, _) => SecondProcess(() => secondStarted = true)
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

        IEnumerator SelfCancelProcess(Func<Process> getProcess, Action onFinally)
        {
            yield return null;

            getProcess().RequestCancel();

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
