namespace Frameworks.Processor
{
    class ParallelProcessorWrapper : BaseProcessorWrapper<ParallelProcessor>, IParallelProcessor
    {
        public ParallelProcessorWrapper(ParallelProcessor processor) : base(processor) { }
    }
}