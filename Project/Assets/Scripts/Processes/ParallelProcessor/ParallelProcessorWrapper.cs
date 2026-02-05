using System;
using System.Collections;

namespace Frameworks.Processor
{
    class ParallelProcessorWrapper
        : IParallelProcessor
    {
        readonly ParallelProcessor _parallelProcessor;

        public ParallelProcessorWrapper(ParallelProcessor parallelProcessor)
        {
            _parallelProcessor = parallelProcessor;
        }

        public IProcessHandler StartProcess(Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc)
        {
            Process process = _parallelProcessor.StartProcess(enumeratorFunc);
            return new ParallelProcessorProcessHandler(_parallelProcessor, process);
        }

        public IProcessHandler StartProcess(Func<IEnumerator> enumeratorFunc)
        {
            return StartProcess((_, _) => Execute(enumeratorFunc));
        }

        public IProcessHandler StartProcess(Func<IProcessAborter, IEnumerator> enumeratorFunc)
        {
            return StartProcess((processAborter, _) => Execute(() => enumeratorFunc(processAborter)));
        }

        public IProcessHandler StartProcess(Func<ICancellationToken, IEnumerator> enumeratorFunc)
        {
            return StartProcess((_, cancellationToken) => Execute(() => enumeratorFunc(cancellationToken)));
        }

        static IEnumerator Execute(Func<IEnumerator> enumeratorFunc)
        {
            // This method wrap original IEnumerator method.
            // It is needed for do not perform code from original IEnumerator method.
            // The enumerator starts execute first part code after invoke enumeratorMethod().
            // First part code execute before activate try-catch (premature start).
            yield return enumeratorFunc();
        }
    }
}