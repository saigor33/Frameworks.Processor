using System;

namespace saigor33.Processor
{
    public class UnsupportedIEnumerableYieldReturnTypeException : Exception
    {
        public UnsupportedIEnumerableYieldReturnTypeException()
            : base(message: "saigor33.Processor: Unsupported IEnumerable yield return type") { }
    }
}