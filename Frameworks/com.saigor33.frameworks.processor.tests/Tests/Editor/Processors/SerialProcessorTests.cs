using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class SerialProcessorTests
    {
        RecordingExceptionLogger _logger;
        SerialProcessor _serialProcessor;
        List<string> _trace;

        [SetUp]
        public void SetUp()
        {
            _logger = new RecordingExceptionLogger();
            _serialProcessor = new SerialProcessor(new ProcessFactory(_logger));
            _trace = new List<string>();
        }

        [Test]
        public void StartProcessExecutesFirstStepImmediately()
        {
            Process process = _serialProcessor.StartProcess((_, _) => StepsProcess("A", 2));

            Assert.That(_trace, Is.EqualTo(new[] { "A:1" }));
            Assert.That(process.state, Is.EqualTo(ProcessState.WaitNextMove));
            Assert.That(_serialProcessor.isQueueEmpty, Is.False);
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void SecondProcessWaitsForFirst()
        {
            Process first = _serialProcessor.StartProcess((_, _) => StepsProcess("A", 3));
            Process second = _serialProcessor.StartProcess((_, _) => StepsProcess("B", 2));

            Assert.That(_trace, Is.EqualTo(new[] { "A:1" }));
            Assert.That(second.state, Is.EqualTo(ProcessState.WaitNextMove));

            _serialProcessor.Update();
            Assert.That(_trace, Is.EqualTo(new[] { "A:1", "A:2" }));

            _serialProcessor.Update();
            Assert.That(_trace, Is.EqualTo(new[] { "A:1", "A:2", "A:3" }));

            _serialProcessor.Update();
            Assert.That(
                _trace,
                Is.EqualTo(new[] { "A:1", "A:2", "A:3", "B:1" })
            );
            Assert.That(first.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(second.state, Is.EqualTo(ProcessState.WaitNextMove));

            _serialProcessor.Update();
            Assert.That(
                _trace,
                Is.EqualTo(new[] { "A:1", "A:2", "A:3", "B:1", "B:2" })
            );

            _serialProcessor.Update();

            Assert.That(second.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(_serialProcessor.isQueueEmpty, Is.True);
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void ProcessFinishedInFirstMoveIsNotQueued()
        {
            Process process = _serialProcessor.StartProcess((_, _) => OnlyBreakProcess());

            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(_serialProcessor.isQueueEmpty, Is.True);
        }

        [Test]
        public void UpdateWithEmptyQueueDoesNothing()
        {
            Assert.DoesNotThrow(() => _serialProcessor.Update());
            Assert.That(_serialProcessor.isQueueEmpty, Is.True);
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
