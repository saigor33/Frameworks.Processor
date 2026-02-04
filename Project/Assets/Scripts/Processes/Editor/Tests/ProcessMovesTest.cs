using System.Collections;
using NUnit.Framework;

namespace Frameworks.Processor.Editor
{
    [TestFixture]
    public class ProcessMovesTest
    {
        int _testValue;

        [Test]
        [TestCase(arg1: 0, arg2: 0, Process.State.WaitNextMove)]
        [TestCase(arg1: 1, arg2: 0, Process.State.Finished)]
        public void OnlyBreakTest(int movesCount, int targetValue, Process.State processState)
        {
            Execute(OnlyBreakProcess(), movesCount, targetValue, processState);
        }

        [Test]
        [TestCase(arg1: 0, arg2: 0, Process.State.WaitNextMove)]
        [TestCase(arg1: 1, arg2: 0, Process.State.WaitNextMove)]
        [TestCase(arg1: 2, arg2: 0, Process.State.Finished)]
        public void OnlyReturnNullTest(int movesCount, int targetValue, Process.State processState)
        {
            Execute(OnlyReturnNullProcess(), movesCount, targetValue, processState);
        }

        [Test]
        [TestCase(arg1: 0, arg2: 0, Process.State.WaitNextMove)]
        [TestCase(arg1: 1, arg2: 1, Process.State.WaitNextMove)]
        [TestCase(arg1: 2, arg2: 2, Process.State.Finished)]
        public void IncYieldIncTest(int movesCount, int targetValue, Process.State processState)
        {
            Execute(IncYieldIncProcess(), movesCount, targetValue, processState);
        }

        [Test]
        [TestCase(arg1: 0, arg2: 0, Process.State.WaitNextMove)]
        [TestCase(arg1: 1, arg2: 1, Process.State.WaitNextMove)]
        [TestCase(arg1: 2, arg2: 3, Process.State.WaitNextMove)]
        [TestCase(arg1: 3, arg2: 4, Process.State.Finished)]
        public void NestedIncYieldIncTwiceTest(int movesCount, int targetValue, Process.State processState)
        {
            Execute(NestedIncYieldIncTwiceProcess(), movesCount, targetValue, processState);
        }

        void Execute(IEnumerator enumerator, int movesCount, int targetValue, Process.State processState)
        {
            _testValue = 0;

            var processAborter = new ProcessAborter();
            var cancellationToken = new CancellationToken();
            var process = new Process(
                defaultExceptionLogger: null,
                processAborter,
                cancellationToken,
                enumerator
            ); // todo: need add logger hook
            for (int i = 0; i < movesCount; i++)
            {
                process.Move();
            }

            Assert.AreEqual(_testValue, targetValue);
            Assert.AreEqual(process.state, processState);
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
    }
}