using System;
using System.Collections;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class SerialProcessorDeinitializeTests
    {
        [Test]
        public void DeinitializeCancelsActiveAndQueuedProcesses()
        {
            var logger = new RecordingExceptionLogger();
            var processFactory = new ProcessFactory(logger);
            var serialProcessor = new SerialProcessor(processFactory);
            var wrapper = new SerialProcessorWrapper(serialProcessor);

            bool activeFinallyCalled = false;
            bool secondStarted = false;
            bool thirdStarted = false;

            wrapper.StartProcess(() => ActiveProcess(() => activeFinallyCalled = true));
            wrapper.StartProcess(() => SecondProcess(() => secondStarted = true));
            wrapper.StartProcess(() => ThirdProcess(() => thirdStarted = true));

            wrapper.Deinitialize();

            Assert.That(wrapper.isDeinitialized, Is.True);
            Assert.That(activeFinallyCalled, Is.True);
            Assert.That(secondStarted, Is.False);
            Assert.That(thirdStarted, Is.False);
            Assert.That(serialProcessor.isQueueEmpty, Is.True);
            Assert.That(logger.Exceptions, Is.Empty);
            Assert.Throws<Exception>(() => wrapper.StartProcess(() => OnlyBreakProcess()));
        }

        IEnumerator ActiveProcess(Action onFinally)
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

        IEnumerator SecondProcess(Action onStart)
        {
            onStart();
            yield return null;
        }

        IEnumerator ThirdProcess(Action onStart)
        {
            onStart();
            yield return null;
        }

        IEnumerator OnlyBreakProcess()
        {
            yield break;
        }
    }
}
