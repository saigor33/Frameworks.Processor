using System;
using System.Collections;

namespace Frameworks.Processor
{
    public abstract class BaseProcessor
    {
        public abstract Process StartProcess(Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc);
        public abstract void Update();
        internal abstract void RequestCancelProcess(Process process);
        internal abstract void RequestCancelAllProcesses();
    }
}