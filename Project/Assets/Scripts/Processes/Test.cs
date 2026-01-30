using UnityEditor;
using UnityEngine;

namespace Frameworks.Processor
{
    public class Test : MonoBehaviour
    {
        [ContextMenu(itemName: "ExecuteTest")]
        void ExecuteTest()
        {
            UnityEngine.Debug.Log($"#{UnityEngine.Time.frameCount}:");
        }
    }
}