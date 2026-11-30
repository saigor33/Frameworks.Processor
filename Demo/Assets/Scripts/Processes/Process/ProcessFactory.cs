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

        public Process CreateProcess(Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc)
        {
            var processAborter = new ProcessAborter();
            var cancellationToken = new CancellationToken();

            IEnumerator enumerator = enumeratorFunc(processAborter, cancellationToken);
            var process = new Process(_defaultExceptionLogger, processAborter, cancellationToken, enumerator);
            return process;
        }
    }
}