using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class YieldReturnValidationTests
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
        public void YieldReturnIEnumerableIsRejected()
        {
            IProcessHandler handler = _serialProcessorWrapper.StartProcess(EnumerableProcess);

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.isFailed, Is.True);
            Assert.That(handler.exception, Is.TypeOf<UnsupportedIEnumerableYieldReturnTypeException>());
            Assert.That(_logger.Exceptions, Has.Count.EqualTo(1));
        }

        [Test]
        public void YieldReturnStringIsRejectedAsIEnumerable()
        {
            IProcessHandler handler = _serialProcessorWrapper.StartProcess(StringProcess);

            Assert.That(handler.exception, Is.TypeOf<UnsupportedIEnumerableYieldReturnTypeException>());
        }

        [Test]
        public void YieldReturnUnknownTypeReportsTypeFullName()
        {
            IProcessHandler handler = _serialProcessorWrapper.StartProcess(UnknownTypeProcess);

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(handler.exception, Is.TypeOf<UnhandledYieldReturnTypeException>());
            Assert.That(
                handler.exception.Data["TypeFullName"],
                Is.EqualTo(typeof(object).FullName)
            );
        }

        [Test]
        public void YieldReturnEnumeratorIsSupported()
        {
            IProcessHandler handler = _serialProcessorWrapper.StartProcess(EnumeratorProcess);
            Assert.That(handler.state, Is.EqualTo(ProcessState.WaitNextMove));

            _serialProcessor.Update();

            Assert.That(handler.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(_logger.Exceptions, Is.Empty);
        }

        IEnumerator EnumerableProcess()
        {
            yield return new List<int>();
        }

        IEnumerator StringProcess()
        {
            yield return "not supported";
        }

        IEnumerator UnknownTypeProcess()
        {
            yield return new object();
        }

        IEnumerator EnumeratorProcess()
        {
            yield return InnerProcess();
        }

        IEnumerator InnerProcess()
        {
            yield return null;
        }
    }
}
