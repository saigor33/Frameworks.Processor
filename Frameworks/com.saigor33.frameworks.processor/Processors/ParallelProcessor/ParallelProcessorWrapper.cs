namespace Frameworks.Processor
{
    public class ParallelProcessorWrapper : BaseProcessorWrapper<ParallelProcessor>, IParallelProcessor
    {
        public ParallelProcessorWrapper(ParallelProcessor processor) : base(processor) { }
    }
}