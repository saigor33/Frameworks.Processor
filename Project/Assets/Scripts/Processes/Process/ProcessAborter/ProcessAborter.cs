using System;

namespace Frameworks.Processor
{
    public class ProcessAborter : IProcessAborter
    {
        internal class ProcessAbortException : Exception { }

        public void ThrowAbortException()
        {
            throw new ProcessAbortException();
        }
    }
}