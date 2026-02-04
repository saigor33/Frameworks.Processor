using System;

namespace Frameworks.Processor
{
    class SerialProcessorProcessHandler : IProcessHandler
    {
        public ProcessState state => _process.state;
        public bool isFailed => _process.isFailed;
        public Exception exception => _process.exception;

        readonly SerialProcessor _serialProcessor;
        readonly Process _process;

        public SerialProcessorProcessHandler(SerialProcessor serialProcessor, Process process)
        {
            _serialProcessor = serialProcessor;
            _process = process;
        }

        public void RequestCancel()
        {
            _serialProcessor.RequestCancelProcess(_process);
        }
    }
}