using System;

namespace Frameworks.Processor
{
    public interface IDefaultExceptionLogger
    {
        public void Log(Exception exception);
    }
}