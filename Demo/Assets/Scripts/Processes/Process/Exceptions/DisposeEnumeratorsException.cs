using System;

namespace Frameworks.Processor
{
    public class DisposeEnumeratorsException : Exception
    {
        public DisposeEnumeratorsException(Exception[] enumeratorFinallyInterceptedExceptions) :
            base(
                message: "Frameworks.Processor: Dispose enumerators exception",
                enumeratorFinallyInterceptedExceptions.Length > 1
                    ? new AggregateException(enumeratorFinallyInterceptedExceptions)
                    : enumeratorFinallyInterceptedExceptions[0]
            ) { }
    }
}