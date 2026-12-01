using System;
using System.Collections;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class FinishingStateTests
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
        public void FinallySeesFinishingAndReentrantCancelIsNoOp()
        {
            IProcessHandler handler = null;
            ProcessState stateInFinally = default;
            ProcessState reentrantCancelState = default;
            int finallyCount = 0;

            handler = _serialProcessorWrapper.StartProcess(
                () => ProcessWithFinally(() =>
                {
                    stateInFinally = handler.state;
                    handler.RequestCancel();
                    reentrantCancelState = handler.state;
                    finallyCount++;
                })
            );

            handler.RequestCancel();

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(stateInFinally, Is.EqualTo(ProcessState.Finishing));
            Assert.That(reentrantCancelState, Is.EqualTo(ProcessState.Finishing));
            Assert.That(finallyCount, Is.EqualTo(1));
            Assert.That(handler.isFailed, Is.False);
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void FailureFinallySeesFinishing()
        {
            var expectedException = new InvalidOperationException("boom");
            IProcessHandler handler = null;
            ProcessState stateInFinally = default;

            handler = _serialProcessorWrapper.StartProcess(
                () => ThrowingRootWithFinally(
                    expectedException,
                    () => stateInFinally = handler.state
                )
            );

            _serialProcessor.Update();

            Assert.That(stateInFinally, Is.EqualTo(ProcessState.Finishing));
            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.True);
            Assert.That(handler.exception, Is.SameAs(expectedException));
            Assert.That(_logger.Exceptions, Has.Count.EqualTo(1));
        }

        [Test]
        public void AbortFinallySeesFinishing()
        {
            IProcessHandler handler = null;
            ProcessState stateInFinally = default;

            handler = _serialProcessorWrapper.StartProcess(
                (aborter, _) => AbortRootWithFinally(aborter, () => stateInFinally = handler.state)
            );

            _serialProcessor.Update();

            Assert.That(stateInFinally, Is.EqualTo(ProcessState.Finishing));
            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.False);
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        IEnumerator ProcessWithFinally(Action onFinally)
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

        IEnumerator ThrowingRootWithFinally(Exception exception, Action onFinally)
        {
            try
            {
                yield return ThrowingInner(exception);
            }
            finally
            {
                onFinally();
            }
        }

        IEnumerator ThrowingInner(Exception exception)
        {
            yield return null;
            throw exception;
        }

        IEnumerator AbortRootWithFinally(IProcessAborter aborter, Action onFinally)
        {
            try
            {
                yield return AbortInner(aborter);
            }
            finally
            {
                onFinally();
            }
        }

        IEnumerator AbortInner(IProcessAborter aborter)
        {
            yield return null;
            aborter.ThrowAbortException();
        }
    }
}
