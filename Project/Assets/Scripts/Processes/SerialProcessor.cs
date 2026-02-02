using System;
using System.Collections;
using System.Collections.Generic;

namespace Frameworks.Processor
{
    class ProcessAbortException : Exception { }

    public interface ICancellationToken
    {
        bool isCancelRequested { get; }
    }

    public class CancellationToken : ICancellationToken
    {
        public bool isCancelRequested { get; private set; }

        public void RequestCancel()
        {
            isCancelRequested = true;
        }
    }

    public interface IProcessAborter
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

    public interface IProcessHandler
    {
        void RequestCancel();
    }

    class ProcessHandler : IProcessHandler
    {
        readonly SerialProcessor _serialProcessor;
        readonly Process _process;

        public ProcessHandler(SerialProcessor serialProcessor, Process process)
        {
            _serialProcessor = serialProcessor;
            _process = process;
        }

        public void RequestCancel()
        {
            _serialProcessor.RequestCancelProcess(_process);
        }
    }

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