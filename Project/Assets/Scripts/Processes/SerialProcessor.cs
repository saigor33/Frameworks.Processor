using System;
using System.Collections;
using System.Collections.Generic;

namespace Frameworks.Processor
{
    class ProcessAbortException : Exception { }

    interface ICancellationToken { }

    public class CancellationToken : ICancellationToken { }

    interface IProcessAborter
    {
        void ThrowAbortException();
    }

    public class ProcessAborter : IProcessAborter
    {
        public void ThrowAbortException()
        {
            throw new ProcessAbortException();
        }
    }

    class SerialProcessor
    {
        public bool isQueueEmpty => _processQueue.Count == 0;

        readonly IDefaultExceptionLogger _defaultExceptionLogger;
        readonly Queue<Process> _processQueue = new();

        public SerialProcessor(IDefaultExceptionLogger defaultExceptionLogger)
        {
            _defaultExceptionLogger = defaultExceptionLogger;
        }

        public void StartProcess(Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc)
        {
            bool needExecuteProcess = _processQueue.Count == 0;

            var processAborter = new ProcessAborter();
            var cancellationToken = new CancellationToken();

            IEnumerator enumerator = enumeratorFunc(processAborter, cancellationToken);
            var process = new Process(_defaultExceptionLogger, processAborter, cancellationToken, enumerator);
            _processQueue.Enqueue(process);

            if (needExecuteProcess)
            {
                UpdateCurrentProcess();
            }
        }

        public void Update()
        {
            while (_processQueue.Count > 0)
            {
                Process.State processState = UpdateCurrentProcess();
                if (processState != Process.State.Finished)
                {
                    break;
                }
            }
        }

        Process.State UpdateCurrentProcess()
        {
            Process currentProcess = _processQueue.Peek();
            currentProcess.Move();

            if (currentProcess.state == Process.State.Finished)
            {
                _processQueue.Dequeue();
            }

            return currentProcess.state;
        }
    }
}