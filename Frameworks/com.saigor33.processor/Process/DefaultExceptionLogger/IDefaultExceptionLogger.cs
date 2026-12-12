using System;

namespace saigor33.Processor
{
    public interface IDefaultExceptionLogger
    {
        public void Log(Exception exception);
    }
}