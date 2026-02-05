namespace Frameworks.Processor
{
    public class ProcessorsFactory
    {
        readonly ProcessFactory _processFactory;
        readonly UpdateSerialProcessorDriver _updateSerialProcessorDriver;
        readonly UpdateParallelProcessorDriver _updateParallelProcessorDriver;

        public ProcessorsFactory(ProcessFactory processFactory,
            UpdateSerialProcessorDriver updateSerialProcessorDriver,
            UpdateParallelProcessorDriver updateParallelProcessorDriver)
        {
            _processFactory = processFactory;
            _updateSerialProcessorDriver = updateSerialProcessorDriver;
            _updateParallelProcessorDriver = updateParallelProcessorDriver;
        }

        public IParallelProcessor CreateParallelProcessor()
        {
            var parallelProcessor = new ParallelProcessor(_processFactory);
            var parallelProcessorWrapper = new ParallelProcessorWrapper(parallelProcessor);
            _updateParallelProcessorDriver.Register(parallelProcessorWrapper);

            return parallelProcessorWrapper;
        }

        public ISerialProcessor CreateSerialProcessor()
        {
            var serialProcessor = new SerialProcessor(_processFactory);
            var serialProcessorWrapper = new SerialProcessorWrapper(serialProcessor);
            _updateSerialProcessorDriver.Register(serialProcessorWrapper);

            return serialProcessorWrapper;
        }
    }
}