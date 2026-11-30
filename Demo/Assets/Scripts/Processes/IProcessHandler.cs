using System;

namespace Frameworks.Processor
{
    public interface IProcessHandler
    {
        ProcessState state { get; }
        bool isFailed { get; }
        Exception exception { get; }

        void RequestCancel();
    }
}