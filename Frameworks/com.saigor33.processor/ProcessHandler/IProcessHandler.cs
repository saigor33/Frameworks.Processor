using System;

namespace saigor33.Processor
{
    public interface IProcessHandler
    {
        ProcessState state { get; }
        bool isFailed { get; }
        Exception exception { get; }

        void RequestCancel();
    }
}