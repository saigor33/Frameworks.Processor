# Frameworks.Processor

Детерминированный планировщик корутин на `IEnumerator` для Unity. Одна корутина называется **process**. Процессы запускаются на `SerialProcessor` или `ParallelProcessor`, а продвижением занимается `UpdateProcessorDriver`.

## Возможности

- Вложенные `IEnumerator` без ограничения глубины.
- Два режима выполнения:
  - `SerialProcessor` — строгая очередь, следующий процесс стартует только после завершения предыдущего;
  - `ParallelProcessor` — каждый активный процесс делает по одному шагу за `Update`.
- Явное состояние процесса: `WaitNextMove`, `Moving`, `Finishing`, `Finished`.
- Проверка результата: `isFailed`, `exception`.
- Отмена через `IProcessHandler.RequestCancel()` и `ICancellationToken`.
- Кооперативный abort через `IProcessAborter.ThrowAbortException()`.
- Гарантированное выполнение `finally`/`using` при отмене, abort и ошибке.
- Агрегация исключений, выброшенных из `finally`.
- Полный стек активных энумераторов в `exception.Data["FullProcessStackTrace"]`.
- Детерминированные EditMode-тесты без сцен и ожидания кадров.

## Структура репозитория

```
Frameworks.Processor/
├── Frameworks/
│   ├── com.saigor33.frameworks.processor/
│   │   ├── package.json
│   │   ├── Agents.md
│   │   ├── saigor33.Frameworks.Processor.asmdef
│   │   ├── ProcessHandler/
│   │   ├── Process/
│   │   └── Processors/
│   └── com.saigor33.frameworks.processor.tests/
│       ├── package.json
│       └── Tests/Editor/
├── Demo/
│   ├── Assets/
│   ├── Packages/
│   └── ProjectSettings/
├── README.md
└── .gitignore
```

- `Frameworks/com.saigor33.frameworks.processor` — runtime-пакет, единственный источник кода процессов.
- `Frameworks/com.saigor33.frameworks.processor.tests` — отдельный UPM-пакет с EditMode-тестами.
- `Demo` — Unity-проект с примерами.
- Подробности внутреннего устройства и отличий от Unity coroutine — в [`Agents.md`](Frameworks/com.saigor33.frameworks.processor/Agents.md).

## Требования

- Unity 6000.3 или новее.
- Unity Test Framework для запуска тестов.
- Runtime-пакет не использует `UnityEngine`; код пакета — чистый C#.

## Установка

### Через Git URL

Добавьте в `Packages/manifest.json` проекта-потребителя:

```json
{
  "dependencies": {
    "com.saigor33.frameworks.processor": "https://github.com/saigor33/Frameworks.Processor.git?path=/Frameworks/com.saigor33.frameworks.processor"
  }
}
```

Тестовый пакет нужен только при разработке:

```json
{
  "dependencies": {
    "com.saigor33.frameworks.processor": "https://github.com/saigor33/Frameworks.Processor.git?path=/Frameworks/com.saigor33.frameworks.processor",
    "com.saigor33.frameworks.processor.tests": "https://github.com/saigor33/Frameworks.Processor.git?path=/Frameworks/com.saigor33.frameworks.processor.tests"
  },
  "testables": [
    "com.saigor33.frameworks.processor.tests"
  ]
}
```

### Локально

В `Demo/Packages/manifest.json` пакеты подключены относительными путями:

```json
"com.saigor33.frameworks.processor": "file:../../Frameworks/com.saigor33.frameworks.processor",
"com.saigor33.frameworks.processor.tests": "file:../../Frameworks/com.saigor33.frameworks.processor.tests"
```

Пути `file:` в Unity считаются от папки `Packages` проекта.

## Быстрый старт

```csharp
using System;
using System.Collections;
using Frameworks.Processor;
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

| | Unity coroutine | Frameworks.Processor |
|---|---|---|
| Драйвер | планировщик Unity | `UpdateProcessorDriver.Update()` вручную |
| Единица выполнения | корутина `MonoBehaviour` | процесс на `SerialProcessor`/`ParallelProcessor` |
| Старт | `StartCoroutine` | `processor.StartProcess()`; первый шаг сразу |
| Ожидание | `null`, `WaitForSeconds`, `WaitForFixedUpdate`, `AsyncOperation`, `CustomYieldInstruction` | только `null` (следующий `Move`) и вложенный `IEnumerator` |
| `IEnumerable` | не используется | запрещён с `UnsupportedIEnumerableYieldReturnTypeException` |
| Планирование | кадры, время, `Time.timeScale` | один `Move` за `Update`; serial — очередь, parallel — чередование |
| Исключения | Unity логирует и останавливает корутину; снаружи не поймать | ловятся на границе процесса, сохраняются в `exception`, логируются или передаются в `onException` |
| Стек ошибки | только stack trace исключения | плюс стек активных энумераторов |
| `finally` при остановке | не гарантируется (`StopCoroutine` может не диспозить итератор) | гарантируется через `Dispose` |
| Ошибки в `finally` | обычно теряются в логе Unity | агрегируются с исходной ошибкой |
| Отмена | `StopCoroutine`/`StopAllCoroutines` | `RequestCancel`, `ICancellationToken`, abort |
| Состояние | только handle `Coroutine` | `state`, `isFailed`, `exception`, очередь |
| Тесты | обычно PlayMode | детерминированные EditMode-тесты с ручным `Move()` |
| Потоки | главный поток | главный поток, кооперативно |

Главное практическое отличие: здесь вы сами управляете шагом выполнения и получаете явный результат процесса, поэтому поведение воспроизводимо в тестах и не зависит от внутреннего планировщика Unity.

## Ограничения

- Нет `WaitForSeconds`, `WaitUntil`, `WaitWhile`, `AsyncOperation` и `CustomYieldInstruction`. Время можно отсчитывать вручную по шагам процесса.
- Нет многопоточности: всё выполняется в главном потоке.
- Долгий шаг процесса блокирует остальные процессы и `Update`.
- Нельзя использовать `yield return` внутри `catch`.
- `yield return` объекта, реализующего `IEnumerable`, запрещён; вкладывайте только `IEnumerator`-методы.
- Пользователь работает только с `IProcessHandler`; жизненным циклом процесса управляет процессор.
- Через `IProcessHandler` свойства `isFailed` и `exception` доступны только после `Finished`; до этого они бросают исключение.

## Тесты

Тесты находятся в отдельном пакете `com.saigor33.frameworks.processor.tests` и подключены в Demo через `testables`. Они EditMode и не требуют сцен.

Запуск из Unity: `Window > General > Test Runner > EditMode > Run All`.

Запуск из командной строки:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.3f1\Editor\Unity.exe" `
  -batchmode -nographics `
  -projectPath "C:\MyFolder\Projects\Frameworks.Processor\Demo" `
  -runTests -testPlatform EditMode `
  -testResults "C:\MyFolder\Projects\Frameworks.Processor\TestResults\editmode.xml" `
  -logFile "C:\MyFolder\Projects\Frameworks.Processor\TestResults\editmode.log"
```

Путь к Unity и версию при необходимости замените. Результаты пишутся в `TestResults/` (папка исключена из Git).

Покрыто:

- переходы состояний и вложенность энумераторов;
- проверка типов `yield return`;
- `try/catch/finally`, `Finishing`, порядок dispose и агрегация ошибок;
- повторная отмена из `finally` без рекурсии;
- отмена до старта, во время `Move` и после завершения через `IProcessHandler`;
- abort с `finally` и без;
- serial/parallel планирование и удаление завершённых процессов;
- жизненный цикл wrapper, `Deinitialize`, драйверы;
- логгер, `onException` и полный стек процесса.

## Demo

1. Откройте сцену `Demo/Assets/Scenes/Client.Frameworks.Processor.unity`.
2. Войдите в Play mode.
3. В левом верхнем углу появится OnGUI-панель:
   - переключатель режима `Processor` / `Unity coroutine`;
   - кнопки `Serial`, `Parallel`, `Exception`, `Abort`, `Cancel`;
   - кнопки `Frames: no skip`, `Frames: skip`.
4. В режиме `Processor` сценарии продвигаются в `DemoRunner.Update()`: один `Move` за кадр. В режиме `Unity coroutine` те же энумераторы запускаются через `StartCoroutine`.
5. Все сообщения Demo пишутся в формате `Frame #{Time.frameCount}:{message}`.

Контекстные меню компонента `DemoRunner` (`Run Serial Scenario`, `Run Parallel Scenario`, ...) тоже доступны. В Edit mode они автоматически прокручивают processor-сценарии на 20 шагов; frame-пример и coroutine-режим требуют Play mode.

### Разница кадров: Processor vs Unity coroutine

Пример использует три энумератора:

```csharp
IEnumerator RootEnumerator(bool skipFrame)
{
    DemoLog.Log($"[Frames] Root: before nested (skipFrame={skipFrame})");
    yield return NestedEnumerator(skipFrame);
    DemoLog.Log("[Frames] Root: after nested");
}

IEnumerator NestedEnumerator(bool skipFrame)
{
    DemoLog.Log("[Frames] Nested: before leaf");
    yield return LeafEnumerator();
    DemoLog.Log("[Frames] Nested: after leaf");

    if (skipFrame)
    {
        DemoLog.Log("[Frames] Nested: before yield return null");
        yield return null;
        DemoLog.Log("[Frames] Nested: after yield return null");
    }

    DemoLog.Log("[Frames] Nested: exit");
}

IEnumerator LeafEnumerator()
{
    DemoLog.Log("[Frames] Leaf: yield break");
    yield break;
}
```

Запуск с `skipFrame = false`:

| Processor | Unity coroutine |
|---|---|
| `Frame #1:[Frames] Root: before nested (skipFrame=False)` | `Frame #1:[Frames] Root: before nested (skipFrame=False)` |
| `Frame #1:[Frames] Nested: before leaf` | `Frame #1:[Frames] Nested: before leaf` |
| `Frame #1:[Frames] Leaf: yield break` | `Frame #1:[Frames] Leaf: yield break` |
| `Frame #1:[Frames] Nested: after leaf` | `Frame #2:[Frames] Nested: after leaf` |
| `Frame #1:[Frames] Nested: exit` | `Frame #2:[Frames] Nested: exit` |
| `Frame #1:[Frames] Root: after nested` | `Frame #2:[Frames] Root: after nested` |

Запуск с `skipFrame = true`:

| Processor | Unity coroutine |
|---|---|
| `Frame #1:[Frames] Root: before nested (skipFrame=True)` | `Frame #1:[Frames] Root: before nested (skipFrame=True)` |
| `Frame #1:[Frames] Nested: before leaf` | `Frame #1:[Frames] Nested: before leaf` |
| `Frame #1:[Frames] Leaf: yield break` | `Frame #1:[Frames] Leaf: yield break` |
| `Frame #1:[Frames] Nested: after leaf` | `Frame #2:[Frames] Nested: after leaf` |
| `Frame #1:[Frames] Nested: before yield return null` | `Frame #2:[Frames] Nested: before yield return null` |
| `Frame #2:[Frames] Nested: after yield return null` | `Frame #3:[Frames] Nested: after yield return null` |
| `Frame #2:[Frames] Nested: exit` | `Frame #3:[Frames] Nested: exit` |
| `Frame #2:[Frames] Root: after nested` | `Frame #3:[Frames] Root: after nested` |

Номера кадров приведены относительно запуска сценария.

В processor-режиме вложенный `IEnumerator` продвигается в том же `Move`, поэтому цепочка `Root → Nested → Leaf` при `skipFrame = false` завершается за один кадр. Unity coroutine переходит на следующий кадр на `yield return <IEnumerator>` даже для `LeafEnumerator`, который сразу делает `yield break`. При `skipFrame = true` явный `yield return null` добавляет ещё один кадр: processor тратит два кадра, Unity — три.

## Разработка

- Runtime-код меняется только в `Frameworks/com.saigor33.frameworks.processor`.
- Тесты — только в `Frameworks/com.saigor33.frameworks.processor.tests`.
- Demo не содержит runtime-кода и не должен использоваться как источник пакета.
- При переносе файлов сохраняйте `.meta` через `git mv`.
- Новые asmdef-ссылки указывайте по имени сборки: `saigor33.Frameworks.Processor`.
- Стиль сообщений коммитов: `Frameworks.Processor: <краткое описание>`.
- Внутренние инварианты и правила для агентов описаны в [`Agents.md`](Frameworks/com.saigor33.frameworks.processor/Agents.md).
