using System.Collections;

namespace Client.Frameworks.Processor.Demo
{
    public static class FrameDifferenceExample
    {
        // RootEnumerator -> NestedEnumerator -> Leaf/Null/Conditional.
        // All boundaries are logged so frame changes are visible.
        public static IEnumerator RootEnumerator()
        {
            DemoLog.Log("Root: before nested");
            yield return NestedEnumerator();
            DemoLog.Log("Root: after nested");
        }

        public static IEnumerator NestedEnumerator()
        {
            DemoLog.Log("Nested: before calls");

            DemoLog.Log("Nested: call LeafEnumerator");
            yield return LeafEnumerator();
            DemoLog.Log("Nested: after LeafEnumerator");

            DemoLog.Log("Nested: call NullEnumerator");
            yield return NullEnumerator();
            DemoLog.Log("Nested: after NullEnumerator");

            DemoLog.Log("Nested: call ConditionalEnumerator(false)");
            yield return ConditionalEnumerator(skipFrame: false);
            DemoLog.Log("Nested: after ConditionalEnumerator(false)");

            DemoLog.Log("Nested: call ConditionalEnumerator(true)");
            yield return ConditionalEnumerator(skipFrame: true);
            DemoLog.Log("Nested: after ConditionalEnumerator(true)");

            DemoLog.Log("Nested: exit");
        }

        public static IEnumerator LeafEnumerator()
        {
            DemoLog.Log("Leaf: before yield break");
            yield break;
        }

        public static IEnumerator NullEnumerator()
        {
            DemoLog.Log("Null: before yield return null");
            yield return null;
            DemoLog.Log("Null: after yield return null");
        }

        public static IEnumerator ConditionalEnumerator(bool skipFrame)
        {
            if (skipFrame)
            {
                DemoLog.Log("Conditional: before yield return null");
                yield return null;
                DemoLog.Log("Conditional: after yield return null");
            }
        }
    }
}
