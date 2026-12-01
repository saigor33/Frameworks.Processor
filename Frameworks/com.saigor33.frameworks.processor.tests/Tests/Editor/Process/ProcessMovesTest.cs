using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class ProcessMovesTest
    {
        int _testValue;
        List<string> _trace;
        RecordingExceptionLogger _logger;
        SerialProcessor _serialProcessor;
        SerialProcessorWrapper _serialProcessorWrapper;

        [SetUp]
        public void SetUp()
        {
            _testValue = 0;
            _trace = new List<string>();
            _logger = new RecordingExceptionLogger();
            _serialProcessor = new SerialProcessor(new ProcessFactory(_logger));
            _serialProcessorWrapper = new SerialProcessorWrapper(_serialProcessor);
        }

        [Test]
        public void OnlyBreakFinishesOnStart()
        {
            IProcessHandler handler = StartProcess(OnlyBreakProcess());

            Assert.That(_testValue, Is.EqualTo(0));
            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void OnlyReturnNullWaitsThenFinishes()
        {
            IProcessHandler handler = StartProcess(OnlyReturnNullProcess());

            Assert.That(_testValue, Is.EqualTo(0));
            Assert.That(handler.state, Is.EqualTo(ProcessState.WaitNextMove));

            Tick();

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void IncYieldIncRunsFirstPartOnStart()
        {
            IProcessHandler handler = StartProcess(IncYieldIncProcess());

            Assert.That(_testValue, Is.EqualTo(1));
            Assert.That(handler.state, Is.EqualTo(ProcessState.WaitNextMove));

            Tick();

            Assert.That(_testValue, Is.EqualTo(2));
            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void NestedIncYieldIncTwice()
        {
            IProcessHandler handler = StartProcess(NestedIncYieldIncTwiceProcess());

            Assert.That(_testValue, Is.EqualTo(1));
            Assert.That(handler.state, Is.EqualTo(ProcessState.WaitNextMove));

            Tick();

            Assert.That(_testValue, Is.EqualTo(3));
            Assert.That(handler.state, Is.EqualTo(ProcessState.WaitNextMove));

            Tick();

            Assert.That(_testValue, Is.EqualTo(4));
            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void NestedEnumeratorStartsInSameMove()
        {
            IProcessHandler handler = StartProcess(NestedTraceProcess());

            Assert.That(_trace, Is.EqualTo(new[] { "root:start", "inner:start" }));
            Assert.That(handler.state, Is.EqualTo(ProcessState.WaitNextMove));

            Tick();

            Assert.That(
                _trace,
                Is.EqualTo(new[] { "root:start", "inner:start", "inner:end", "root:end" })
            );
            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void DeepNestedEnumeratorFinishesInOrder()
        {
            IProcessHandler handler = StartProcess(Level1Process());

            Assert.That(_trace, Is.EqualTo(new[] { "1:start", "2:start", "3:start" }));
            Assert.That(handler.state, Is.EqualTo(ProcessState.WaitNextMove));

            Tick();

            Assert.That(
                _trace,
                Is.EqualTo(new[] { "1:start", "2:start", "3:start", "3:end", "2:end", "1:end" })
            );
            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
        }

        [Test]
        public void UpdateAfterFinishDoesNothing()
        {
            StartProcess(OnlyBreakProcess());

            Assert.DoesNotThrow(() => _serialProcessor.Update());
            Assert.That(_serialProcessor.isQueueEmpty, Is.True);
        }

        IProcessHandler StartProcess(IEnumerator enumerator)
        {
            return _serialProcessorWrapper.StartProcess(() => enumerator);
        }

        void Tick()
        {
            _serialProcessor.Update();
        }

        IEnumerator OnlyBreakProcess()
        {
            yield break;
        }

        IEnumerator OnlyReturnNullProcess()
        {
            yield return null;
        }

        IEnumerator IncYieldIncProcess()
        {
            _testValue++;
            yield return null;

            _testValue++;
        }

        IEnumerator NestedIncYieldIncTwiceProcess()
        {
            yield return IncYieldIncProcess();
            yield return IncYieldIncProcess();
        }

        IEnumerator NestedTraceProcess()
        {
            _trace.Add("root:start");
            yield return InnerTraceProcess();
            _trace.Add("root:end");
        }

        IEnumerator InnerTraceProcess()
        {
            _trace.Add("inner:start");
            yield return null;
            _trace.Add("inner:end");
        }

        IEnumerator Level1Process()
        {
            _trace.Add("1:start");
            yield return Level2Process();
            _trace.Add("1:end");
        }

        IEnumerator Level2Process()
        {
            _trace.Add("2:start");
            yield return Level3Process();
            _trace.Add("2:end");
        }

        IEnumerator Level3Process()
        {
            _trace.Add("3:start");
            yield return null;
            _trace.Add("3:end");
        }
    }
}
