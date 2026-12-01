using System;
using System.Collections;
using Frameworks.Processor;

namespace Client.Frameworks.Processor.Demo
{
    internal static class DemoScenarios
    {
        public static IEnumerator Serial(string name)
        {
            DemoLog.Log($"[Serial] {name}: start");
            for (int step = 1; step <= 3; step++)
            {
                DemoLog.Log($"[Serial] {name}: step {step}");
                yield return null;
            }

            DemoLog.Log($"[Serial] {name}: end");
        }

        public static IEnumerator Parallel(string name)
        {
            DemoLog.Log($"[Parallel] {name}: start");
            for (int step = 1; step <= 5; step++)
            {
                DemoLog.Log($"[Parallel] {name}: step {step}");
                yield return null;
            }

            DemoLog.Log($"[Parallel] {name}: end");
        }

        public static IEnumerator ExceptionRoot()
        {
            DemoLog.Log("[Exception] root: start");
            try
            {
                yield return ExceptionInner();
            }
            finally
            {
                DemoLog.Log("[Exception] root: finally");
            }

            DemoLog.Log("[Exception] root: end");
        }

        public static IEnumerator Abort(IProcessAborter aborter)
        {
            DemoLog.Log("[Abort] start");
            try
            {
                for (int step = 1; step <= 3; step++)
                {
                    DemoLog.Log($"[Abort] step {step}");
                    if (step == 2)
                    {
                        aborter.ThrowAbortException();
                    }

                    yield return null;
                }
            }
            finally
            {
                DemoLog.Log("[Abort] finally");
            }
        }

        public static IEnumerator Cancel(Action requestCancel)
        {
            DemoLog.Log("[Cancel] start");
            try
            {
                DemoLog.Log("[Cancel] step 1");
                yield return null;

                DemoLog.Log("[Cancel] step 2: request cancel");
                requestCancel();
                yield return null;

                DemoLog.Log("[Cancel] not reached");
            }
            finally
            {
                DemoLog.Log("[Cancel] finally");
            }
        }

        public static IEnumerator RunSerialCoroutines()
        {
            yield return Serial("A");
            yield return Serial("B");
            yield return Serial("C");
        }

        static IEnumerator ExceptionInner()
        {
            DemoLog.Log("[Exception] inner: start");
            yield return null;
            throw new InvalidOperationException("Demo exception from nested process");
        }
    }
}
