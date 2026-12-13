# saigor33.Processor — package notes

This document describes the runtime package internals and behavior. The repository `README.md` has the overview and repository layout; this package `README.md` has installation and the API reference; `AGENTS.md` has test instructions.

## What it is

`saigor33.Processor` is a deterministic coroutine scheduler for Unity built on `IEnumerator`. One coroutine is a `Process`. A process is advanced explicitly by `Move()` and can be executed by:

- `SerialProcessor` — one process at a time, strict queue order;
- `ParallelProcessor` — cooperative interleaving, one `Move()` per active process per update.

The package does not use Unity coroutines, `Coroutine`, `YieldInstruction`, or `MonoBehaviour` internally. It has no Unity runtime dependencies and does not reference `UnityEngine`.

## Core types

| Type | Role |
|---|---|
| `Process` | Internal type. Owns a stack of enumerators, catches errors, stores the result, exposes `state`, `isFailed`, `exception`, `Move()`. |
| `ProcessState` | `WaitNextMove`, `Moving`, `Finishing`, `Finished`. |
| `BaseProcessor` | Processor contract: internal `StartProcess` (with optional `onException`), `Update`, internal `RequestCancelProcess(Process)`. |
| `ProcessFactory` | Creates a `Process` with a fresh `ProcessAborter` and `CancellationToken`. |
| `SerialProcessor` | FIFO queue; only the first process is moved. |
| `ParallelProcessor` | Linked list of active processes; each is moved once per update. |
| `BaseProcessorWrapper<T>` | Public lifecycle wrapper: `StartProcess` (with optional `onException`), `Deinitialize`, `isDeinitialized`. |
| `ProcessorsFactory` | Creates wrappers and registers them in update drivers. |
| `UpdateProcessorDriver<T>` | Calls `Update()` on registered wrappers in registration order. |
| `IProcessHandler` | Public handle returned by wrappers: state, failure info, `RequestCancel()`. |

Every `StartProcess` overload accepts an optional `Action<Exception> onException`. When it is provided, process failures go there instead of `IDefaultExceptionLogger`; if it throws, `ExternalErrorHandlingException` is passed to the logger.

## Enumeration model

`Process` keeps `Stack<IEnumerator>`. The root enumerator is pushed in the constructor.

One `Move()` behaves as follows:

1. `state` changes from `WaitNextMove` to `Moving`; moving a finished, finishing, or already moving process throws.
2. `MoveInternal()` takes the top enumerator and calls `MoveNext()`.
3. If it returns `false`, the enumerator is popped. If the stack becomes empty, the process finishes.
4. If it returns `true`, `Current` is inspected:
   - `null` — the process stops for this `Move` and waits for the next one;
   - `IEnumerator` — it is pushed and advanced **in the same `Move()`**;
   - `IEnumerable` — rejected with `UnsupportedIEnumerableYieldReturnTypeException`; the check must come before `IEnumerator` because some collections implement both;
   - anything else — `UnhandledYieldReturnTypeException`.
5. After `MoveInternal()` returns, cancellation requested during the move is applied. If the stack is empty, the process finishes normally.

`StartProcess` performs the first `Move()` immediately. It does not wait for the next update.

`BaseProcessorWrapper` wraps the user enumerator factory in a small iterator:

```csharp
yield return enumeratorFunc();
```

This is deliberate. Invoking a non-iterator method that returns `IEnumerator` can execute code or throw before a `Process` exists. The wrapper defers that invocation until the first `Move()`, inside the process exception boundary. Without this wrapper, a user factory that throws immediately would bypass `Process` error handling.

## Serial processor

- `StartProcess` creates a process and appends it to the queue.
- If the queue was empty, the first `Move()` runs immediately.
- `Update()` advances only the head process.
- When the head finishes, it is removed and the loop continues, so the next process can start in the same `Update()`.
- A process that finishes in its first `Move()` is never queued.
- A `Finished` process must never be present in the queue. `Update()` calls `Move()` and lets it throw; this is an invariant violation, not a recoverable state.
- Cancel queue-owned processes through `IProcessHandler.RequestCancel()`.
- `RequestCancelAllProcesses` cancels the first process, then requires every queued process to finish synchronously; otherwise it throws. It captures the next linked-list node before removing the current one because `LinkedListNode` invalidates its links after removal.

## Parallel processor

- `StartProcess` creates a process, performs the first `Move()`, and queues it only if it is not finished.
- `Update()` visits every active process once, in insertion order, and removes it after it finishes.
- A `Finished` process must never be present at the start of a visit; `Update()` calls `Move()` and lets it throw.
- `RequestCancelAllProcesses` removes canceled nodes from the queue.
- A long or blocking step in one process delays the others; there is no time slicing inside a step.
- Cancellation of one process does not affect the rest.

## Exceptions and finally

`Process.Move()` is the only exception boundary:

1. Any exception from any nested enumerator is caught there.
2. The process enters `Finishing`; `HandleInterruption` calls `HandleDisposeEnumerators`.
3. All enumerators currently on the stack are disposed from innermost to outermost. This runs `finally` and `using` blocks. During disposal `state == Finishing`; it becomes `Finished` only after disposal completes.
4. `ProcessAborter.ProcessAbortException` is special: it is not reported as a failure, nothing is logged, and the process finishes. If disposing during abort throws, that dispose error becomes the process failure.
5. For normal failures, the original exception gets `Data["FullProcessStackTrace"]`, which contains the exception stack trace plus the current enumerator stack.
6. If disposal succeeds, the original exception is stored. If disposal fails, the result is `AggregateException(original, DisposeEnumeratorsException)`.
7. `DisposeEnumeratorsException` aggregates one or more exceptions thrown by `finally`.
8. The result is reported to `onException` if provided, otherwise to `IDefaultExceptionLogger`. If `onException` itself throws, `ExternalErrorHandlingException` is sent to the logger and the original process exception is preserved.

Normal iterator completion runs `finally` in the generated state machine. Explicit disposal is required only when the process is interrupted before completion.

`yield return` is illegal inside a C# `catch` block. Put the yield after the `try/catch`.

## Cancellation

`Process.RequestCancel()`:

- `Finished` or `Finishing` — no-op; the cached failure must not be erased and reentrant cancellation from `finally` must not recurse;
- `Moving` — sets `ICancellationToken.isCancelRequested`; cancellation is applied at the end of the current `Move()`;
- `WaitNextMove` — enters `Finishing`, disposes enumerators, then enters `Finished`.

`Process.RequestCancel()` and `RequestCancelProcess(Process)` are internal. Public cancellation goes through `IProcessHandler.RequestCancel()`, which routes to the owning processor, so the process is also removed from the queue. This is the only supported way to cancel a process from outside the package.

`Deinitialize()` cancels all processes and prevents new starts. The update driver removes a deinitialized processor on its next `Update()`.

## Difference from Unity coroutines

| | Unity coroutine | saigor33.Processor |
|---|---|---|
| Driver | Unity coroutine scheduler | explicit `UpdateProcessorDriver.Update()` |
| Start | `StartCoroutine` | `StartProcess`; first step runs immediately |
| Wait | `null`, `WaitForSeconds`, `WaitForFixedUpdate`, `AsyncOperation`, `CustomYieldInstruction` | `null` only (next `Move`) |
| Nesting | Unity coroutine object or `IEnumerator` | any `IEnumerator`; pushed synchronously |
| `IEnumerable` | not part of the model | explicitly rejected |
| Scheduling | engine frames and time scale | deterministic `Move` count |
| Exceptions | logged by Unity; coroutine stops; caller cannot catch | caught at process boundary, stored, reported, enumerator stack recorded |
| `finally` on stop | not guaranteed | guaranteed through `Dispose` on cancel, abort and failure |
| `finally` errors | normally only visible in console | aggregated with the original exception |
| Cancellation | `StopCoroutine`, `StopAllCoroutines` | `IProcessHandler.RequestCancel`, token, abort |
| Introspection | `Coroutine` handle | state, failure, exception, queue |
| Threading | main thread | main thread, cooperative |
| Tests | typically PlayMode | EditMode with manual `Move()` |

The main difference is control: the package exposes each step and each result, so behavior is reproducible in unit tests and does not depend on Unity's internal coroutine scheduling.

## Limitations

- No time-based or engine-yield instructions; implement waits by yielding `null` and counting steps.
- Main thread only; `ParallelProcessor` is cooperative, not multithreaded.
- One process step cannot be preempted.
- No `yield` in `catch`.
- Only `null` and `IEnumerator` are accepted from `yield return`.
- A process is not `IDisposable`; the owning processor controls its lifetime, and consumers use `IProcessHandler`.
- `isFailed` and `exception` throw until the process reaches `Finished`.
