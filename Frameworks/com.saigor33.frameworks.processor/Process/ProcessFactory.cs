using System;
using System.Collections;

namespace Frameworks.Processor
{
    public class ProcessFactory
    {
        readonly IDefaultExceptionLogger _defaultExceptionLogger;

        public ProcessFactory(IDefaultExceptionLogger defaultExceptionLogger)
        {
            _defaultExceptionLogger = defaultExceptionLogger;
        }

        internal Process CreateProcess(
            Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc,
            Action<Exception> onException = null)
        {
            var processAborter = new ProcessAborter();
            var cancellationToken = new CancellationToken();

            IEnumerator enumerator = enumeratorFunc(processAborter, cancellationToken);
            var process = new Process(
                _defaultExceptionLogger,
                processAborter,
                cancellationToken,
                enumerator,
                onException
            );
            return process;
        }
    }
}