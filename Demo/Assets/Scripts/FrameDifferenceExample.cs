using System.Collections;

namespace Client.Frameworks.Processor.Demo
{
    public static class FrameDifferenceExample
    {
        // RootEnumerator -> NestedEnumerator -> LeafEnumerator.
        // All boundaries are logged so frame changes are visible.
        public static IEnumerator RootEnumerator(bool skipFrame)
        {
            DemoLog.Log($"[Frames] Root: before nested (skipFrame={skipFrame})");
            yield return NestedEnumerator(skipFrame);
            DemoLog.Log("[Frames] Root: after nested");
        }

        public static IEnumerator NestedEnumerator(bool skipFrame)
        {
            DemoLog.Log("[Frames] Nested: before leaf");
            yield return LeafEnumerator();
            DemoLog.Log("[Frames] Nested: after leaf");

            if (skipFrame)
            {
                DemoLog.Log("[Frames] Nested: before yield return null");
                yield return null;
                DemoLog.Log("[Frames] Nested: after yield return null");
            }

            DemoLog.Log("[Frames] Nested: exit");
        }

        public static IEnumerator LeafEnumerator()
        {
            DemoLog.Log("[Frames] Leaf: yield break");
            yield break;
        }
    }
}
