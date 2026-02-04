using System;
using System.Collections;

namespace Frameworks.Processor
{
    public static class SerialProcessorExtensions
    {
        public static IProcessHandler StartProcess(this SerialProcessor serialProcessor,
            Func<IEnumerator> enumeratorFunc)
        {
            Process process = serialProcessor.StartProcess((_, _) => Execute(enumeratorFunc));
            return new SerialProcessorProcessHandler(serialProcessor, process);
        }

        public static IProcessHandler StartProcess(this SerialProcessor serialProcessor,
            Func<IProcessAborter, IEnumerator> enumeratorFunc)
        {
            Process process = serialProcessor.StartProcess((processAborter, _) =>
                Execute(() => enumeratorFunc(processAborter))
            );
            return new SerialProcessorProcessHandler(serialProcessor, process);
        }

        public static IProcessHandler StartProcess(this SerialProcessor serialProcessor,
            Func<ICancellationToken, IEnumerator> enumeratorFunc)
        {
            Process process = serialProcessor.StartProcess((_, cancellationToken) =>
                Execute(() => enumeratorFunc(cancellationToken))
            );
            return new SerialProcessorProcessHandler(serialProcessor, process);
        }

        public static IProcessHandler StartProcess(this SerialProcessor serialProcessor,
            Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc)
        {
            Process process = serialProcessor.StartProcess((processAborter, cancellationToken) =>
                Execute(() => enumeratorFunc(processAborter, cancellationToken))
            );
            return new SerialProcessorProcessHandler(serialProcessor, process);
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