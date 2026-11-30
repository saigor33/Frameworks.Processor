using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;

namespace Frameworks.Processor.Tests
{
    [TestFixture]
    public class YieldReturnValidationTests
    {
        [Test]
        public void YieldReturnIEnumerableIsRejected()
        {
            var logger = new RecordingExceptionLogger();
            Process process = ProcessTestFactory.CreateProcess(EnumerableProcess(), logger);

            process.Move();

            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.isFailed, Is.True);
            Assert.That(process.exception, Is.TypeOf<UnsupportedIEnumerableYieldReturnTypeException>());
            Assert.That(logger.Exceptions, Has.Count.EqualTo(1));
        }

        [Test]
        public void YieldReturnStringIsRejectedAsIEnumerable()
        {
            var logger = new RecordingExceptionLogger();
            Process process = ProcessTestFactory.CreateProcess(StringProcess(), logger);

            process.Move();

            Assert.That(process.exception, Is.TypeOf<UnsupportedIEnumerableYieldReturnTypeException>());
        }

        [Test]
        public void YieldReturnUnknownTypeReportsTypeFullName()
        {
            var logger = new RecordingExceptionLogger();
            Process process = ProcessTestFactory.CreateProcess(UnknownTypeProcess(), logger);

            process.Move();

            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(process.exception, Is.TypeOf<UnhandledYieldReturnTypeException>());
            Assert.That(
                process.exception.Data["TypeFullName"],
                Is.EqualTo(typeof(object).FullName)
            );
        }

        [Test]
        public void YieldReturnEnumeratorIsSupported()
        {
            var logger = new RecordingExceptionLogger();
            Process process = ProcessTestFactory.CreateProcess(EnumeratorProcess(), logger);

            process.Move();
            Assert.That(process.state, Is.EqualTo(ProcessState.WaitNextMove));

            process.Move();
            Assert.That(process.state, Is.EqualTo(ProcessState.Finished));
            Assert.That(logger.Exceptions, Is.Empty);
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
