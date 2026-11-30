namespace Frameworks.Processor
{
    public interface IProcessAborter
    {
        void ThrowAbortException();
    }
}