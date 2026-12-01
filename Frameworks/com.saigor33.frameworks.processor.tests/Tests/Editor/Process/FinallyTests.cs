using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class FinallyTests
    {
        [Test]
        public void FinallyRunsOnNormalCompletion()
        {
            var logger = new RecordingExceptionLogger();
            bool finallyCalled = false;
            Process process = ProcessTestFactory.CreateProcess(
                ProcessWithFinally(() => finallyCalled = true),
                logger
            );

            process.Move();
            Assert.That(finallyCalled, Is.False);
            Assert.That(process.state, Is.EqualTo(ProcessState.WaitNextMove));

            process.Move();

            Assert.That(finallyCalled, Is.True);
            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.False);
            Assert.That(logger.Exceptions, Is.Empty);
        }

        [Test]
        public void OuterFinallyRunsWhenInnerThrows()
        {
            var logger = new RecordingExceptionLogger();
            var order = new List<string>();
            Process process = ProcessTestFactory.CreateProcess(
                RootWithThrowingInner(order),
                logger
            );

            process.Move();
            process.Move();

            Assert.That(order, Is.EqualTo(new[] { "inner:finally", "root:finally" }));
            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.True);
            Assert.That(process.exception, Is.TypeOf<InvalidOperationException>());
            Assert.That(logger.Exceptions, Has.Count.EqualTo(1));
        }

        [Test]
        public void DisposeOrderIsInnerToOuterOnCancel()
        {
            var logger = new RecordingExceptionLogger();
            var order = new List<string>();
            var serialProcessor = new SerialProcessor(new ProcessFactory(logger));
            var wrapper = new SerialProcessorWrapper(serialProcessor);

            IProcessHandler handler = wrapper.StartProcess(() => RootWithFinallyChain(order));
            handler.RequestCancel();

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(order, Is.EqualTo(new[] { "3:finally", "2:finally", "1:finally" }));
            Assert.That(handler.isFailed, Is.False);
            Assert.That(logger.Exceptions, Is.Empty);
        }

        [Test]
        public void OriginalExceptionAndFinallyExceptionAreAggregated()
        {
            var logger = new RecordingExceptionLogger();
            var expectedException = new InvalidOperationException("original");
            Process process = ProcessTestFactory.CreateProcess(
                RootWithThrowingFinally(expectedException),
                logger
            );

            process.Move();

            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.True);
            Assert.That(process.exception, Is.TypeOf<AggregateException>());

            var aggregateException = (AggregateException)process.exception;
            Assert.That(aggregateException.InnerExceptions, Has.Count.EqualTo(2));
            Assert.That(aggregateException.InnerExceptions[0], Is.SameAs(expectedException));
            Assert.That(
                aggregateException.InnerExceptions[1],
                Is.TypeOf<DisposeEnumeratorsException>()
            );
            Assert.That(
                aggregateException.InnerExceptions[1].InnerException,
                Is.TypeOf<ApplicationException>()
            );
            Assert.That(logger.Exceptions, Has.Count.EqualTo(1));
            Assert.That(logger.Exceptions[0], Is.SameAs(process.exception));
        }

        [Test]
        public void MultipleFinallyExceptionsAreAggregated()
        {
            var logger = new RecordingExceptionLogger();
            var expectedException = new InvalidOperationException("original");
            Process process = ProcessTestFactory.CreateProcess(
                RootWithMultipleThrowingFinally(expectedException),
                logger
            );

            process.Move();

            var aggregateException = (AggregateException)process.exception;
            Assert.That(aggregateException.InnerExceptions, Has.Count.EqualTo(2));
            Assert.That(aggregateException.InnerExceptions[0], Is.SameAs(expectedException));

            var disposeException = (DisposeEnumeratorsException)aggregateException.InnerExceptions[1];
            var disposeAggregate = (AggregateException)disposeException.InnerException;
            Assert.That(disposeAggregate.InnerExceptions, Has.Count.EqualTo(2));
            Assert.That(disposeAggregate.InnerExceptions[0].Message, Is.EqualTo("mid finally"));
            Assert.That(disposeAggregate.InnerExceptions[1].Message, Is.EqualTo("root finally"));
        }

        [Test]
        public void CatchInsideProcessPreventsFailure()
        {
            var logger = new RecordingExceptionLogger();
            bool caught = false;
            Process process = ProcessTestFactory.CreateProcess(
                ProcessWithCatch(() => caught = true),
                logger
            );

            process.Move();
            Assert.That(caught, Is.True);
            Assert.That(process.state, Is.EqualTo(ProcessState.WaitNextMove));

            process.Move();
            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.False);
            Assert.That(logger.Exceptions, Is.Empty);
        }

        [Test]
        public void ExceptionFromFinallyOnNormalCompletionIsFailure()
        {
            var logger = new RecordingExceptionLogger();
            Process process = ProcessTestFactory.CreateProcess(
                ProcessWithThrowingFinally(),
                logger
            );

            process.Move();
            process.Move();

            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.True);
            Assert.That(process.exception, Is.TypeOf<ApplicationException>());
            Assert.That(process.exception.Message, Is.EqualTo("finally"));
            Assert.That(logger.Exceptions, Has.Count.EqualTo(1));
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

        IEnumerator ProcessWithThrowingFinally()
        {
            try
            {
                yield return null;
            }
            finally
            {
                throw new ApplicationException("finally");
            }
        }

        IEnumerator RootWithThrowingInner(List<string> order)
        {
            try
            {
                yield return ThrowingInner(order);
            }
            finally
            {
                order.Add("root:finally");
            }
        }

        IEnumerator ThrowingInner(List<string> order)
        {
            try
            {
                yield return null;
                throw new InvalidOperationException("inner");
            }
            finally
            {
                order.Add("inner:finally");
            }
        }

        IEnumerator RootWithFinallyChain(List<string> order)
        {
            try
            {
                yield return Level2(order);
            }
            finally
            {
                order.Add("1:finally");
            }
        }

        IEnumerator Level2(List<string> order)
        {
            try
            {
                yield return Level3(order);
            }
            finally
            {
                order.Add("2:finally");
            }
        }

        IEnumerator Level3(List<string> order)
        {
            try
            {
                yield return null;
            }
            finally
            {
                order.Add("3:finally");
            }
        }

        IEnumerator RootWithThrowingFinally(Exception exception)
        {
            try
            {
                yield return ThrowingInner(exception);
            }
            finally
            {
                throw new ApplicationException("root finally");
            }
        }

        IEnumerator ThrowingInner(Exception exception)
        {
            throw exception;
            yield break;
        }

        IEnumerator RootWithMultipleThrowingFinally(Exception exception)
        {
            try
            {
                yield return MiddleWithThrowingFinally(exception);
            }
            finally
            {
                throw new ApplicationException("root finally");
            }
        }

        IEnumerator MiddleWithThrowingFinally(Exception exception)
        {
            try
            {
                yield return ThrowingInner(exception);
            }
            finally
            {
                throw new ApplicationException("mid finally");
            }
        }

        IEnumerator ProcessWithCatch(Action onCatch)
        {
            bool caught = false;

            try
            {
                throw new InvalidOperationException("caught");
            }
            catch (InvalidOperationException)
            {
                onCatch();
                caught = true;
            }

            if (caught)
            {
                yield return null;
            }
        }
    }
}
