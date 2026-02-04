using System;

namespace Frameworks.Processor
{
    class UnsupportedIEnumerableYieldReturnTypeException : Exception
    {
        public UnsupportedIEnumerableYieldReturnTypeException() : base(
            message: "Frameworks.Processor: Unsupported IEnumerable yield return type"
        ) { }
    }
}