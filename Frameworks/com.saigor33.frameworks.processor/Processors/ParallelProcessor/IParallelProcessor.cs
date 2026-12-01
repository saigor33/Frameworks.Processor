using System;
using System.Collections;

namespace Frameworks.Processor
{
    public interface IParallelProcessor
    {
        IProcessHandler StartProcess(
            Func<IEnumerator> enumeratorFunc,
            Action<Exception> onException = null);
        IProcessHandler StartProcess(
            Func<IProcessAborter, IEnumerator> enumeratorFunc,
            Action<Exception> onException = null);
        IProcessHandler StartProcess(
            Func<ICancellationToken, IEnumerator> enumeratorFunc,
            Action<Exception> onException = null);
        IProcessHandler StartProcess(
            Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc,
            Action<Exception> onException = null);
    }
}
