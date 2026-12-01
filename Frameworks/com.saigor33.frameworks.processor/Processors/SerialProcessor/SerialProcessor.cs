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

        internal override Process StartProcess(
            Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc,
            Action<Exception> onException = null)
        {
            bool needExecuteProcess = _processQueue.Count == 0;

            Process process = _processFactory.CreateProcess(enumeratorFunc, onException);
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

            LinkedListNode<Process> firstProcessNode = _processQueue.First;
            LinkedListNode<Process> currentProcessNode = firstProcessNode.Next;

            ProcessState firstProcessState = firstProcessNode.Value.RequestCancel();
            if (firstProcessState == ProcessState.Finished)
            {
                _processQueue.Remove(firstProcessNode);
            }

            while (currentProcessNode != null)
            {
                LinkedListNode<Process> nextProcessNode = currentProcessNode.Next;
                ProcessState processState = currentProcessNode.Value.RequestCancel();

                if (processState != ProcessState.Finished)
                {
                    throw new Exception(
                        "Frameworks.Processor: Canceling all processes is failed. Queued process can't stop synchronously"
                    );
                }

                _processQueue.Remove(currentProcessNode);
                currentProcessNode = nextProcessNode;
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