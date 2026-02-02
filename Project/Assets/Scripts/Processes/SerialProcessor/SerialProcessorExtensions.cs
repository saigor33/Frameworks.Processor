using System;
using System.Collections;

namespace Frameworks.Processor
{
    public static class SerialProcessorExtensions
    {
        public static IProcessHandler StartProcess(this SerialProcessor serialProcessor,
            Func<IEnumerator> enumeratorFunc)
        {
            Process process = serialProcessor.StartProcess((_, _) => enumeratorFunc());
            return new ProcessHandler(serialProcessor, process);
        }

        public static IProcessHandler StartProcess(this SerialProcessor serialProcessor,
            Func<IProcessAborter, IEnumerator> enumeratorFunc)
        {
            Process process = serialProcessor.StartProcess((processAborter, _) => enumeratorFunc(processAborter));
            return new ProcessHandler(serialProcessor, process);
        }

        public static IProcessHandler StartProcess(this SerialProcessor serialProcessor,
            Func<ICancellationToken, IEnumerator> enumeratorFunc)
        {
            Process process = serialProcessor.StartProcess((_, cancellationToken) => enumeratorFunc(cancellationToken));
            return new ProcessHandler(serialProcessor, process);
        }

        public static IProcessHandler StartProcess(this SerialProcessor serialProcessor,
            Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc)
        {
            Process process = serialProcessor.StartProcess(enumeratorFunc);
            return new ProcessHandler(serialProcessor, process);
        }
    }
}