using System;

namespace Frameworks.Processor
{
    class ParallelProcessorProcessHandler : IProcessHandler
    {
        public ProcessState state => _process.state;
        public bool isFailed => _process.isFailed;
        public Exception exception => _process.exception;

        readonly ParallelProcessor _parallelProcessor;
        readonly Process _process;

        public ParallelProcessorProcessHandler(ParallelProcessor parallelProcessor, Process process)
        {
            _parallelProcessor = parallelProcessor;
            _process = process;
        }

        public void RequestCancel()
        {
            _parallelProcessor.RequestCancelProcess(_process);
        }
    }
}