namespace Frameworks.Processor
{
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
}