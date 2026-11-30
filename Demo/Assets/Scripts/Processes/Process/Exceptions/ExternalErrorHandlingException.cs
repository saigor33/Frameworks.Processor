using System;

namespace Frameworks.Processor
{
    public class ExternalErrorHandlingException : Exception
    {
        public ExternalErrorHandlingException(Exception originalException, Exception externalException) :
            base(
                message: "Frameworks.Processor: Dispose enumerators exception",
                new AggregateException(originalException, externalException)
            ) { }
    }
}