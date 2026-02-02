namespace Frameworks.Processor
{
    public class ProcessAborter : IProcessAborter
    {
        public void ThrowAbortException()
        {
            throw new ProcessAbortException();
        }
    }
}