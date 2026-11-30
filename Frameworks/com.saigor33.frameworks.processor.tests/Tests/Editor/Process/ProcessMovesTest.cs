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

        [SetUp]
        public void SetUp()
        {
            _testValue = 0;
            _trace = new List<string>();
            _logger = new RecordingExceptionLogger();
        }

        [Test]
        [TestCase(arg1: 0, arg2: 0, ProcessState.WaitNextMove)]
        [TestCase(arg1: 1, arg2: 0, ProcessState.Finished)]
        public void OnlyBreakTest(int movesCount, int targetValue, ProcessState processState)
        {
            Execute(OnlyBreakProcess(), movesCount, targetValue, processState);
        }

        [Test]
        [TestCase(arg1: 0, arg2: 0, ProcessState.WaitNextMove)]
        [TestCase(arg1: 1, arg2: 0, ProcessState.WaitNextMove)]
        [TestCase(arg1: 2, arg2: 0, ProcessState.Finished)]
        public void OnlyReturnNullTest(int movesCount, int targetValue, ProcessState processState)
        {
            Execute(OnlyReturnNullProcess(), movesCount, targetValue, processState);
        }

        [Test]
        [TestCase(arg1: 0, arg2: 0, ProcessState.WaitNextMove)]
        [TestCase(arg1: 1, arg2: 1, ProcessState.WaitNextMove)]
        [TestCase(arg1: 2, arg2: 2, ProcessState.Finished)]
        public void IncYieldIncTest(int movesCount, int targetValue, ProcessState processState)
        {
            Execute(IncYieldIncProcess(), movesCount, targetValue, processState);
        }

        [Test]
        [TestCase(arg1: 0, arg2: 0, ProcessState.WaitNextMove)]
        [TestCase(arg1: 1, arg2: 1, ProcessState.WaitNextMove)]
        [TestCase(arg1: 2, arg2: 3, ProcessState.WaitNextMove)]
        [TestCase(arg1: 3, arg2: 4, ProcessState.Finished)]
        public void NestedIncYieldIncTwiceTest(int movesCount, int targetValue, ProcessState processState)
        {
            Execute(NestedIncYieldIncTwiceProcess(), movesCount, targetValue, processState);
        }

        [Test]
        public void NestedEnumeratorStartsInSameMove()
        {
            Process process = ProcessTestFactory.CreateProcess(NestedTraceProcess(), _logger);

            process.Move();

            Assert.That(_trace, Is.EqualTo(new[] { "root:start", "inner:start" }));
            Assert.That(process.state, Is.EqualTo(ProcessState.WaitNextMove));

            process.Move();

            Assert.That(
                _trace,
                Is.EqualTo(new[] { "root:start", "inner:start", "inner:end", "root:end" })
            );
            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void DeepNestedEnumeratorFinishesInOrder()
        {
            Process process = ProcessTestFactory.CreateProcess(Level1Process(), _logger);

            process.Move();
            Assert.That(_trace, Is.EqualTo(new[] { "1:start", "2:start", "3:start" }));

            process.Move();
            Assert.That(
                _trace,
                Is.EqualTo(new[] { "1:start", "2:start", "3:start", "3:end", "2:end", "1:end" })
            );
            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
        }

        [Test]
        public void MoveAfterFinishThrows()
        {
            Process process = ProcessTestFactory.CreateProcess(OnlyBreakProcess(), _logger);
            process.Move();

            Assert.Throws<System.Exception>(() => process.Move());
        }

        void Execute(IEnumerator enumerator, int movesCount, int targetValue, ProcessState processState)
        {
            Process process = ProcessTestFactory.CreateProcess(enumerator, _logger);

            for (int i = 0; i < movesCount; i++)
            {
                process.Move();
            }

            Assert.That(_testValue, Is.EqualTo(targetValue));
            Assert.That(process.state, Is.EqualTo(processState));
            Assert.That(_logger.Exceptions, Is.Empty);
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
