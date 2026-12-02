using System;
using System.Collections;

namespace Frameworks.Processor.Tests
{
    internal static class TestEnumeratorHelpers
    {
        public static IEnumerator Throw(Exception exception, bool throwException = true)
        {
            // The if is required to keep this method an iterator: the throw must happen
            // inside MoveNext, not when the method is called. A reachable yield break also
            // keeps the compiler from reporting unreachable code.
            if (throwException)
            {
                throw exception;
            }

            yield break;
        }

        public static IEnumerator OnlyBreak()
        {
            yield break;
        }

        public static IEnumerator WaitOneFrame()
        {
            yield return null;
        }

        public static IEnumerator WaitOneFrameWithFinally(Action onFinally)
        {
            try
            {
                yield return null;
            }
            finally
            {
                onFinally();
            }
        }
    }
}
