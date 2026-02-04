using System;
using System.Collections;

namespace Frameworks.Processor
{
    public static class ParallelProcessorExtensions
    {
        public static IProcessHandler StartProcess(this ParallelProcessor parallelProcessor,
            Func<IEnumerator> enumeratorFunc)
        {
            Process process = parallelProcessor.StartProcess((_, _) => Execute(enumeratorFunc));
            return new ParallelProcessorProcessHandler(parallelProcessor, process);
        }

        public static IProcessHandler StartProcess(this ParallelProcessor parallelProcessor,
            Func<IProcessAborter, IEnumerator> enumeratorFunc)
        {
            Process process = parallelProcessor.StartProcess((processAborter, _) =>
                Execute(() => enumeratorFunc(processAborter))
            );
            return new ParallelProcessorProcessHandler(parallelProcessor, process);
        }

        public static IProcessHandler StartProcess(this ParallelProcessor parallelProcessor,
            Func<ICancellationToken, IEnumerator> enumeratorFunc)
        {
            Process process = parallelProcessor.StartProcess((_, cancellationToken) =>
                Execute(() => enumeratorFunc(cancellationToken))
            );
            return new ParallelProcessorProcessHandler(parallelProcessor, process);
        }

        public static IProcessHandler StartProcess(this ParallelProcessor parallelProcessor,
            Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc)
        {
            Process process = parallelProcessor.StartProcess((processAborter, cancellationToken) =>
                Execute(() => enumeratorFunc(processAborter, cancellationToken))
            );
            return new ParallelProcessorProcessHandler(parallelProcessor, process);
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