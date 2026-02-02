using System;
using System.Collections;

namespace Frameworks.Processor
{
    static class SerialProcessorExtensions
    {
        public static void StartProcess(this SerialProcessor serialProcessor, Func<IEnumerator> enumeratorFunc)
        {
            serialProcessor.StartProcess((_, _) => enumeratorFunc());
        }

        public static void StartProcess(this SerialProcessor serialProcessor,
            Func<IProcessAborter, IEnumerator> enumeratorFunc)
        {
            serialProcessor.StartProcess((processAborter, _) => enumeratorFunc(processAborter));
        }

        public static void StartProcess(this SerialProcessor serialProcessor,
            Func<ICancellationToken, IEnumerator> enumeratorFunc)
        {
            serialProcessor.StartProcess((_, cancellationToken) => enumeratorFunc(cancellationToken));
        }
    }
}