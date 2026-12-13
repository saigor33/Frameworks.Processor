# Processor

Детерминированный планировщик корутин на `IEnumerator` для Unity. Одна корутина называется **process**. Процессы выполняются на `SerialProcessor` или `ParallelProcessor`, а продвижением управляет `UpdateProcessorDriver`.

Пакет не использует корутины Unity, `Coroutine`, `YieldInstruction` или `MonoBehaviour` внутри. Runtime-сборка не ссылается на `UnityEngine`.

## Требования

- Unity 2021.3 или новее.
- Unity Test Framework 1.4.6 — только для запуска тестов.
- Runtime-пакет не использует `UnityEngine`; код пакета — чистый C#.

## Структура пакета

```text
Frameworks/com.saigor33.processor/
├── Process/
├── ProcessHandler/
├── Processors/
└── UpdateProcessorDriver.cs
```

## Установка

Добавьте пакет в `Packages/manifest.json` проекта-потребителя:

```json
{
  "dependencies": {
    "com.saigor33.processor": "https://github.com/saigor33/Frameworks.Processor.git?path=Frameworks/com.saigor33.processor"
  }
}
```

Чтобы зафиксировать версию, добавьте ревизию после пути:

```text
https://github.com/saigor33/Frameworks.Processor.git?path=Frameworks/com.saigor33.processor#v2.1.1
```

Также можно использовать **Window > Package Manager > + > Add package from git URL...** с тем же URL.

## Быстрый старт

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

`StartProcess` выполняет первый шаг процесса (у `SerialProcessor` — только если очередь была пуста). Дальше процесс продвигается только вызовами `Update()` у соответствующего драйвера. Во все перегрузки `StartProcess` можно передать `Action<Exception> onException`, чтобы обработать ошибку без `IDefaultExceptionLogger`.

## Основные типы

| Тип | Назначение |
|---|---|
| `Process` | Внутренний тип одного процесса: стек `IEnumerator`, `Move()`, `state`, `isFailed`, `exception`. |
| `ProcessState` | `WaitNextMove`, `Moving`, `Finishing`, `Finished`. `Finishing` — идёт dispose энумераторов. |
| `IProcessHandler` | Публичный handle: состояние, ошибка, `RequestCancel()`. |
| `IProcessAborter` | `ThrowAbortException()` — кооперативная остановка без статуса ошибки. |
| `ICancellationToken` | Флаг `isCancelRequested` для проверок внутри процесса. |
| `SerialProcessor` | Очередь процессов, строгий порядок; отмена через `IProcessHandler`. |
| `ParallelProcessor` | Список активных процессов, по одному шагу на `Update`; отмена через `IProcessHandler`. |
| `SerialProcessorWrapper` / `ParallelProcessorWrapper` | Публичная обёртка процессора: `StartProcess`, `Deinitialize`, `isDeinitialized`. |
| `UpdateProcessorDriver<TProcessor>` | Вызывает `Update()` у зарегистрированных процессоров. |
| `ProcessFactory` | Внутренняя фабрика процессов: создаёт `Process` с aborter, cancellation token и `onException`. |
| `ProcessorsFactory` | Создаёт и регистрирует serial/parallel процессоры. |
| `IDefaultExceptionLogger` | Логгер ошибок процесса по умолчанию. |

## Serial и Parallel

| | `SerialProcessor` | `ParallelProcessor` |
|---|---|---|
| Порядок | строго по очереди | все активные процессы одновременно |
| Шаг за `Update` | только первый процесс | по одному `Move()` каждому процессу |
| Старт следующего | в том же `Update`, где завершился предыдущий | не зависит от других |
| `StartProcess` | первый шаг сразу, если очередь пуста | сразу делает первый шаг |
| Типичное применение | последовательности, диалоги, загрузка | фоновые анимации, AI, таймеры |

Оба процессора работают в главном потоке. `ParallelProcessor` — это кооперативное чередование, а не многопоточность: если один шаг процесса долгий, остальные ждут.

## try/catch/finally

`Move()` процесса (внутренний тип `Process`) является границей обработки исключений:

1. Исключение из любого вложенного энумератора ловится в `Move()`, а не уходит в `Update` Unity.
2. Перед отчётом об ошибке все активные энумераторы диспозятся от внутреннего к внешнему. Это выполняет `finally` и `using`.
3. Если `finally` тоже бросает исключение, исходная ошибка и `DisposeEnumeratorsException` объединяются в `AggregateException`.
4. Если несколько `finally` бросают исключения, они агрегируются внутри `DisposeEnumeratorsException`.
5. Нормальное завершение итератора также выполняет его `finally` — это делает сгенерированный компилятором state machine.
6. Исключение из `onException`-обработчика не теряется: оно оборачивается в `ExternalErrorHandlingException` и передаётся логгеру.
7. Во время dispose состояние процесса — `Finishing`; в `Finished` оно переходит только после освобождения всех энумераторов. Повторный `RequestCancel()` из `finally` видит `Finishing` и ничего не делает.

```csharp
IEnumerator Root()
{
    try
    {
        yield return Inner();
    }
    finally
    {
        // Выполнится при нормальном завершении,
        // при ошибке Inner и при отмене процесса.
        Debug.Log("cleanup");
    }
}

IEnumerator Inner()
{
    yield return null;
    throw new InvalidOperationException("boom");
}
```

После завершения процесса:

```csharp
if (handler.state == ProcessState.Finished && handler.isFailed)
{
    Debug.LogException(handler.exception);
}
```

`yield return` внутри `catch` запрещён самим C#. Если нужно продолжить процесс после перехвата, выполните `yield return` после блока `try/catch`.

## Отмена и abort

### Отмена

Отмена доступна только через handle, который возвращает обёртка:

```csharp
IProcessHandler handler = serialWrapper.StartProcess(() => LongProcess());
handler.RequestCancel();
```

`Process.RequestCancel()` и `RequestCancelProcess(Process)` — внутренние API. Снаружи отменить процесс можно только через `IProcessHandler.RequestCancel()`, поэтому процесс всегда удаляется из очереди своего процессора.

- Если процесс ждёт следующего шага, отмена выполняется сразу: `WaitNextMove → Finishing → Finished`.
- Если процесс сейчас внутри `Move`, выставляется `ICancellationToken.isCancelRequested`, а отмена применяется в конце текущего `Move`.
- Отмена диспозит энумераторы, поэтому `finally` выполняется.
- Отменённый процесс не считается упавшим, если `finally` не бросил исключение.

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
        // Выполнится.
    }
}
```

`ProcessAbortException` — внутренний сигнал: он не попадает в логгер как ошибка и не пишется в консоль. Если `finally` при abort бросит исключение, процесс станет failed.

### Отмена всех процессов

```csharp
serial.Deinitialize();
parallel.Deinitialize();
```

`Deinitialize()` отменяет активные и ожидающие процессы и запрещает новые `StartProcess`. Драйвер убирает деинициализированный процессор при следующем `Update()`.

## Отличия от Unity coroutine

| | Unity coroutine | Processor |
|---|---|---|
| Драйвер | планировщик Unity | `UpdateProcessorDriver.Update()` вручную |
| Единица выполнения | корутина `MonoBehaviour` | процесс на `SerialProcessor`/`ParallelProcessor` |
| Старт | `StartCoroutine` | `processor.StartProcess()`; первый шаг сразу |
| Ожидание | `null`, `WaitForSeconds`, `WaitForFixedUpdate`, `AsyncOperation`, `CustomYieldInstruction` | только `null` (следующий `Move`) и вложенный `IEnumerator` |
| `IEnumerable` | не используется | запрещён с `UnsupportedIEnumerableYieldReturnTypeException` |
| Планирование | кадры, время, `Time.timeScale` | один `Move` за `Update`; serial — очередь, parallel — чередование |
| Границы кадров | минимум один кадр на каждый `yield return`, включая `yield return <IEnumerator>` | новый `Move` только на `yield return null`; вложенные энумераторы и `yield break` выполняются в том же `Move`<sup>1</sup> |
| Исключения | Unity логирует и останавливает корутину; снаружи не поймать | ловятся на границе процесса для всей цепочки вложенных энумераторов, сохраняются в `exception`, логируются или передаются в `onException` |
| Стек ошибки | только stack trace исключения | плюс цепочка активных энумераторов в `exception.Data["FullProcessStackTrace"]`<sup>2</sup> |
| `finally`/`using` при остановке | не гарантируется (`StopCoroutine` может не диспозить итератор) | гарантированная очистка ресурсов через `Dispose` при отмене, abort и ошибке |
| Ошибки в `finally` | обычно теряются в логе Unity | агрегируются с исходной ошибкой |
| Отмена | `StopCoroutine`/`StopAllCoroutines` | `RequestCancel`, `ICancellationToken`, abort |
| Состояние | только handle `Coroutine` | `state`, `isFailed`, `exception`, очередь |
| Время жизни | останавливается при деактивации GameObject или уничтожении `MonoBehaviour` | не привязан к `MonoBehaviour`; работает, пока драйвер вызывает `Update()`, переживает деактивацию, завершается при завершении, ошибке, отмене или `Deinitialize()` |
| Тесты | обычно PlayMode | детерминированные EditMode-тесты с ручным `Move()` |
| Потоки | главный поток | главный поток, кооперативно |

Главное практическое отличие: здесь вы сами управляете шагом выполнения и получаете явный результат процесса, поэтому поведение воспроизводимо в тестах и не зависит от внутреннего планировщика Unity.

<sup>1</sup> Каждый шаг Demo-сценария `Frames` логируется как `Frame #{Time.frameCount}:{message}`. Unity возобновляет корутину на следующем кадре после любого yield, даже если вложенная корутина завершилась сразу.

<sup>2</sup> Обычный stack trace содержит только упавший метод. Полная цепочка всегда лежит в `exception.Data["FullProcessStackTrace"]`; напечатать её должен кастомный `IDefaultExceptionLogger` или обработчик `onException`.

## Ограничения

- Нет `WaitForSeconds`, `WaitUntil`, `WaitWhile`, `AsyncOperation` и `CustomYieldInstruction`. Время можно отсчитывать вручную по шагам процесса.
- Нет многопоточности: всё выполняется в главном потоке.
- Долгий шаг процесса блокирует остальные процессы и `Update`.
- Нельзя использовать `yield return` внутри `catch`.
- `yield return` объекта, реализующего `IEnumerable`, запрещён; вкладывайте только `IEnumerator`-методы.
- Пользователь работает только с `IProcessHandler`; жизненным циклом процесса управляет процессор.
- Через `IProcessHandler` свойства `isFailed` и `exception` доступны только после `Finished`; до этого они бросают исключение.

## Документация

- [История изменений](CHANGELOG.ru.md)
- [Changelog (English)](CHANGELOG.md)

## Лицензия

MIT. См. [LICENSE.md](LICENSE.md).
