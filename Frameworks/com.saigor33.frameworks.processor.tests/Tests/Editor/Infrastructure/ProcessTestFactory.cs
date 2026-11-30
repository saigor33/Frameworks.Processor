using System;
using System.Collections;

namespace Frameworks.Processor.Tests
{
    public static class ProcessTestFactory
    {
        public static Process CreateProcess(IEnumerator enumerator,
            IDefaultExceptionLogger logger = null,
            Action<Exception> onException = null)
        {
            return new Process(
                defaultExceptionLogger: logger,
                new ProcessAborter(),
                new CancellationToken(),
                enumerator,
                onException
            );
        }
    }
}
