namespace Frameworks.Processor
{
    public class SerialProcessorWrapper : BaseProcessorWrapper<SerialProcessor>, ISerialProcessor
    {
        public SerialProcessorWrapper(SerialProcessor processor) : base(processor) { }
    }
}