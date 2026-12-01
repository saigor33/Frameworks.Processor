using System;
using System.Collections;

namespace Frameworks.Processor
{
    public abstract class BaseProcessor
    {
        internal abstract Process StartProcess(
            Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc,
            Action<Exception> onException = null);
        public abstract void Update();
        internal abstract void RequestCancelProcess(Process process);
        internal abstract void RequestCancelAllProcesses();
    }
}