using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class ProcessorLifecycleTests
    {
        RecordingExceptionLogger _logger;
        UpdateProcessorDriver<SerialProcessor> _serialDriver;
        UpdateProcessorDriver<ParallelProcessor> _parallelDriver;
        ProcessorsFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _logger = new RecordingExceptionLogger();
            _serialDriver = new UpdateProcessorDriver<SerialProcessor>();
            _parallelDriver = new UpdateProcessorDriver<ParallelProcessor>();
            _factory = new ProcessorsFactory(
                new ProcessFactory(_logger),
                _serialDriver,
                _parallelDriver
            );
        }

        [Test]
        public void FactoryCreatesConcreteWrappers()
        {
            Assert.That(_factory.CreateSerialProcessor(), Is.TypeOf<SerialProcessorWrapper>());
            Assert.That(_factory.CreateParallelProcessor(), Is.TypeOf<ParallelProcessorWrapper>());
        }

        [Test]
        public void DriverUpdatesProcessorsInRegistrationOrder()
        {
            SerialProcessorWrapper first = _factory.CreateSerialProcessor();
            SerialProcessorWrapper second = _factory.CreateSerialProcessor();
            var trace = new List<string>();

            first.StartProcess(() => TraceProcess("A", trace));
            second.StartProcess(() => TraceProcess("B", trace));
            trace.Clear();

            _serialDriver.Update();

            Assert.That(trace, Is.EqualTo(new[] { "A:2", "B:2" }));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        [Test]
        public void DeinitializedProcessorIsRemovedFromDriver()
        {
            SerialProcessorWrapper first = _factory.CreateSerialProcessor();
            SerialProcessorWrapper second = _factory.CreateSerialProcessor();
            var trace = new List<string>();

            first.StartProcess(() => TraceProcess("A", trace));
            second.StartProcess(() => TraceProcess("B", trace));
            trace.Clear();

            first.Deinitialize();
            _serialDriver.Update();

            Assert.That(first.isDeinitialized, Is.True);
            Assert.That(trace, Is.EqualTo(new[] { "B:2" }));
            Assert.Throws<Exception>(() => first.StartProcess(() => TraceProcess("A", trace)));
        }

        [Test]
        public void ParallelDeinitializeCancelsAllProcesses()
        {
            ParallelProcessorWrapper wrapper = _factory.CreateParallelProcessor();
            bool firstFinallyCalled = false;
            bool secondFinallyCalled = false;

            wrapper.StartProcess(() => FinallyProcess(() => firstFinallyCalled = true));
            wrapper.StartProcess(() => FinallyProcess(() => secondFinallyCalled = true));

            wrapper.Deinitialize();

            Assert.That(wrapper.isDeinitialized, Is.True);
            Assert.That(firstFinallyCalled, Is.True);
            Assert.That(secondFinallyCalled, Is.True);
            Assert.That(_logger.Exceptions, Is.Empty);
            Assert.Throws<Exception>(() => wrapper.StartProcess(OnlyBreakProcess));
        }

        IEnumerator TraceProcess(string name, List<string> trace)
        {
            yield return null;
            trace.Add($"{name}:2");
        }

        IEnumerator FinallyProcess(Action onFinally)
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

        IEnumerator OnlyBreakProcess()
        {
            yield break;
        }
    }
}
