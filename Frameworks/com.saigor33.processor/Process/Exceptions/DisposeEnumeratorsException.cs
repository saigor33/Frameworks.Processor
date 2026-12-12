using System;

namespace saigor33.Processor
{
    public class DisposeEnumeratorsException : Exception
    {
        public DisposeEnumeratorsException(Exception[] enumeratorFinallyInterceptedExceptions) :
            base(
                message: "saigor33.Processor: Dispose enumerators exception",
                enumeratorFinallyInterceptedExceptions.Length > 1
                    ? new AggregateException(enumeratorFinallyInterceptedExceptions)
                    : enumeratorFinallyInterceptedExceptions[0]
            ) { }
    }
}