# Processor

Deterministic coroutine scheduler for Unity built on `IEnumerator`. One coroutine is a **process**. Processes run on `SerialProcessor` or `ParallelProcessor`, and `UpdateProcessorDriver` advances them.

The package does not use Unity coroutines, `Coroutine`, `YieldInstruction`, or `MonoBehaviour` internally. The runtime assembly does not reference `UnityEngine`.

## Requirements

- Unity 2021.3 or newer.
- Unity Test Framework 1.4.6 only for running the tests.
- The runtime package does not use `UnityEngine`; the package code is pure C#.

## Package layout

```text
Frameworks/com.saigor33.processor/
├── Process/
├── ProcessHandler/
├── Processors/
└── UpdateProcessorDriver.cs
```

## Installation

Add the package to the consumer project's `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.saigor33.processor": "https://github.com/saigor33/Frameworks.Processor.git?path=Frameworks/com.saigor33.processor"
  }
}
```

To pin a version, add a revision after the path:

```text
https://github.com/saigor33/Frameworks.Processor.git?path=Frameworks/com.saigor33.processor#v2.1.1
```

You can also use **Window > Package Manager > + > Add package from git URL...** with the same URL.

## Quick start

```csharp
using System;
using System.Collections;
using saigor33.Processor;
using UnityEngine;

public sealed class GameLoop : MonoBehaviour
{
    UpdateProcessorDriver<SerialProcessor> _serialDriver;
    UpdateProcessorDriver<ParallelProcessor> _parallelDriver;
    SerialProcessorWrapper _serial;
    ParallelProcessorWrapper _parallel;

    void Awake()
    {
        var logger = new UnityExceptionLogger();
        var processFactory = new ProcessFactory(logger);

        _serialDriver = new UpdateProcessorDriver<SerialProcessor>();
        _parallelDriver = new UpdateProcessorDriver<ParallelProcessor>();

        var factory = new ProcessorsFactory(
            processFactory,
            _serialDriver,
            _parallelDriver
        );

        _serial = factory.CreateSerialProcessor();
        _parallel = factory.CreateParallelProcessor();
    }

    void Update()
    {
        _serialDriver.Update();
        _parallelDriver.Update();
    }

    void OnDestroy()
    {
        _serial.Deinitialize();
        _parallel.Deinitialize();
    }

    void Run()
    {
        _serial.StartProcess(() => SerialProcess());
        _parallel.StartProcess((aborter, token) => ParallelProcess(aborter, token));
    }

    IEnumerator SerialProcess()
    {
        for (int step = 1; step <= 3; step++)
        {
            Debug.Log($"serial step {step}");
            yield return null;
        }
    }

    IEnumerator ParallelProcess(IProcessAborter aborter, ICancellationToken token)
    {
        try
        {
            while (!token.isCancelRequested)
            {
                yield return null;
            }
        }
        finally
        {
            Debug.Log("parallel process finished or canceled");
        }
    }
}

public sealed class UnityExceptionLogger : IDefaultExceptionLogger
{
    public void Log(Exception exception)
    {
        Debug.LogException(exception);
    }
}
```

`StartProcess` performs the first step immediately (for `SerialProcessor`, only when the queue was empty). After that, the process advances only through `Update()` calls on the corresponding driver. Every `StartProcess` overload accepts an optional `Action<Exception> onException` to handle failures without `IDefaultExceptionLogger`.

## Core types

| Type | Purpose |
|---|---|
| `Process` | Internal single-process type: `IEnumerator` stack, `Move()`, `state`, `isFailed`, `exception`. |
| `ProcessState` | `WaitNextMove`, `Moving`, `Finishing`, `Finished`. `Finishing` means enumerators are being disposed. |
| `IProcessHandler` | Public handle: state, failure, `RequestCancel()`. |
| `IProcessAborter` | `ThrowAbortException()` — cooperative stop without a failure state. |
| `ICancellationToken` | `isCancelRequested` flag for checks inside a process. |
| `SerialProcessor` | Process queue with strict order; cancellation through `IProcessHandler`. |
| `ParallelProcessor` | Active process list, one step per `Update`; cancellation through `IProcessHandler`. |
| `SerialProcessorWrapper` / `ParallelProcessorWrapper` | Public processor wrapper: `StartProcess`, `Deinitialize`, `isDeinitialized`. |
| `UpdateProcessorDriver<TProcessor>` | Calls `Update()` on registered processors. |
| `ProcessFactory` | Internal process factory: creates a `Process` with an aborter, cancellation token, and `onException`. |
| `ProcessorsFactory` | Creates and registers serial/parallel processors. |
| `IDefaultExceptionLogger` | Default process failure logger. |

## Serial and Parallel

| | `SerialProcessor` | `ParallelProcessor` |
|---|---|---|
| Order | strict queue | all active processes at once |
| Step per `Update` | only the first process | one `Move()` per process |
| Next process start | in the same `Update` where the previous one finished | independent of others |
| `StartProcess` | first step immediately when the queue is empty | first step immediately |
| Typical use | sequences, dialogues, loading | background animations, AI, timers |

Both processors run on the main thread. `ParallelProcessor` is cooperative interleaving, not multithreading: a long process step delays the others.

## try/catch/finally

`Process.Move()` (the internal `Process` type) is the exception boundary:

1. An exception from any nested enumerator is caught in `Move()` and does not reach Unity's `Update`.
2. Before reporting the failure, all active enumerators are disposed from innermost to outermost. This runs `finally` and `using`.
3. If `finally` also throws, the original error and `DisposeEnumeratorsException` are combined into an `AggregateException`.
4. If multiple `finally` blocks throw, their exceptions are aggregated inside `DisposeEnumeratorsException`.
5. Normal iterator completion also runs its `finally` through the generated state machine.
6. An exception from the `onException` handler is not lost: it is wrapped in `ExternalErrorHandlingException` and passed to the logger.
7. During disposal the process state is `Finishing`; it becomes `Finished` only after all enumerators are released. A reentrant `RequestCancel()` from `finally` sees `Finishing` and does nothing.

```csharp
IEnumerator Root()
{
    try
    {
        yield return Inner();
    }
    finally
    {
        // Runs on normal completion,
        // on an Inner failure, and on process cancellation.
        Debug.Log("cleanup");
    }
}

IEnumerator Inner()
{
    yield return null;
    throw new InvalidOperationException("boom");
}
```

After the process finishes:

```csharp
if (handler.state == ProcessState.Finished && handler.isFailed)
{
    Debug.LogException(handler.exception);
}
```

`yield return` inside `catch` is forbidden by C#. If the process must continue after handling an exception, put the `yield return` after the `try/catch` block.

## Cancellation and abort

### Cancellation

Cancellation is available only through the handle returned by the wrapper:

```csharp
IProcessHandler handler = serialWrapper.StartProcess(() => LongProcess());
handler.RequestCancel();
```

`Process.RequestCancel()` and `RequestCancelProcess(Process)` are internal APIs. From outside, a process can be canceled only through `IProcessHandler.RequestCancel()`, so the process is always removed from its processor's queue.

- If the process is waiting for the next step, cancellation happens immediately: `WaitNextMove → Finishing → Finished`.
- If the process is currently inside `Move`, `ICancellationToken.isCancelRequested` is set, and cancellation is applied at the end of the current `Move`.
- Cancellation disposes the enumerators, so `finally` runs.
- A canceled process is not considered failed unless `finally` throws.

### Abort

```csharp
IEnumerator Process(IProcessAborter aborter)
{
    try
    {
        yield return null;
        aborter.ThrowAbortException();
    }
    finally
    {
        // Runs.
    }
}
```

`ProcessAbortException` is an internal signal: it is not logged as an error and is not written to the console. If `finally` throws during abort, the process becomes failed.

### Canceling all processes

```csharp
serial.Deinitialize();
parallel.Deinitialize();
```

`Deinitialize()` cancels active and queued processes and prevents new `StartProcess` calls. The driver removes a deinitialized processor on its next `Update()`.

## Differences from Unity coroutines

| | Unity coroutine | Processor |
|---|---|---|
| Driver | Unity scheduler | manual `UpdateProcessorDriver.Update()` |
| Execution unit | `MonoBehaviour` coroutine | process on `SerialProcessor`/`ParallelProcessor` |
| Start | `StartCoroutine` | `processor.StartProcess()`; first step immediately |
| Waiting | `null`, `WaitForSeconds`, `WaitForFixedUpdate`, `AsyncOperation`, `CustomYieldInstruction` | only `null` (next `Move`) and a nested `IEnumerator` |
| `IEnumerable` | not used | rejected with `UnsupportedIEnumerableYieldReturnTypeException` |
| Scheduling | frames, time, `Time.timeScale` | one `Move` per `Update`; serial — queue, parallel — interleaving |
| Frame boundaries | at least one frame per `yield return`, including `yield return <IEnumerator>` | a new `Move` only on `yield return null`; nested enumerators and `yield break` run in the same `Move`<sup>1</sup> |
| Exceptions | Unity logs and stops the coroutine; cannot be caught outside | caught at the process boundary for the whole nested enumerator chain, stored in `exception`, logged or passed to `onException` |
| Error stack | exception stack trace only | plus the active enumerator chain in `exception.Data["FullProcessStackTrace"]`<sup>2</sup> |
| `finally`/`using` on stop | not guaranteed (`StopCoroutine` may not dispose the iterator) | guaranteed resource cleanup through `Dispose` on cancel, abort, and failure |
| Errors in `finally` | usually lost in the Unity log | aggregated with the original error |
| Cancellation | `StopCoroutine`/`StopAllCoroutines` | `RequestCancel`, `ICancellationToken`, abort |
| State | only the `Coroutine` handle | `state`, `isFailed`, `exception`, queue |
| Lifetime | stops when the GameObject is deactivated or the `MonoBehaviour` is destroyed | not bound to a `MonoBehaviour`; runs while a driver calls `Update()`, survives deactivation, ends on completion, failure, cancel, or `Deinitialize()` |
| Tests | usually PlayMode | deterministic EditMode tests with manual `Move()` |
| Threads | main thread | main thread, cooperative |

The main practical difference is control: you manage each execution step and get an explicit process result, so behavior is reproducible in tests and independent of Unity's internal coroutine scheduler.

<sup>1</sup> Every step of the demo `Frames` scenario is logged as `Frame #{Time.frameCount}:{message}`. Unity resumes a coroutine on a later frame after any yield, even when the nested coroutine completes immediately.

<sup>2</sup> The regular stack trace contains only the failing method. The full chain is always stored in `exception.Data["FullProcessStackTrace"]`; a custom `IDefaultExceptionLogger` or an `onException` handler must print it.

## Limitations

- No `WaitForSeconds`, `WaitUntil`, `WaitWhile`, `AsyncOperation`, or `CustomYieldInstruction`. Count time manually by process steps.
- No multithreading: everything runs on the main thread.
- A long process step blocks other processes and `Update`.
- `yield return` cannot be used inside `catch`.
- Yielding an object that implements `IEnumerable` is forbidden; nest only `IEnumerator` methods.
- Consumers work with `IProcessHandler` only; the processor owns the process lifetime.
- Through `IProcessHandler`, `isFailed` and `exception` are available only after `Finished`; before that they throw.

## Documentation

- [Changelog](CHANGELOG.md)
- [История изменений (русский)](CHANGELOG.ru.md)

## License

MIT. See [LICENSE.md](LICENSE.md).
