using System;

namespace Frameworks.Processor
{
    class ProcessHandler<TProcessor> : IProcessHandler where TProcessor : BaseProcessor
    {
        public ProcessState state => _process.state;
        public bool isFailed => _process.isFailed;
        public Exception exception => _process.exception;

        readonly TProcessor _processor;
        readonly Process _process;

        public ProcessHandler(TProcessor processor, Process process)
        {
            _processor = processor;
            _process = process;
        }

        void IProcessHandler.RequestCancel()
        {
            _processor.RequestCancelProcess(_process);
        }
    }
}