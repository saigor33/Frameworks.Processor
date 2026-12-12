namespace saigor33.Processor
{
    public class SerialProcessorWrapper : BaseProcessorWrapper<SerialProcessor>, ISerialProcessor
    {
        public SerialProcessorWrapper(SerialProcessor processor) : base(processor) { }
    }
}