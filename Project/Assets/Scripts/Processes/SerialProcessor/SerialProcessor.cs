using System;
using System.Collections;
using System.Collections.Generic;

namespace Frameworks.Processor
{
    public class SerialProcessor
    {
        public bool isQueueEmpty => _processQueue.Count == 0;

        readonly LinkedList<Process> _processQueue = new();
        readonly ProcessFactory _processFactory;

        public SerialProcessor(ProcessFactory processFactory)
        {
            _processFactory = processFactory;
        }

        internal Process StartProcess(Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc)
        {
            bool needExecuteProcess = _processQueue.Count == 0;

            Process process = _processFactory.CreateProcess(enumeratorFunc);
            _processQueue.AddLast(process);

            if (needExecuteProcess)
            {
                UpdateCurrentProcess();
            }

            return process;
        }

        public void RequestCancelProcess(Process process)
        {
            Process.State processStateAfterStopRequest = process.RequestCancel();
            if (processStateAfterStopRequest == Process.State.Finished)
            {
                _processQueue.Remove(process);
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
            Process currentProcess = _processQueue.First.Value;
            currentProcess.Move();

            if (currentProcess.state == Process.State.Finished)
            {
                _processQueue.RemoveFirst();
            }

            return currentProcess.state;
        }
    }
}