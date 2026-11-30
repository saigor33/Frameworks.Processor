using System;
using System.Collections;
using System.Collections.Generic;

namespace Frameworks.Processor
{
    public class SerialProcessor : BaseProcessor
    {
        public bool isQueueEmpty => _processQueue.Count == 0;

        readonly LinkedList<Process> _processQueue = new();
        readonly ProcessFactory _processFactory;

        public SerialProcessor(ProcessFactory processFactory)
        {
            _processFactory = processFactory;
        }

        public override Process StartProcess(Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc)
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

        public override void Update()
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

        internal override void RequestCancelProcess(Process process)
        {
            ProcessState processStateAfterStopRequest = process.RequestCancel();
            if (processStateAfterStopRequest == ProcessState.Finished)
            {
                _processQueue.Remove(process);
            }
        }

        internal override void RequestCancelAllProcesses()
        {
            if (_processQueue.Count == 0)
            {
                return;
            }

            LinkedListNode<Process> currentProcessNode = _processQueue.First;
            bool isFirstProcess = true;

            while (currentProcessNode != null)
            {
                LinkedListNode<Process> nextProcessNode = currentProcessNode.Next;
                ProcessState processState = currentProcessNode.Value.RequestCancel();

                if (processState == ProcessState.Finished)
                {
                    _processQueue.Remove(currentProcessNode);
                }
                else if (!isFirstProcess)
                {
                    throw new Exception(
                        "Frameworks.Processor: Cancel all processes is failed. Process in queue is not stop synchronous"
                    );
                }

                isFirstProcess = false;
                currentProcessNode = nextProcessNode;
            }
        }

        ProcessState UpdateCurrentProcess()
        {
            Process currentProcess = _processQueue.First.Value;

            if (currentProcess.state == ProcessState.Finished)
            {
                _processQueue.RemoveFirst();
                return ProcessState.Finished;
            }

            currentProcess.Move();

            if (currentProcess.state == ProcessState.Finished)
            {
                _processQueue.RemoveFirst();
            }

            return currentProcess.state;
        }
    }
}