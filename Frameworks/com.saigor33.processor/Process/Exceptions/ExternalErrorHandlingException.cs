using System;

namespace saigor33.Processor
{
    public class ExternalErrorHandlingException : Exception
    {
        public ExternalErrorHandlingException(Exception originalException, Exception externalException) :
            base(
                message: "saigor33.Processor: Dispose enumerators exception",
                new AggregateException(originalException, externalException)
            ) { }
    }
}