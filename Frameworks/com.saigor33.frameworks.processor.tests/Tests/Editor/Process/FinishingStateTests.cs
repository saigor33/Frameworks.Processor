using System;
using System.Collections;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class FinishingStateTests
    {
        [Test]
        public void FinallySeesFinishingAndReentrantCancelIsNoOp()
        {
            var logger = new RecordingExceptionLogger();
            var serialProcessor = new SerialProcessor(new ProcessFactory(logger));
            var wrapper = new SerialProcessorWrapper(serialProcessor);

            IProcessHandler handler = null;
            ProcessState stateInFinally = default;
            ProcessState reentrantCancelState = default;
            int finallyCount = 0;

            handler = wrapper.StartProcess(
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
            Assert.That(logger.Exceptions, Is.Empty);
        }

        [Test]
        public void FailureFinallySeesFinishing()
        {
            var logger = new RecordingExceptionLogger();
            var expectedException = new InvalidOperationException("boom");
            Process process = null;
            ProcessState stateInFinally = default;

            process = ProcessTestFactory.CreateProcess(
                ThrowingRootWithFinally(
                    expectedException,
                    () => stateInFinally = process.state
                ),
                logger
            );

            process.Move();
            process.Move();

            Assert.That(stateInFinally, Is.EqualTo(ProcessState.Finishing));
            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.True);
            Assert.That(process.exception, Is.SameAs(expectedException));
            Assert.That(logger.Exceptions, Has.Count.EqualTo(1));
        }

        [Test]
        public void AbortFinallySeesFinishing()
        {
            var logger = new RecordingExceptionLogger();
            var aborter = new ProcessAborter();
            Process process = null;
            ProcessState stateInFinally = default;

            process = new Process(
                logger,
                aborter,
                new CancellationToken(),
                AbortRootWithFinally(aborter, () => stateInFinally = process.state)
            );

            process.Move();
            process.Move();

            Assert.That(stateInFinally, Is.EqualTo(ProcessState.Finishing));
            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.False);
            Assert.That(logger.Exceptions, Is.Empty);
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

        IEnumerator AbortRootWithFinally(ProcessAborter aborter, Action onFinally)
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

        IEnumerator AbortInner(ProcessAborter aborter)
        {
            yield return null;
            aborter.ThrowAbortException();
        }
    }
}
