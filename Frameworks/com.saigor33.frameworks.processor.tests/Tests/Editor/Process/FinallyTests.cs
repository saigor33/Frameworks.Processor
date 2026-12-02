using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class FinallyTests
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
        public void FinallyRunsOnNormalCompletion()
        {
            bool finallyCalled = false;
            IProcessHandler handler = Start(() => ProcessWithFinally(() => finallyCalled = true));

            Assert.That(finallyCalled, Is.False);
            Assert.That(handler.state, Is.EqualTo(ProcessState.WaitNextMove));

            Tick();

            Assert.That(finallyCalled, Is.True);
            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.False);
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void OuterFinallyRunsWhenInnerThrows()
        {
            var order = new List<string>();
            IProcessHandler handler = Start(() => RootWithThrowingInner(order));

            Tick();

            Assert.That(order, Is.EqualTo(new[] { "inner:finally", "root:finally" }));
            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.True);
            Assert.That(handler.exception, Is.TypeOf<InvalidOperationException>());
            Assert.That(_logger.Exceptions, Has.Count.EqualTo(1));
        }

        [Test]
        public void DisposeOrderIsInnerToOuterOnCancel()
        {
            var order = new List<string>();
            IProcessHandler handler = Start(() => RootWithFinallyChain(order));

            handler.RequestCancel();

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(order, Is.EqualTo(new[] { "3:finally", "2:finally", "1:finally" }));
            Assert.That(handler.isFailed, Is.False);
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void OriginalExceptionAndFinallyExceptionAreAggregated()
        {
            var expectedException = new InvalidOperationException("original");
            IProcessHandler handler = Start(() => RootWithThrowingFinally(expectedException));

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.True);
            Assert.That(handler.exception, Is.TypeOf<AggregateException>());

            var aggregateException = (AggregateException)handler.exception;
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
            Assert.That(_logger.Exceptions, Has.Count.EqualTo(1));
            Assert.That(_logger.Exceptions[0], Is.SameAs(handler.exception));
        }

        [Test]
        public void MultipleFinallyExceptionsAreAggregated()
        {
            var expectedException = new InvalidOperationException("original");
            IProcessHandler handler = Start(() => RootWithMultipleThrowingFinally(expectedException));

            var aggregateException = (AggregateException)handler.exception;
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
            bool caught = false;
            IProcessHandler handler = Start(() => ProcessWithCatch(() => caught = true));

            Assert.That(caught, Is.True);
            Assert.That(handler.state, Is.EqualTo(ProcessState.WaitNextMove));

            Tick();

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.False);
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void ExceptionFromFinallyOnNormalCompletionIsFailure()
        {
            IProcessHandler handler = Start(ProcessWithThrowingFinally);

            Tick();

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.True);
            Assert.That(handler.exception, Is.TypeOf<ApplicationException>());
            Assert.That(handler.exception.Message, Is.EqualTo("finally"));
            Assert.That(_logger.Exceptions, Has.Count.EqualTo(1));
        }

        IProcessHandler Start(Func<IEnumerator> enumeratorFunc)
        {
            return _serialProcessorWrapper.StartProcess(enumeratorFunc);
        }

        void Tick()
        {
            _serialProcessor.Update();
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

        IEnumerator ThrowingInner(Exception exception, bool throwException = true)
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
