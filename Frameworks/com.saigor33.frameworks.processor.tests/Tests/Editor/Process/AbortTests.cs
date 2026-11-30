using System;
using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class AbortTests
    {
        [Test]
        public void CleanAbortRunsFinallyAndIsNotFailure()
        {
            LogAssert.Expect(LogType.Warning, new Regex("Process aborted"));

            var logger = new RecordingExceptionLogger();
            var aborter = new ProcessAborter();
            bool finallyCalled = false;
            Process process = new Process(
                logger,
                aborter,
                new CancellationToken(),
                AbortProcess(aborter, () => finallyCalled = true)
            );

            process.Move();
            process.Move();

            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.False);
            Assert.That(finallyCalled, Is.True);
            Assert.That(logger.Exceptions, Is.Empty);
            Assert.Throws<Exception>(() => _ = process.exception);
        }

        [Test]
        public void NestedAbortRunsOuterFinallyAndIsNotFailure()
        {
            LogAssert.Expect(LogType.Warning, new Regex("Process aborted"));

            var logger = new RecordingExceptionLogger();
            var aborter = new ProcessAborter();
            bool outerFinallyCalled = false;
            Process process = new Process(
                logger,
                aborter,
                new CancellationToken(),
                AbortRoot(aborter, () => outerFinallyCalled = true)
            );

            process.Move();
            process.Move();

            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.False);
            Assert.That(outerFinallyCalled, Is.True);
            Assert.That(logger.Exceptions, Is.Empty);
        }

        [Test]
        public void AbortReportsExceptionFromFinally()
        {
            LogAssert.Expect(LogType.Warning, new Regex("Process aborted"));

            var logger = new RecordingExceptionLogger();
            var aborter = new ProcessAborter();
            Process process = new Process(
                logger,
                aborter,
                new CancellationToken(),
                AbortWithThrowingOuterFinally(aborter)
            );

            process.Move();
            process.Move();

            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.True);
            Assert.That(process.exception, Is.TypeOf<DisposeEnumeratorsException>());
            Assert.That(logger.Exceptions, Has.Count.EqualTo(1));
            Assert.That(logger.Exceptions[0], Is.SameAs(process.exception));
        }

        IEnumerator AbortProcess(ProcessAborter aborter, Action onFinally)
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

        IEnumerator AbortRoot(ProcessAborter aborter, Action onFinally)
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

        IEnumerator AbortWithThrowingOuterFinally(ProcessAborter aborter)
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

        IEnumerator AbortInner(ProcessAborter aborter)
        {
            yield return null;
            aborter.ThrowAbortException();
        }
    }
}
