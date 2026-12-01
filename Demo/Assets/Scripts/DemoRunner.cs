using System;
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
        }

        void Update()
        {
            if (Application.isPlaying)
            {
                Tick();
            }
        }

        void OnDestroy()
        {
            _serialProcessor?.Deinitialize();
            _parallelProcessor?.Deinitialize();
        }

        [ContextMenu("Run Serial Scenario")]
        public void RunSerialScenario()
        {
            Debug.Log("[Demo] Serial scenario: processes run strictly one after another");
            _serialProcessor.StartProcess(() => SerialProcess("A"));
            _serialProcessor.StartProcess(() => SerialProcess("B"));
            _serialProcessor.StartProcess(() => SerialProcess("C"));
            TickIfNotPlaying();
        }

        [ContextMenu("Run Parallel Scenario")]
        public void RunParallelScenario()
        {
            Debug.Log("[Demo] Parallel scenario: every process makes one step per update");
            _parallelProcessor.StartProcess(() => ParallelProcess("A"));
            _parallelProcessor.StartProcess(() => ParallelProcess("B"));
            _parallelProcessor.StartProcess(() => ParallelProcess("C"));
            TickIfNotPlaying();
        }

        [ContextMenu("Run Exception Scenario")]
        public void RunExceptionScenario()
        {
            Debug.Log("[Demo] Exception scenario: nested exception, outer finally, default logger");
            _serialProcessor.StartProcess(() => ExceptionRootProcess());
            TickIfNotPlaying();
        }

        [ContextMenu("Run Abort Scenario")]
        public void RunAbortScenario()
        {
            Debug.Log("[Demo] Abort scenario: cooperative abort runs finally but is not a failure");
            _serialProcessor.StartProcess((aborter, _) => AbortProcess(aborter));
            TickIfNotPlaying();
        }

        [ContextMenu("Run Cancel Scenario")]
        public void RunCancelScenario()
        {
            Debug.Log("[Demo] Cancel scenario: process cancels itself through IProcessHandler");
            IProcessHandler handler = null;
            handler = _serialProcessor.StartProcess(() => CancelProcess(() => handler));
            TickIfNotPlaying();
        }

        [ContextMenu("Tick 1")]
        public void TickOnce()
        {
            Tick();
        }

        [ContextMenu("Tick 20")]
        public void Tick20()
        {
            Tick(20);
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

        IEnumerator SerialProcess(string name)
        {
            Debug.Log($"[Serial] {name}: start");
            for (int step = 1; step <= 3; step++)
            {
                Debug.Log($"[Serial] {name}: step {step}");
                yield return null;
            }

            Debug.Log($"[Serial] {name}: end");
        }

        IEnumerator ParallelProcess(string name)
        {
            Debug.Log($"[Parallel] {name}: start");
            for (int step = 1; step <= 5; step++)
            {
                Debug.Log($"[Parallel] {name}: step {step}");
                yield return null;
            }

            Debug.Log($"[Parallel] {name}: end");
        }

        IEnumerator ExceptionRootProcess()
        {
            Debug.Log("[Exception] root: start");
            try
            {
                yield return ExceptionInnerProcess();
            }
            finally
            {
                Debug.Log("[Exception] root: finally");
            }

            Debug.Log("[Exception] root: end");
        }

        IEnumerator ExceptionInnerProcess()
        {
            Debug.Log("[Exception] inner: start");
            yield return null;
            throw new InvalidOperationException("Demo exception from nested process");
        }

        IEnumerator AbortProcess(IProcessAborter aborter)
        {
            Debug.Log("[Abort] start");
            try
            {
                for (int step = 1; step <= 3; step++)
                {
                    Debug.Log($"[Abort] step {step}");
                    if (step == 2)
                    {
                        aborter.ThrowAbortException();
                    }

                    yield return null;
                }
            }
            finally
            {
                Debug.Log("[Abort] finally");
            }
        }

        IEnumerator CancelProcess(Func<IProcessHandler> getHandler)
        {
            Debug.Log("[Cancel] start");
            try
            {
                Debug.Log("[Cancel] step 1");
                yield return null;

                Debug.Log("[Cancel] step 2: request cancel");
                getHandler().RequestCancel();
                yield return null;

                Debug.Log("[Cancel] not reached");
            }
            finally
            {
                Debug.Log("[Cancel] finally");
            }
        }
    }
}
