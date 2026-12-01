using System.Collections;
using Frameworks.Processor;
using UnityEngine;

namespace Client.Frameworks.Processor.Demo
{
    public class DemoRunner : MonoBehaviour
    {
        UpdateProcessorDriver<SerialProcessor> _serialProcessorDriver;
        UpdateProcessorDriver<ParallelProcessor> _parallelProcessorDriver;
        ProcessorsFactory _processorsFactory;
        SerialProcessorWrapper _serialProcessor;
        ParallelProcessorWrapper _parallelProcessor;
        DemoUi _ui;

        public DemoExecutionMode executionMode { get; private set; } = DemoExecutionMode.Processor;

        void Awake()
        {
            var logger = new DefaultExceptionLogger();
            var processFactory = new ProcessFactory(logger);
            _serialProcessorDriver = new UpdateProcessorDriver<SerialProcessor>();
            _parallelProcessorDriver = new UpdateProcessorDriver<ParallelProcessor>();
            _processorsFactory = new ProcessorsFactory(
                processFactory,
                _serialProcessorDriver,
                _parallelProcessorDriver
            );
            _serialProcessor = _processorsFactory.CreateSerialProcessor();
            _parallelProcessor = _processorsFactory.CreateParallelProcessor();
            _ui = new DemoUi(this);
        }

        void Update()
        {
            // Processor mode advances exactly one Move per Unity frame.
            if (Application.isPlaying)
            {
                Tick();
            }
        }

        void OnGUI()
        {
            _ui?.Draw();
        }

        void OnDestroy()
        {
            _serialProcessor?.Deinitialize();
            _parallelProcessor?.Deinitialize();
        }

        public void ToggleExecutionMode()
        {
            executionMode = executionMode == DemoExecutionMode.Processor
                ? DemoExecutionMode.UnityCoroutine
                : DemoExecutionMode.Processor;
        }

        public void RunScenario(DemoScenario scenario)
        {
            DemoLog.Log($"[Demo] Run scenario={scenario}, mode={executionMode}");

            if (executionMode == DemoExecutionMode.Processor)
            {
                RunProcessorScenario(scenario);
            }
            else
            {
                RunCoroutineScenario(scenario);
            }
        }

        void RunProcessorScenario(DemoScenario scenario)
        {
            switch (scenario)
            {
                case DemoScenario.Serial:
                    _serialProcessor.StartProcess(() => DemoScenarios.Serial("A"));
                    _serialProcessor.StartProcess(() => DemoScenarios.Serial("B"));
                    _serialProcessor.StartProcess(() => DemoScenarios.Serial("C"));
                    TickIfNotPlaying();
                    break;

                case DemoScenario.Parallel:
                    _parallelProcessor.StartProcess(() => DemoScenarios.Parallel("A"));
                    _parallelProcessor.StartProcess(() => DemoScenarios.Parallel("B"));
                    _parallelProcessor.StartProcess(() => DemoScenarios.Parallel("C"));
                    TickIfNotPlaying();
                    break;

                case DemoScenario.Exception:
                    _serialProcessor.StartProcess(() => DemoScenarios.ExceptionRoot());
                    TickIfNotPlaying();
                    break;

                case DemoScenario.Abort:
                    _serialProcessor.StartProcess((aborter, _) => DemoScenarios.Abort(aborter));
                    TickIfNotPlaying();
                    break;

                case DemoScenario.Cancel:
                {
                    IProcessHandler handler = null;
                    handler = _serialProcessor.StartProcess(
                        () => DemoScenarios.Cancel(() => handler.RequestCancel())
                    );
                    TickIfNotPlaying();
                    break;
                }

                case DemoScenario.Frame:
                    StartFrameExampleViaProcessor();
                    break;

                default:
                    throw new System.ArgumentOutOfRangeException(nameof(scenario), scenario, null);
            }
        }

        void RunCoroutineScenario(DemoScenario scenario)
        {
            if (!Application.isPlaying)
            {
                DemoLog.LogWarning("Unity coroutine mode requires Play mode");
                return;
            }

            switch (scenario)
            {
                case DemoScenario.Serial:
                    StartCoroutine(DemoScenarios.RunSerialCoroutines());
                    break;

                case DemoScenario.Parallel:
                    StartCoroutine(DemoScenarios.Parallel("A"));
                    StartCoroutine(DemoScenarios.Parallel("B"));
                    StartCoroutine(DemoScenarios.Parallel("C"));
                    break;

                case DemoScenario.Exception:
                    StartCoroutine(DemoScenarios.ExceptionRoot());
                    break;

                case DemoScenario.Abort:
                    StartCoroutine(DemoScenarios.Abort(new ProcessAborter()));
                    break;

                case DemoScenario.Cancel:
                {
                    Coroutine coroutine = null;
                    coroutine = StartCoroutine(
                        DemoScenarios.Cancel(() => StopCoroutine(coroutine))
                    );
                    break;
                }

                case DemoScenario.Frame:
                    StartCoroutine(FrameDifferenceExample.RootEnumerator());
                    break;

                default:
                    throw new System.ArgumentOutOfRangeException(nameof(scenario), scenario, null);
            }
        }

        void StartFrameExampleViaProcessor()
        {
            if (!Application.isPlaying)
            {
                DemoLog.LogWarning("Frame example requires Play mode");
                return;
            }

            _serialProcessor.StartProcess(() => FrameDifferenceExample.RootEnumerator());
        }

        void TickIfNotPlaying()
        {
            if (!Application.isPlaying)
            {
                Tick(20);
            }
        }

        void Tick(int count = 1)
        {
            for (int i = 0; i < count; i++)
            {
                _serialProcessorDriver.Update();
                _parallelProcessorDriver.Update();
            }
        }
    }
}
