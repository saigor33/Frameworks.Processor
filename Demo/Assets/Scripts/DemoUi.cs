using UnityEngine;

namespace Client.Frameworks.Processor.Demo
{
    public sealed class DemoUi
    {
        readonly DemoRunner _runner;

        public DemoUi(DemoRunner runner)
        {
            _runner = runner;
        }

        public void Draw()
        {
            GUILayout.BeginArea(new Rect(10, 10, 330, 430), GUI.skin.box);

            GUILayout.Label("Frameworks.Processor demo");
            GUILayout.Label($"Mode: {_runner.executionMode}");
            GUILayout.Label("Processor is advanced by Update: one Move per frame.");

            if (GUILayout.Button($"Switch to {NextModeName(_runner.executionMode)}"))
            {
                _runner.ToggleExecutionMode();
            }

            GUILayout.Space(8);
            if (GUILayout.Button("Serial")) _runner.RunScenario(DemoScenario.Serial);
            if (GUILayout.Button("Parallel")) _runner.RunScenario(DemoScenario.Parallel);
            if (GUILayout.Button("Exception")) _runner.RunScenario(DemoScenario.Exception);
            if (GUILayout.Button("Abort")) _runner.RunScenario(DemoScenario.Abort);
            if (GUILayout.Button("Cancel")) _runner.RunScenario(DemoScenario.Cancel);

            GUILayout.Space(8);
            GUILayout.Label("Frame difference example");
            if (GUILayout.Button("Frames: no skip")) _runner.RunScenario(DemoScenario.FrameNoSkip);
            if (GUILayout.Button("Frames: skip")) _runner.RunScenario(DemoScenario.FrameSkip);

            GUILayout.EndArea();
        }

        static string NextModeName(DemoExecutionMode mode)
        {
            return mode == DemoExecutionMode.Processor
                ? "Unity coroutine"
                : "Processor";
        }
    }
}
