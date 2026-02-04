using System;

namespace Frameworks.Processor
{
    class UnhandledYieldReturnTypeException : Exception
    {
        public UnhandledYieldReturnTypeException(Type type) : base(
            message: "Frameworks.Processor: Unhandled yield return type"
        )
        {
            base.Data.Add(key: "TypeFullName", type.FullName);
        }
    }
}