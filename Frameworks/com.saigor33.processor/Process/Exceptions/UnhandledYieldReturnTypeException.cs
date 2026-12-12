using System;

namespace saigor33.Processor
{
    public class UnhandledYieldReturnTypeException : Exception
    {
        public UnhandledYieldReturnTypeException(Type type)
            : base(message: "saigor33.Processor: Unhandled yield return type")
        {
            base.Data.Add(key: "TypeFullName", type.FullName);
        }
    }
}