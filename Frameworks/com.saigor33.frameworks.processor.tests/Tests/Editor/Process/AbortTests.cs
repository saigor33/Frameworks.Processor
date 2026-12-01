using System;
using System.Collections;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class AbortTests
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
        public void CleanAbortRunsFinallyAndIsNotFailure()
        {
            bool finallyCalled = false;
            IProcessHandler handler = _serialProcessorWrapper.StartProcess(
                (aborter, _) => AbortProcess(aborter, () => finallyCalled = true)
            );

            _serialProcessor.Update();

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.False);
            Assert.That(finallyCalled, Is.True);
            Assert.That(_logger.Exceptions, Is.Empty);
            Assert.Throws<Exception>(() => _ = handler.exception);
        }

        [Test]
        public void NestedAbortRunsOuterFinallyAndIsNotFailure()
        {
            bool outerFinallyCalled = false;
            IProcessHandler handler = _serialProcessorWrapper.StartProcess(
                (aborter, _) => AbortRoot(aborter, () => outerFinallyCalled = true)
            );

            _serialProcessor.Update();

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.False);
            Assert.That(outerFinallyCalled, Is.True);
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void AbortReportsExceptionFromFinally()
        {
            IProcessHandler handler = _serialProcessorWrapper.StartProcess(
                (aborter, _) => AbortWithThrowingOuterFinally(aborter)
            );

            _serialProcessor.Update();

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.True);
            Assert.That(handler.exception, Is.TypeOf<DisposeEnumeratorsException>());
            Assert.That(_logger.Exceptions, Has.Count.EqualTo(1));
            Assert.That(_logger.Exceptions[0], Is.SameAs(handler.exception));
        }

        IEnumerator AbortProcess(IProcessAborter aborter, Action onFinally)
        {
            try
            {
                yield return null;
                aborter.ThrowAbortException();
            }
            finally
            {
                onFinally();
            }
        }

        IEnumerator AbortRoot(IProcessAborter aborter, Action onFinally)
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

        IEnumerator AbortWithThrowingOuterFinally(IProcessAborter aborter)
        {
            try
            {
                yield return AbortInner(aborter);
            }
            finally
            {
                throw new ApplicationException("outer finally");
            }
        }

        IEnumerator AbortInner(IProcessAborter aborter)
        {
            yield return null;
            aborter.ThrowAbortException();
        }
    }
}
