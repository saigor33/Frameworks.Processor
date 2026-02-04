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

        public void Update()
        {
            while (_processQueue.Count > 0)
            {
                ProcessState processState = UpdateCurrentProcess();
                if (processState != ProcessState.Finished)
                {
                    break;
                }
            }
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

        internal void RequestCancelProcess(Process process)
        {
            ProcessState processStateAfterStopRequest = process.RequestCancel();
            if (processStateAfterStopRequest == ProcessState.Finished)
            {
                _processQueue.Remove(process);
            }
        }

        ProcessState UpdateCurrentProcess()
        {
            Process currentProcess = _processQueue.First.Value;
            currentProcess.Move();

            if (currentProcess.state == ProcessState.Finished)
            {
                _processQueue.RemoveFirst();
            }

            return currentProcess.state;
        }
    }
}