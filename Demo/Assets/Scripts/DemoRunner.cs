using System;
using System.Collections;
using Frameworks.Processor;
using UnityEngine;

namespace Client.Frameworks.Processor.Demo
{
    public enum DemoExecutionMode
    {
        Processor,
        UnityCoroutine
    }

    public enum DemoScenario
    {
        Serial,
        Parallel,
        Exception,
        Abort,
        Cancel,
        FrameNoSkip,
        FrameSkip
    }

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

        [ContextMenu("Run Serial Scenario")]
        public void RunSerialScenario()
        {
            RunScenario(DemoScenario.Serial);
        }

        [ContextMenu("Run Parallel Scenario")]
        public void RunParallelScenario()
        {
            RunScenario(DemoScenario.Parallel);
        }

        [ContextMenu("Run Exception Scenario")]
        public void RunExceptionScenario()
        {
            RunScenario(DemoScenario.Exception);
        }

        [ContextMenu("Run Abort Scenario")]
        public void RunAbortScenario()
        {
            RunScenario(DemoScenario.Abort);
        }

        [ContextMenu("Run Cancel Scenario")]
        public void RunCancelScenario()
        {
            RunScenario(DemoScenario.Cancel);
        }

        [ContextMenu("Run Frame Example (no skip)")]
        public void RunFrameExampleNoSkip()
        {
            RunScenario(DemoScenario.FrameNoSkip);
        }

        [ContextMenu("Run Frame Example (skip)")]
        public void RunFrameExampleSkip()
        {
            RunScenario(DemoScenario.FrameSkip);
        }

        void RunProcessorScenario(DemoScenario scenario)
        {
            switch (scenario)
            {
                case DemoScenario.Serial:
                    _serialProcessor.StartProcess(() => SerialProcess("A"));
                    _serialProcessor.StartProcess(() => SerialProcess("B"));
                    _serialProcessor.StartProcess(() => SerialProcess("C"));
                    TickIfNotPlaying();
                    break;

                case DemoScenario.Parallel:
                    _parallelProcessor.StartProcess(() => ParallelProcess("A"));
                    _parallelProcessor.StartProcess(() => ParallelProcess("B"));
                    _parallelProcessor.StartProcess(() => ParallelProcess("C"));
                    TickIfNotPlaying();
                    break;

                case DemoScenario.Exception:
                    _serialProcessor.StartProcess(() => ExceptionRootProcess());
                    TickIfNotPlaying();
                    break;

                case DemoScenario.Abort:
                    _serialProcessor.StartProcess((aborter, _) => AbortProcess(aborter));
                    TickIfNotPlaying();
                    break;

                case DemoScenario.Cancel:
                {
                    IProcessHandler handler = null;
                    handler = _serialProcessor.StartProcess(
                        () => CancelProcess(() => handler.RequestCancel())
                    );
                    TickIfNotPlaying();
                    break;
                }

                case DemoScenario.FrameNoSkip:
                    StartFrameExampleViaProcessor(skipFrame: false);
                    break;

                case DemoScenario.FrameSkip:
                    StartFrameExampleViaProcessor(skipFrame: true);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(scenario), scenario, null);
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
                    StartCoroutine(RunSerialCoroutines());
                    break;

                case DemoScenario.Parallel:
                    StartCoroutine(ParallelProcess("A"));
                    StartCoroutine(ParallelProcess("B"));
                    StartCoroutine(ParallelProcess("C"));
                    break;

                case DemoScenario.Exception:
                    StartCoroutine(ExceptionRootProcess());
                    break;

                case DemoScenario.Abort:
                    StartCoroutine(AbortProcess(new ProcessAborter()));
                    break;

                case DemoScenario.Cancel:
                {
                    Coroutine coroutine = null;
                    coroutine = StartCoroutine(
                        CancelProcess(() => StopCoroutine(coroutine))
                    );
                    break;
                }

                case DemoScenario.FrameNoSkip:
                    StartCoroutine(FrameDifferenceExample.RootEnumerator(skipFrame: false));
                    break;

                case DemoScenario.FrameSkip:
                    StartCoroutine(FrameDifferenceExample.RootEnumerator(skipFrame: true));
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(scenario), scenario, null);
            }
        }

        void StartFrameExampleViaProcessor(bool skipFrame)
        {
            if (!Application.isPlaying)
            {
                DemoLog.LogWarning("Frame example requires Play mode");
                return;
            }

            _serialProcessor.StartProcess(() => FrameDifferenceExample.RootEnumerator(skipFrame));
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

        IEnumerator RunSerialCoroutines()
        {
            yield return SerialProcess("A");
            yield return SerialProcess("B");
            yield return SerialProcess("C");
        }

        IEnumerator SerialProcess(string name)
        {
            DemoLog.Log($"[Serial] {name}: start");
            for (int step = 1; step <= 3; step++)
            {
                DemoLog.Log($"[Serial] {name}: step {step}");
                yield return null;
            }

            DemoLog.Log($"[Serial] {name}: end");
        }

        IEnumerator ParallelProcess(string name)
        {
            DemoLog.Log($"[Parallel] {name}: start");
            for (int step = 1; step <= 5; step++)
            {
                DemoLog.Log($"[Parallel] {name}: step {step}");
                yield return null;
            }

            DemoLog.Log($"[Parallel] {name}: end");
        }

        IEnumerator ExceptionRootProcess()
        {
            DemoLog.Log("[Exception] root: start");
            try
            {
                yield return ExceptionInnerProcess();
            }
            finally
            {
                DemoLog.Log("[Exception] root: finally");
            }

            DemoLog.Log("[Exception] root: end");
        }

        IEnumerator ExceptionInnerProcess()
        {
            DemoLog.Log("[Exception] inner: start");
            yield return null;
            throw new InvalidOperationException("Demo exception from nested process");
        }

        IEnumerator AbortProcess(IProcessAborter aborter)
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

        IEnumerator CancelProcess(Action requestCancel)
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
    }
}
