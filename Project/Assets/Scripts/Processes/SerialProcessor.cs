using System.Collections;
using System.Collections.Generic;

namespace Frameworks.Processor
{
    class SerialProcessor
    {
        public bool isQueueEmpty => _processQueue.Count == 0;

        readonly IDefaultExceptionLogger _defaultExceptionLogger;
        readonly Queue<Process> _processQueue = new();

        public SerialProcessor(IDefaultExceptionLogger defaultExceptionLogger)
        {
            _defaultExceptionLogger = defaultExceptionLogger;
        }

        public void StartProcess(IEnumerator enumerator)
        {
            bool needExecuteProcess = _processQueue.Count == 0;

            _processQueue.Enqueue(new Process(enumerator, _defaultExceptionLogger));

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