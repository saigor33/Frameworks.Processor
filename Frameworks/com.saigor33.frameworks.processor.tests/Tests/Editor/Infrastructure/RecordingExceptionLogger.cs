using System;
using System.Collections.Generic;

namespace Frameworks.Processor.Tests
{
    public sealed class RecordingExceptionLogger : IDefaultExceptionLogger
    {
        public List<Exception> Exceptions { get; } = new();

        public void Log(Exception exception)
        {
            Exceptions.Add(exception);
        }
    }
}
