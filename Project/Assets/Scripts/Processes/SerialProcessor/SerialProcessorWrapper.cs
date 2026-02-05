namespace Frameworks.Processor
{
    class SerialProcessorWrapper : BaseProcessorWrapper<SerialProcessor>, ISerialProcessor
    {
        public SerialProcessorWrapper(SerialProcessor processor) : base(processor) { }
    }
}