using UnityEngine;

namespace Client.Frameworks.Processor.Demo
{
    public class DemoContextMenu : MonoBehaviour
    {
        [SerializeField] DemoRunner runner;

        [ContextMenu("Run Serial Scenario")]
        public void RunSerialScenario()
        {
            Run(DemoScenario.Serial);
        }

        [ContextMenu("Run Parallel Scenario")]
        public void RunParallelScenario()
        {
            Run(DemoScenario.Parallel);
        }

        [ContextMenu("Run Exception Scenario")]
        public void RunExceptionScenario()
        {
            Run(DemoScenario.Exception);
        }

        [ContextMenu("Run Abort Scenario")]
        public void RunAbortScenario()
        {
            Run(DemoScenario.Abort);
        }

        [ContextMenu("Run Cancel Scenario")]
        public void RunCancelScenario()
        {
            Run(DemoScenario.Cancel);
        }

        [ContextMenu("Run Frame Example")]
        public void RunFrameExample()
        {
            Run(DemoScenario.Frame);
        }

        void Run(DemoScenario scenario)
        {
            if (runner == null)
            {
                DemoLog.LogWarning("DemoRunner reference is not set");
                return;
            }

            runner.RunScenario(scenario);
        }
    }
}
