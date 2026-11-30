namespace Frameworks.Processor
{
    public class ProcessorsFactory
    {
        readonly ProcessFactory _processFactory;
        readonly UpdateProcessorDriver<SerialProcessor> _updateSerialProcessorDriver;
        readonly UpdateProcessorDriver<ParallelProcessor> _updateParallelProcessorDriver;

        public ProcessorsFactory(ProcessFactory processFactory,
            UpdateProcessorDriver<SerialProcessor> updateSerialProcessorDriver,
            UpdateProcessorDriver<ParallelProcessor> updateParallelProcessorDriver)
        {
            _processFactory = processFactory;
            _updateSerialProcessorDriver = updateSerialProcessorDriver;
            _updateParallelProcessorDriver = updateParallelProcessorDriver;
        }

        public ParallelProcessorWrapper CreateParallelProcessor()
        {
            var parallelProcessor = new ParallelProcessor(_processFactory);
            var parallelProcessorWrapper = new ParallelProcessorWrapper(parallelProcessor);
            _updateParallelProcessorDriver.Register(parallelProcessorWrapper);

            return parallelProcessorWrapper;
        }

        public SerialProcessorWrapper CreateSerialProcessor()
        {
            var serialProcessor = new SerialProcessor(_processFactory);
            var serialProcessorWrapper = new SerialProcessorWrapper(serialProcessor);
            _updateSerialProcessorDriver.Register(serialProcessorWrapper);

            return serialProcessorWrapper;
        }
    }
}