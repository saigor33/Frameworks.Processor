using System;
using System.Collections;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class ExceptionReportingTests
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
        public void DefaultLoggerReceivesFailure()
        {
            var expectedException = new InvalidOperationException("original");
            IProcessHandler handler = Start(() => ThrowingProcess(expectedException));

            Assert.That(handler.exception, Is.SameAs(expectedException));
            Assert.That(_logger.Exceptions, Has.Count.EqualTo(1));
            Assert.That(_logger.Exceptions[0], Is.SameAs(expectedException));
        }

        [Test]
        public void OnExceptionReceivesFailureInsteadOfLogger()
        {
            var expectedException = new InvalidOperationException("original");
            Exception reportedException = null;
            IProcessHandler handler = Start(
                () => ThrowingProcess(expectedException),
                exception => reportedException = exception
            );

            Assert.That(reportedException, Is.SameAs(expectedException));
            Assert.That(handler.exception, Is.SameAs(expectedException));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void ThrowingOnExceptionIsWrappedAndLogged()
        {
            var expectedException = new InvalidOperationException("original");
            Exception reportedException = null;
            IProcessHandler handler = Start(
                () => ThrowingProcess(expectedException),
                exception =>
                {
                    reportedException = exception;
                    throw new ApplicationException("external handler");
                }
            );

            Assert.That(reportedException, Is.SameAs(expectedException));
            Assert.That(handler.exception, Is.SameAs(expectedException));
            Assert.That(_logger.Exceptions, Has.Count.EqualTo(1));
            Assert.That(_logger.Exceptions[0], Is.TypeOf<ExternalErrorHandlingException>());

            var externalException = (ExternalErrorHandlingException)_logger.Exceptions[0];
            Assert.That(externalException.InnerException, Is.TypeOf<AggregateException>());

            var aggregateException = (AggregateException)externalException.InnerException;
            Assert.That(aggregateException.InnerExceptions, Has.Count.EqualTo(2));
            Assert.That(aggregateException.InnerExceptions[0], Is.SameAs(expectedException));
            Assert.That(aggregateException.InnerExceptions[1], Is.TypeOf<ApplicationException>());
        }

        [Test]
        public void CleanAbortDoesNotCallOnException()
        {
            bool onExceptionCalled = false;
            IProcessHandler handler = Start(
                (aborter, _) => AbortProcess(aborter),
                _ => onExceptionCalled = true
            );

            _serialProcessor.Update();

            Assert.That(onExceptionCalled, Is.False);
            Assert.That(_logger.Exceptions, Is.Empty);
            Assert.That(handler.isFailed, Is.False);
        }

        [Test]
        public void FailureContainsFullProcessStackTrace()
        {
            IProcessHandler handler = Start(NestedThrowingProcess);

            _serialProcessor.Update();

            Assert.That(handler.exception.Data.Contains("FullProcessStackTrace"), Is.True);
            var stackTrace = (string)handler.exception.Data["FullProcessStackTrace"];
            Assert.That(stackTrace, Does.Contain("<StackTrace from exception:>"));
            Assert.That(stackTrace, Does.Contain("NestedThrowingProcess"));
        }

        IProcessHandler Start(
            Func<IEnumerator> enumeratorFunc,
            Action<Exception> onException = null)
        {
            return _serialProcessorWrapper.StartProcess(enumeratorFunc, onException);
        }

        IProcessHandler Start(
            Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc,
            Action<Exception> onException = null)
        {
            return _serialProcessorWrapper.StartProcess(enumeratorFunc, onException);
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

        IEnumerator AbortProcess(IProcessAborter aborter)
        {
            yield return null;
            aborter.ThrowAbortException();
        }

        IEnumerator NestedThrowingProcess()
        {
            yield return InnerThrowingProcess();
        }

        IEnumerator InnerThrowingProcess()
        {
            yield return null;
            throw new InvalidOperationException("nested");
        }
    }
}
