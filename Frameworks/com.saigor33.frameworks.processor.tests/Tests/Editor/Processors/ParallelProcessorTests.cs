using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class ParallelProcessorTests
    {
        RecordingExceptionLogger _logger;
        ParallelProcessor _parallelProcessor;
        ParallelProcessorWrapper _parallelProcessorWrapper;
        List<string> _trace;

        [SetUp]
        public void SetUp()
        {
            _logger = new RecordingExceptionLogger();
            _parallelProcessor = new ParallelProcessor(new ProcessFactory(_logger));
            _parallelProcessorWrapper = new ParallelProcessorWrapper(_parallelProcessor);
            _trace = new List<string>();
        }

        [Test]
        public void StartProcessExecutesFirstStepImmediately()
        {
            IProcessHandler handler = _parallelProcessorWrapper.StartProcess(
                () => StepsProcess("A", 2)
            );

            Assert.That(_trace, Is.EqualTo(new[] { "A:1" }));
            Assert.That(handler.state, Is.EqualTo(ProcessState.WaitNextMove));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void ProcessesAreInterleavedOneStepPerUpdate()
        {
            IProcessHandler first = _parallelProcessorWrapper.StartProcess(
                () => StepsProcess("A", 3)
            );
            IProcessHandler second = _parallelProcessorWrapper.StartProcess(
                () => StepsProcess("B", 3)
            );
            IProcessHandler third = _parallelProcessorWrapper.StartProcess(
                () => StepsProcess("C", 2)
            );

            Assert.That(_trace, Is.EqualTo(new[] { "A:1", "B:1", "C:1" }));

            _parallelProcessor.Update();
            Assert.That(
                _trace,
                Is.EqualTo(new[] { "A:1", "B:1", "C:1", "A:2", "B:2", "C:2" })
            );

            _parallelProcessor.Update();
            Assert.That(
                _trace,
                Is.EqualTo(new[] { "A:1", "B:1", "C:1", "A:2", "B:2", "C:2", "A:3", "B:3" })
            );

            _parallelProcessor.Update();

            Assert.That(first.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(second.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(third.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void FinishedProcessDoesNotAffectOthers()
        {
            IProcessHandler shortProcess = _parallelProcessorWrapper.StartProcess(
                () => StepsProcess("A", 1)
            );
            IProcessHandler longProcess = _parallelProcessorWrapper.StartProcess(
                () => StepsProcess("B", 3)
            );

            _parallelProcessor.Update();
            Assert.That(shortProcess.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(longProcess.state, Is.EqualTo(ProcessState.WaitNextMove));

            _parallelProcessor.Update();
            _parallelProcessor.Update();

            Assert.That(
                _trace,
                Is.EqualTo(new[] { "A:1", "B:1", "B:2", "B:3" })
            );
            Assert.That(longProcess.state, Is.EqualTo(ProcessState.Finished));
        }

        [Test]
        public void ProcessFinishedInFirstMoveIsNotQueued()
        {
            IProcessHandler handler = _parallelProcessorWrapper.StartProcess(OnlyBreakProcess);

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.DoesNotThrow(() => _parallelProcessor.Update());
        }

        [Test]
        public void CancelOneProcessKeepsOthersRunning()
        {
            IProcessHandler first = _parallelProcessorWrapper.StartProcess(
                () => StepsProcess("A", 3)
            );
            IProcessHandler second = _parallelProcessorWrapper.StartProcess(
                () => StepsProcess("B", 3)
            );

            first.RequestCancel();
            _parallelProcessor.Update();
            _parallelProcessor.Update();

            Assert.That(first.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(
                _trace,
                Is.EqualTo(new[] { "A:1", "B:1", "B:2", "B:3" })
            );
            Assert.That(second.state, Is.EqualTo(ProcessState.WaitNextMove));

            _parallelProcessor.Update();

            Assert.That(second.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void UpdateWithEmptyQueueDoesNothing()
        {
            Assert.DoesNotThrow(() => _parallelProcessor.Update());
        }

        IEnumerator StepsProcess(string name, int stepsCount)
        {
            for (int step = 1; step <= stepsCount; step++)
            {
                _trace.Add($"{name}:{step}");
                yield return null;
            }
        }

        IEnumerator OnlyBreakProcess()
        {
            yield break;
        }
    }
}
