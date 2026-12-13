# Processor

**Deterministic coroutine scheduler for Unity — explicit steps, safe cancellation, and EditMode-testable processes. No `UnityEngine` in the runtime assembly.**

[![Unity 2021.3+](https://img.shields.io/badge/Unity-2021.3%2B-black?logo=unity)](Frameworks/com.saigor33.processor/README.md#requirements)
[![UPM](https://img.shields.io/badge/UPM-com.saigor33.processor-blue)](#installation)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)
[![Release](https://img.shields.io/github/v/tag/saigor33/Frameworks.Processor?label=release)](https://github.com/saigor33/Frameworks.Processor/releases)

English · [Русский](README.ru.md)

> **This is an overview document:** the idea, the difference from Unity coroutines, and a quick start. Full documentation, API reference, guarantees, and limitations live in the [package README](Frameworks/com.saigor33.processor/README.md).

## Why Processor?

Unity coroutines are good at sequencing work, but the coroutine itself has no explicit state, result, or failure object. Stopping a coroutine does not guarantee that `finally`/`using` runs, exceptions are handled by Unity instead of the caller, and frame-based behavior is hard to reproduce in tests.

Processor turns a coroutine into an explicit object with a step you control:

- one `Move()` per `Update()`;
- explicit state: `WaitNextMove`, `Moving`, `Finishing`, `Finished`;
- stored failure and exception;
- guaranteed cleanup through `Dispose`;
- EditMode tests without scenes or frame waits;
- no `UnityEngine` dependency in the runtime assembly.

Use it for gameplay sequences, dialogues, tutorials, loading, AI, and any coroutine logic that needs deterministic tests and safe cancellation.

It is not a replacement for time-based Unity coroutines or multithreading: there is no `WaitForSeconds`, and `ParallelProcessor` is cooperative interleaving on the main thread.

## How it works

- A process is a plain `IEnumerator`, not a Unity coroutine.
- `SerialProcessor` runs one process at a time in queue order; `ParallelProcessor` advances every active process once per `Update()`.
- A step is `Move()`, called by `UpdateProcessorDriver.Update()`.
- `StartProcess` performs the first step immediately.

```csharp
serial.StartProcess(() => MyProcess()); // first step runs immediately
driver.Update();                        // then one Move() per Update()
```

Nested `IEnumerator` values are pushed and advanced inside the same `Move()`, so only `yield return null` starts a new step. Nothing here references `UnityEngine`.

## Difference from Unity coroutines

- **Step control** — you call `Move()`; Unity's scheduler advances coroutines.
- **No extra frame boundaries** — a nested `IEnumerator` and `yield break` advance inside the same `Move()`; only `yield return null` starts a new step. Unity resumes on a later frame after any `yield`.
- **Exceptions** — caught at the process boundary for the whole nested enumerator chain, stored in `exception`, and reported to `onException` or the logger.
- **Error stack** — the regular stack trace is extended with the active enumerator chain in `exception.Data["FullProcessStackTrace"]`.
- **`finally` / `using`** — guaranteed on cancellation, abort, and failure; exceptions thrown from `finally` are aggregated.
- **Cancellation** — `IProcessHandler.RequestCancel()`, `ICancellationToken`, and cooperative abort.
- **Lifetime** — a process is not bound to a `MonoBehaviour`: it runs while a driver calls `Update()` and survives deactivation; it ends on completion, failure, cancel, or deinitialize.
- **State** — `state`, `isFailed`, `exception`, and the queue instead of a `Coroutine` handle.
- **Tests** — deterministic EditMode tests without scenes or frame waits.

The full comparison table is in the [package documentation](Frameworks/com.saigor33.processor/README.md#differences-from-unity-coroutines).

## Frame-by-frame example

The demo (`Demo/Assets/Scripts/FrameDifferenceExample.cs`) runs the same five enumerators as a process and as a Unity coroutine:

```csharp
IEnumerator RootEnumerator()
{
    DemoLog.Log("Root: before nested");
    yield return NestedEnumerator();
    DemoLog.Log("Root: after nested");
}

IEnumerator NestedEnumerator()
{
    DemoLog.Log("Nested: before calls");

    DemoLog.Log("Nested: call LeafEnumerator");
    yield return LeafEnumerator();
    DemoLog.Log("Nested: after LeafEnumerator");

    DemoLog.Log("Nested: call NullEnumerator");
    yield return NullEnumerator();
    DemoLog.Log("Nested: after NullEnumerator");

    DemoLog.Log("Nested: call ConditionalEnumerator(false)");
    yield return ConditionalEnumerator(skipFrame: false);
    DemoLog.Log("Nested: after ConditionalEnumerator(false)");

    DemoLog.Log("Nested: call ConditionalEnumerator(true)");
    yield return ConditionalEnumerator(skipFrame: true);
    DemoLog.Log("Nested: after ConditionalEnumerator(true)");

    DemoLog.Log("Nested: exit");
}

IEnumerator LeafEnumerator()
{
    DemoLog.Log("Leaf: before yield break");
    yield break;
}

IEnumerator NullEnumerator()
{
    DemoLog.Log("Null: before yield return null");
    yield return null;
    DemoLog.Log("Null: after yield return null");
}

IEnumerator ConditionalEnumerator(bool skipFrame)
{
    if (skipFrame)
    {
        DemoLog.Log("Conditional: before yield return null");
        yield return null;
        DemoLog.Log("Conditional: after yield return null");
    }
}
```

| Processor | Unity coroutine | Log message |
|---|---|---|
| `Frame #1` | `Frame #1` | `Root: before nested` |
| `Frame #1` | `Frame #1` | `Nested: before calls` |
| `Frame #1` | `Frame #1` | `Nested: call LeafEnumerator` |
| `Frame #1` | `Frame #1` | `Leaf: before yield break` |
| `Frame #1` | `Frame #2` | `Nested: after LeafEnumerator` |
| `Frame #1` | `Frame #2` | `Nested: call NullEnumerator` |
| `Frame #1` | `Frame #2` | `Null: before yield return null` |
| `Frame #2` | `Frame #3` | `Null: after yield return null` |
| `Frame #2` | `Frame #3` | `Nested: after NullEnumerator` |
| `Frame #2` | `Frame #3` | `Nested: call ConditionalEnumerator(false)` |
| `Frame #2` | `Frame #4` | `Nested: after ConditionalEnumerator(false)` |
| `Frame #2` | `Frame #4` | `Nested: call ConditionalEnumerator(true)` |
| `Frame #2` | `Frame #4` | `Conditional: before yield return null` |
| `Frame #3` | `Frame #5` | `Conditional: after yield return null` |
| `Frame #3` | `Frame #5` | `Nested: after ConditionalEnumerator(true)` |
| `Frame #3` | `Frame #5` | `Nested: exit` |
| `Frame #3` | `Frame #5` | `Root: after nested` |

Frame numbers are relative to the scenario start.

In processor mode a nested `IEnumerator` advances in the same `Move`: `LeafEnumerator` (`yield break`) and `ConditionalEnumerator(false)` take no frame. A Unity coroutine moves to the next frame on every `yield return <IEnumerator>`, even when the nested enumerator completes immediately. The explicit `yield return null` in `ConditionalEnumerator(true)` adds a frame in both modes, so the total is 3 frames for processor versus 5 for Unity.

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

`StartProcess` performs the first step immediately. Every overload accepts an optional `Action<Exception> onException` to handle failures without `IDefaultExceptionLogger`.

## Installation

Use **Window > Package Manager > + > Add package from git URL...** with a pinned version:

```text
https://github.com/saigor33/Frameworks.Processor.git?path=Frameworks/com.saigor33.processor#v2.1.1
```

## Repository layout

```text
Frameworks.Processor/
├── Frameworks/
│   ├── com.saigor33.processor/
│   │   ├── Process/
│   │   ├── ProcessHandler/
│   │   ├── Processors/
│   │   ├── UpdateProcessorDriver.cs
│   │   ├── saigor33.Processor.asmdef
│   │   ├── package.json
│   │   ├── README.md / README.ru.md
│   │   ├── CHANGELOG.md / CHANGELOG.ru.md
│   │   └── LICENSE.md
│   └── com.saigor33.processor.tests/
│       └── Tests/Editor/
├── Demo/
│   ├── Assets/
│   ├── Packages/
│   └── ProjectSettings/
├── README.md / README.ru.md
├── AGENTS.md
└── LICENSE
```

## Documentation

- [Package documentation (English)](Frameworks/com.saigor33.processor/README.md)
- [Документация пакета (русский)](Frameworks/com.saigor33.processor/README.ru.md)
- [Changelog](Frameworks/com.saigor33.processor/CHANGELOG.md)
- [История изменений](Frameworks/com.saigor33.processor/CHANGELOG.ru.md)
- [Package internals](Frameworks/com.saigor33.processor/Agents.md)
- [Agent guidance](AGENTS.md)

## License

MIT. See [LICENSE](LICENSE).
