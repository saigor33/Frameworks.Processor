using System;
using System.Collections;
using System.Collections.Generic;

namespace Frameworks.Processor
{
    public class ParallelProcessor : BaseProcessor
    {
        readonly LinkedList<Process> _processQueue = new();
        readonly ProcessFactory _processFactory;

        public ParallelProcessor(ProcessFactory processFactory)
        {
            _processFactory = processFactory;
        }

        internal override Process StartProcess(
            Func<IProcessAborter, ICancellationToken, IEnumerator> enumeratorFunc,
            Action<Exception> onException = null)
        {
            Process process = _processFactory.CreateProcess(enumeratorFunc, onException);
            process.Move();

            if (process.state != ProcessState.Finished)
            {
                _processQueue.AddLast(process);
            }

            return process;
        }

        public override void Update()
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
            LinkedListNode<Process> currentProcessNode = _processQueue.First;
            while (currentProcessNode != null)
            {
                LinkedListNode<Process> nextProcessNode = currentProcessNode.Next;
                ProcessState processState = currentProcessNode.Value.RequestCancel();

                if (processState == ProcessState.Finished)
                {
                    _processQueue.Remove(currentProcessNode);
                }

                currentProcessNode = nextProcessNode;
            }
        }
    }
}