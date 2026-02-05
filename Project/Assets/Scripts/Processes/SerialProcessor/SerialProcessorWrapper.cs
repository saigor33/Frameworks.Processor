using System;
using System.Collections;

namespace Frameworks.Processor
{
    public class SerialProcessorWrapper
        : ISerialProcessor
    {
        public bool isDeinitialized { get; private set; }

        readonly SerialProcessor _serialProcessor;

        public SerialProcessorWrapper(SerialProcessor serialProcessor)
        {
            _serialProcessor = serialProcessor;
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

        public IProcessHandler StartProcess(Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc)
        {
            ValidateDeinitialize();

            Process process = _serialProcessor.StartProcess(enumeratorFunc);
            return new SerialProcessorProcessHandler(_serialProcessor, process);
        }

        internal void Update()
        {
            ValidateDeinitialize();

            _serialProcessor.Update();
        }

        public void Deinitialize()
        {
            ValidateDeinitialize();

            _serialProcessor.RequestCancelAllProcesses();

            isDeinitialized = true;
        }

        void ValidateDeinitialize()
        {
            if (isDeinitialized)
            {
                throw new Exception("Frameworks.Processor: SerialProcessorWrapper already deinitialized");
            }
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