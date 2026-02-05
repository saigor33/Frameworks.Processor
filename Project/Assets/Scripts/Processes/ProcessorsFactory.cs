namespace Frameworks.Processor
{
    // class UpdateProcessorDriver
    // {
    //
    // }
    //
    public class ProcessorsFactory
    {
        readonly ProcessFactory _processFactory;

        public ProcessorsFactory(ProcessFactory processFactory)
        {
            _processFactory = processFactory;
        }

        public IParallelProcessor CreateParallelProcessor()
        {
            var parallelProcessor = new ParallelProcessor(_processFactory);
            return new ParallelProcessorWrapper(parallelProcessor);
        }

        public ISerialProcessor CreateSerialProcessor()
        {
            var serialProcessor = new SerialProcessor(_processFactory);
            return new SerialProcessorWrapper(serialProcessor);
        }
    }
}