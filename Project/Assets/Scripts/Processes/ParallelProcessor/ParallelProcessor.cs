using System;
using System.Collections;
using System.Collections.Generic;

namespace Frameworks.Processor
{
    public class ParallelProcessor
    {
        readonly LinkedList<Process> _processQueue = new();
        readonly ProcessFactory _processFactory;

        public ParallelProcessor(ProcessFactory processFactory)
        {
            _processFactory = processFactory;
        }

        public Process StartProcess(Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc)
        {
            Process process = _processFactory.CreateProcess(enumeratorFunc);
            process.Move();

            if (process.state != ProcessState.Finished)
            {
                _processQueue.AddLast(process);
            }

            return process;
        }

        public void Update()
        {
            if (_processQueue.Count == 0)
            {
                return;
            }

            LinkedListNode<Process> currentProcessNode = _processQueue.First;

            while (true)
            {
                Process currentProcess = currentProcessNode.Value;
                currentProcess.Move();

                LinkedListNode<Process> nextProcessNode = currentProcessNode.Next;

                if (currentProcess.state == ProcessState.Finished)
                {
                    _processQueue.Remove(currentProcessNode);
                }

                if (nextProcessNode != null)
                {
                    currentProcessNode = nextProcessNode;
                }
                else
                {
                    break;
                }
            }
        }

        internal void RequestCancelProcess(Process process)
        {
            ProcessState processStateAfterStopRequest = process.RequestCancel();
            if (processStateAfterStopRequest == ProcessState.Finished)
            {
                _processQueue.Remove(process);
            }
        }

        internal void RequestCancelAllProcesses()
        {
            LinkedListNode<Process> currentProcessNode = _processQueue.First;
            while (currentProcessNode != null)
            {
                currentProcessNode.Value.RequestCancel();
                LinkedListNode<Process> nextProcessNode = currentProcessNode.Next;
                currentProcessNode = nextProcessNode;
            }
        }
    }
}