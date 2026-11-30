using System;
using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class ExceptionReportingTests
    {
        RecordingExceptionLogger _logger;

        [SetUp]
        public void SetUp()
        {
            _logger = new RecordingExceptionLogger();
        }

        [Test]
        public void DefaultLoggerReceivesFailure()
        {
            var expectedException = new InvalidOperationException("original");
            Process process = ProcessTestFactory.CreateProcess(
                ThrowingProcess(expectedException),
                _logger
            );

            process.Move();

            Assert.That(process.exception, Is.SameAs(expectedException));
            Assert.That(_logger.Exceptions, Has.Count.EqualTo(1));
            Assert.That(_logger.Exceptions[0], Is.SameAs(expectedException));
        }

        [Test]
        public void OnExceptionReceivesFailureInsteadOfLogger()
        {
            var expectedException = new InvalidOperationException("original");
            Exception reportedException = null;
            Process process = ProcessTestFactory.CreateProcess(
                ThrowingProcess(expectedException),
                _logger,
                exception => reportedException = exception
            );

            process.Move();

            Assert.That(reportedException, Is.SameAs(expectedException));
            Assert.That(process.exception, Is.SameAs(expectedException));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void ThrowingOnExceptionIsWrappedAndLogged()
        {
            var expectedException = new InvalidOperationException("original");
            Exception reportedException = null;
            Process process = ProcessTestFactory.CreateProcess(
                ThrowingProcess(expectedException),
                _logger,
                exception =>
                {
                    reportedException = exception;
                    throw new ApplicationException("external handler");
                }
            );

            process.Move();

            Assert.That(reportedException, Is.SameAs(expectedException));
            Assert.That(process.exception, Is.SameAs(expectedException));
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
            LogAssert.Expect(LogType.Warning, new Regex("Process aborted"));

            var aborter = new ProcessAborter();
            bool onExceptionCalled = false;
            Process process = new Process(
                _logger,
                aborter,
                new CancellationToken(),
                AbortProcess(aborter),
                _ => onExceptionCalled = true
            );

            process.Move();
            process.Move();

            Assert.That(onExceptionCalled, Is.False);
            Assert.That(_logger.Exceptions, Is.Empty);
            Assert.That(process.isFailed, Is.False);
        }

        [Test]
        public void FailureContainsFullProcessStackTrace()
        {
            Process process = ProcessTestFactory.CreateProcess(NestedThrowingProcess(), _logger);

            process.Move();
            process.Move();

            Assert.That(process.exception.Data.Contains("FullProcessStackTrace"), Is.True);
            var stackTrace = (string)process.exception.Data["FullProcessStackTrace"];
            Assert.That(stackTrace, Does.Contain("<StackTrace from exception:>"));
            Assert.That(stackTrace, Does.Contain("NestedThrowingProcess"));
        }

        IEnumerator ThrowingProcess(Exception exception)
        {
            throw exception;
            yield break;
        }

        IEnumerator AbortProcess(ProcessAborter aborter)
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
