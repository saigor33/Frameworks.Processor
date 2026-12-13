# Processor

**Детерминированный планировщик корутин для Unity — явные шаги, безопасная отмена и тесты без сцен. Без зависимости от `UnityEngine` в runtime-сборке.**

[![Unity 2021.3+](https://img.shields.io/badge/Unity-2021.3%2B-black?logo=unity)](Frameworks/com.saigor33.processor/README.ru.md#требования)
[![UPM](https://img.shields.io/badge/UPM-com.saigor33.processor-blue)](#установка)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)
[![Release](https://img.shields.io/github/v/tag/saigor33/Frameworks.Processor?label=release)](https://github.com/saigor33/Frameworks.Processor/releases)

[English](README.md) · Русский

> **Это обзорная документация:** идея, отличие от Unity coroutines и быстрый старт. Полная документация, справочник API, гарантии и ограничения — в [документации пакета](Frameworks/com.saigor33.processor/README.ru.md).

## Зачем нужен Processor?

Корутины Unity хорошо выстраивают последовательности, но сама корутина не хранит явное состояние, результат или объект ошибки. Остановка не гарантирует выполнение `finally`/`using`, исключения обрабатывает Unity, а поведение, зависящее от кадров, сложно воспроизвести в тестах.

Processor превращает корутину в явный объект с шагом, которым управляете вы:

- один `Move()` за `Update()`;
- явное состояние: `WaitNextMove`, `Moving`, `Finishing`, `Finished`;
- сохранённая ошибка и исключение;
- гарантированная очистка через `Dispose`;
- EditMode-тесты без сцен и ожидания кадров;
- нет зависимости от `UnityEngine` в runtime-сборке.

Подходит для геймплейных последовательностей, диалогов, обучения, загрузки, AI и любой логики на корутинах, которой нужны детерминированные тесты и безопасная отмена.

Это не замена корутинам Unity для работы со временем и не многопоточность: здесь нет `WaitForSeconds`, а `ParallelProcessor` — кооперативное чередование в главном потоке.

## Как это работает

- Процесс — обычный `IEnumerator`, а не корутина Unity.
- `SerialProcessor` выполняет процессы по очереди; `ParallelProcessor` продвигает каждый активный процесс один раз за `Update()`.
- Шаг — это `Move()`, его вызывает `UpdateProcessorDriver.Update()`.
- `StartProcess` выполняет первый шаг сразу.

```csharp
serial.StartProcess(() => MyProcess()); // первый шаг сразу
driver.Update();                        // дальше — по одному Move за Update
```

Вложенные `IEnumerator` добавляются в стек и продвигаются в том же `Move()`, поэтому новый шаг начинает только `yield return null`. Код пакета не обращается к `UnityEngine`.

## Отличия от Unity coroutine

- **Управление шагом** — `Move()` вызываете вы; корутины продвигает планировщик Unity.
- **Без лишних границ кадров** — вложенный `IEnumerator` и `yield break` выполняются в том же `Move()`; новый шаг начинает только `yield return null`. Unity возобновляет корутину на следующем кадре после любого `yield`.
- **Исключения** — ловятся на границе процесса для всей цепочки вложенных энумераторов, сохраняются в `exception` и передаются в `onException` или логгер.
- **Стек ошибки** — обычный stack trace дополняется цепочкой активных энумераторов в `exception.Data["FullProcessStackTrace"]`.
- **`finally` / `using`** — гарантированы при отмене, abort и ошибке; исключения из `finally` агрегируются.
- **Отмена** — `IProcessHandler.RequestCancel()`, `ICancellationToken` и кооперативный abort.
- **Время жизни** — процесс не привязан к `MonoBehaviour`: работает, пока драйвер вызывает `Update()`, и переживает деактивацию; завершается при завершении, ошибке, отмене или деинициализации.
- **Состояние** — `state`, `isFailed`, `exception` и очередь вместо handle `Coroutine`.
- **Тесты** — детерминированные EditMode-тесты без сцен и ожидания кадров.

Полная таблица — в [документации пакета](Frameworks/com.saigor33.processor/README.ru.md#отличия-от-unity-coroutine).

## Пример: разбиение по кадрам

Demo (`Demo/Assets/Scripts/FrameDifferenceExample.cs`) запускает одни и те же пять энумераторов как процесс и как корутину Unity:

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

| Processor | Unity coroutine | Сообщение лога |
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

Номера кадров приведены относительно запуска сценария.

В processor-режиме вложенный `IEnumerator` продвигается в том же `Move`: `LeafEnumerator` (`yield break`) и `ConditionalEnumerator(false)` не стоят кадра. Unity coroutine переходит на следующий кадр на каждом `yield return <IEnumerator>`, даже если вложенный энумератор завершается сразу. Явный `yield return null` в `ConditionalEnumerator(true)` добавляет кадр в обоих режимах, поэтому итог — 3 кадра у processor против 5 у Unity.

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

`StartProcess` выполняет первый шаг сразу. Во все перегрузки можно передать `Action<Exception> onException`, чтобы обработать ошибку без `IDefaultExceptionLogger`.

## Установка

Используйте **Window > Package Manager > + > Add package from git URL...** с зафиксированной версией:

```text
https://github.com/saigor33/Frameworks.Processor.git?path=Frameworks/com.saigor33.processor#v2.1.0
```

## Структура репозитория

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

## Документация

- [Документация пакета (русский)](Frameworks/com.saigor33.processor/README.ru.md)
- [Package documentation (English)](Frameworks/com.saigor33.processor/README.md)
- [История изменений](Frameworks/com.saigor33.processor/CHANGELOG.ru.md)
- [Changelog (English)](Frameworks/com.saigor33.processor/CHANGELOG.md)
- [Внутреннее устройство пакета](Frameworks/com.saigor33.processor/Agents.md)
- [Правила для агентов](AGENTS.md)

## Лицензия

MIT. См. [LICENSE](LICENSE).
