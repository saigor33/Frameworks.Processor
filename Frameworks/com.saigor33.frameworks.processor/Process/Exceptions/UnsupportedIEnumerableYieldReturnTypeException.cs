using System;

namespace Frameworks.Processor
{
    public class UnsupportedIEnumerableYieldReturnTypeException : Exception
    {
        public UnsupportedIEnumerableYieldReturnTypeException()
            : base(message: "Frameworks.Processor: Unsupported IEnumerable yield return type") { }
    }
}