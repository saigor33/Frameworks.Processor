# Processor

**Deterministic coroutine scheduler for Unity — explicit steps, safe cancellation, and EditMode-testable processes. No `UnityEngine` in the runtime assembly.**

[![Unity 2021.3+](https://img.shields.io/badge/Unity-2021.3%2B-black?logo=unity)](#compatibility)
[![UPM](https://img.shields.io/badge/UPM-com.saigor33.processor-blue)](#installation)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)
[![Release](https://img.shields.io/github/v/tag/saigor33/Frameworks.Processor?label=release)](https://github.com/saigor33/Frameworks.Processor/releases)

English · [Русский](README.ru.md)

## Why Processor?

Unity coroutines are good at sequencing work, but the coroutine itself has no explicit state, result, or failure object. Stopping a coroutine does not guarantee that `finally`/`using` runs, exceptions are handled by Unity instead of the caller, and frame-based behavior is hard to reproduce in tests.

Processor turns a coroutine into an explicit object with a step you control:

- one `Move()` per `Update()`;
- explicit state: `WaitNextMove`, `Moving`, `Finishing`, `Finished`;
- stored failure and exception;
- guaranteed cleanup through `Dispose`;
- EditMode tests without scenes or frame waits.

Use it for gameplay sequences, dialogues, tutorials, loading, AI, and any coroutine logic that needs deterministic tests and safe cancellation.

It is not a replacement for time-based Unity coroutines or multithreading: there is no `WaitForSeconds`, and `ParallelProcessor` is cooperative interleaving on the main thread.

## Features

- Nested `IEnumerator` without depth limits.
- Two execution modes:
  - `SerialProcessor` — strict queue, the next process starts only after the previous one finishes;
  - `ParallelProcessor` — every active process makes one step per `Update`.
- Explicit process state: `WaitNextMove`, `Moving`, `Finishing`, `Finished`.
- Result inspection: `isFailed`, `exception`.
- Cancellation through `IProcessHandler.RequestCancel()` and `ICancellationToken`.
- Cooperative abort through `IProcessAborter.ThrowAbortException()`.
- Guaranteed `finally`/`using` execution on cancellation, abort, and failure.
- Aggregation of exceptions thrown from `finally`.
- Full active enumerator stack in `exception.Data["FullProcessStackTrace"]`.
- Deterministic EditMode tests without scenes or frame waits.
- No `UnityEngine` dependency in the runtime assembly.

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

## Installation

Add the package to `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.saigor33.processor": "https://github.com/saigor33/Frameworks.Processor.git?path=Frameworks/com.saigor33.processor"
  }
}
```

To pin a version, add a revision after the path:

```text
https://github.com/saigor33/Frameworks.Processor.git?path=Frameworks/com.saigor33.processor#v2.1.0
```

You can also use **Window > Package Manager > + > Add package from git URL...** with the same URL.

The test package is only needed for development:

```json
{
  "dependencies": {
    "com.saigor33.processor": "https://github.com/saigor33/Frameworks.Processor.git?path=Frameworks/com.saigor33.processor",
    "com.saigor33.processor.tests": "https://github.com/saigor33/Frameworks.Processor.git?path=Frameworks/com.saigor33.processor.tests"
  },
  "testables": [
    "com.saigor33.processor.tests"
  ]
}
```

## API at a glance

| API | Purpose |
|---|---|
| `Process` | Internal single-process type: `IEnumerator` stack, `Move()`, `state`, `isFailed`, `exception`. |
| `ProcessState` | `WaitNextMove`, `Moving`, `Finishing`, `Finished`. |
| `IProcessHandler` | Public handle: state, failure, `RequestCancel()`. |
| `IProcessAborter` | `ThrowAbortException()` — cooperative stop without a failure state. |
| `ICancellationToken` | `isCancelRequested` flag for checks inside a process. |
| `SerialProcessor` | Strict process queue. |
| `ParallelProcessor` | Active process list, one step per `Update`. |
| `SerialProcessorWrapper` / `ParallelProcessorWrapper` | Public processor wrapper: `StartProcess`, `Deinitialize`, `isDeinitialized`. |
| `UpdateProcessorDriver<TProcessor>` | Calls `Update()` on registered processors. |
| `ProcessFactory` | Internal process factory with aborter, cancellation token, and `onException`. |
| `ProcessorsFactory` | Creates and registers serial/parallel processors. |
| `IDefaultExceptionLogger` | Default process failure logger. |

## Guarantees

- `StartProcess` performs the first step immediately; subsequent steps happen only on the corresponding driver's `Update()`.
- `SerialProcessor` advances only the head process. `ParallelProcessor` advances every active process once per `Update()`.
- `finally` and `using` run on normal completion, failure, cancellation, and abort.
- Exceptions from any nested enumerator are caught at the process boundary. The original error is preserved; errors from `finally` are aggregated.
- Cancellation through `IProcessHandler` removes the process from its processor.
- `isFailed` and `exception` are available only after the process reaches `Finished`.
- Everything runs on the main thread; process steps are cooperative.

## Repository layout

Packages live under `Frameworks/`:

```text
Frameworks/
├── com.saigor33.processor/
│   ├── Process/
│   ├── ProcessHandler/
│   ├── Processors/
│   └── UpdateProcessorDriver.cs
└── com.saigor33.processor.tests/
    └── Tests/Editor/
Demo/
```

## Documentation

- [Package documentation (English)](Frameworks/com.saigor33.processor/README.md)
- [Документация пакета (русский)](Frameworks/com.saigor33.processor/README.ru.md)
- [Changelog](Frameworks/com.saigor33.processor/CHANGELOG.md)
- [История изменений](Frameworks/com.saigor33.processor/CHANGELOG.ru.md)
- [Package internals](Frameworks/com.saigor33.processor/Agents.md)
- [Agent guidance](AGENTS.md)

## Demo

1. Open `Demo/Assets/Scenes/Client.Processor.unity`.
2. Enter Play mode.
3. Use the OnGUI panel to switch between `Processor` and `Unity coroutine` modes and run `Serial`, `Parallel`, `Exception`, `Abort`, `Cancel`, and `Frames` scenarios.

In Edit mode, the `DemoContextMenu` actions advance processor scenarios by 20 steps. The frame example and Unity coroutine mode require Play mode.

## Tests

The repository contains 53 EditMode tests in `Frameworks/com.saigor33.processor.tests`. Run them from `Window > General > Test Runner > EditMode > Run All`.

## Compatibility

- The packages support Unity 2021.3 or newer.
- The Demo project is pinned to Unity 6000.3.3f1.
- The runtime assembly uses `noEngineReferences: true` and does not reference `UnityEngine`.
- No additional packages are required for the runtime. Unity Test Framework 1.4.6 is used only by the test package.

## License

MIT. See [LICENSE](LICENSE).
