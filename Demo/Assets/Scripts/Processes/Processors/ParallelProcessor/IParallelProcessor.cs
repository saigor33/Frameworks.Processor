using System;
using System.Collections;

namespace Frameworks.Processor
{
    public interface IParallelProcessor
    {
        IProcessHandler StartProcess(Func<IEnumerator> enumeratorFunc);
        IProcessHandler StartProcess(Func<IProcessAborter, IEnumerator> enumeratorFunc);
        IProcessHandler StartProcess(Func<ICancellationToken, IEnumerator> enumeratorFunc);
        IProcessHandler StartProcess(Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc);
    }
}