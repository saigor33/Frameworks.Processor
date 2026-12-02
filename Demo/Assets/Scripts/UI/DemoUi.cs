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
            const float margin = 10f;
            const float panelWidth = 330f;
            const float panelHeight = 380f;

            float width = Mathf.Max(0f, Mathf.Min(panelWidth, Screen.width - margin * 2f));
            float height = Mathf.Max(0f, Mathf.Min(panelHeight, Screen.height - margin * 2f));
            float x = Mathf.Max(margin, (Screen.width - width) * 0.5f);
            float y = Mathf.Max(margin, (Screen.height - height) * 0.5f);

            GUILayout.BeginArea(new Rect(x, y, width, height), GUI.skin.box);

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
            if (GUILayout.Button("Frames")) _runner.RunScenario(DemoScenario.Frame);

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
