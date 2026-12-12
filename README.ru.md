# Processor

**Детерминированный планировщик корутин для Unity — явные шаги, безопасная отмена и тесты без сцен. Без зависимости от `UnityEngine` в runtime-сборке.**

[![Unity 2021.3+](https://img.shields.io/badge/Unity-2021.3%2B-black?logo=unity)](#совместимость)
[![UPM](https://img.shields.io/badge/UPM-com.saigor33.processor-blue)](#установка)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)
[![Release](https://img.shields.io/github/v/tag/saigor33/Frameworks.Processor?label=release)](https://github.com/saigor33/Frameworks.Processor/releases)

[English](README.md) · Русский

## Зачем нужен Processor?

Корутины Unity хорошо выстраивают последовательности, но сама корутина не хранит явное состояние, результат или объект ошибки. Остановка не гарантирует выполнение `finally`/`using`, исключения обрабатывает Unity, а поведение, зависящее от кадров, сложно воспроизвести в тестах.

Processor превращает корутину в явный объект с шагом, которым управляете вы:

- один `Move()` за `Update()`;
- явное состояние: `WaitNextMove`, `Moving`, `Finishing`, `Finished`;
- сохранённая ошибка и исключение;
- гарантированная очистка через `Dispose`;
- EditMode-тесты без сцен и ожидания кадров.

Подходит для геймплейных последовательностей, диалогов, обучения, загрузки, AI и любой логики на корутинах, которой нужны детерминированные тесты и безопасная отмена.

Это не замена корутинам Unity для работы со временем и не многопоточность: здесь нет `WaitForSeconds`, а `ParallelProcessor` — кооперативное чередование в главном потоке.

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
- Нет зависимости от `UnityEngine` в runtime-сборке.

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

## Установка

Добавьте пакет в `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.saigor33.processor": "https://github.com/saigor33/Frameworks.Processor.git?path=Frameworks/com.saigor33.processor"
  }
}
```

Чтобы зафиксировать версию, добавьте ревизию после пути:

```text
https://github.com/saigor33/Frameworks.Processor.git?path=Frameworks/com.saigor33.processor#v2.1.0
```

Также можно использовать **Window > Package Manager > + > Add package from git URL...** с тем же URL.

Тестовый пакет нужен только при разработке:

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

## API кратко

| API | Назначение |
|---|---|
| `Process` | Внутренний тип одного процесса: стек `IEnumerator`, `Move()`, `state`, `isFailed`, `exception`. |
| `ProcessState` | `WaitNextMove`, `Moving`, `Finishing`, `Finished`. |
| `IProcessHandler` | Публичный handle: состояние, ошибка, `RequestCancel()`. |
| `IProcessAborter` | `ThrowAbortException()` — кооперативная остановка без статуса ошибки. |
| `ICancellationToken` | Флаг `isCancelRequested` для проверок внутри процесса. |
| `SerialProcessor` | Строгая очередь процессов. |
| `ParallelProcessor` | Список активных процессов, по одному шагу на `Update`. |
| `SerialProcessorWrapper` / `ParallelProcessorWrapper` | Публичная обёртка процессора: `StartProcess`, `Deinitialize`, `isDeinitialized`. |
| `UpdateProcessorDriver<TProcessor>` | Вызывает `Update()` у зарегистрированных процессоров. |
| `ProcessFactory` | Внутренняя фабрика процессов с aborter, cancellation token и `onException`. |
| `ProcessorsFactory` | Создаёт и регистрирует serial/parallel процессоры. |
| `IDefaultExceptionLogger` | Логгер ошибок процесса по умолчанию. |

## Гарантии

- `StartProcess` выполняет первый шаг сразу; дальнейшие шаги происходят только при `Update()` соответствующего драйвера.
- `SerialProcessor` продвигает только первый процесс. `ParallelProcessor` продвигает каждый активный процесс один раз за `Update()`.
- `finally` и `using` выполняются при нормальном завершении, ошибке, отмене и abort.
- Исключения из любого вложенного энумератора ловятся на границе процесса. Исходная ошибка сохраняется, ошибки из `finally` агрегируются.
- Отмена через `IProcessHandler` удаляет процесс из его процессора.
- `isFailed` и `exception` доступны только после перехода процесса в `Finished`.
- Всё выполняется в главном потоке; шаги процессов кооперативные.

## Структура репозитория

Пакеты репозитория лежат в папке `Frameworks/`:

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

## Документация

- [Документация пакета (русский)](Frameworks/com.saigor33.processor/README.ru.md)
- [Package documentation (English)](Frameworks/com.saigor33.processor/README.md)
- [История изменений](Frameworks/com.saigor33.processor/CHANGELOG.ru.md)
- [Changelog (English)](Frameworks/com.saigor33.processor/CHANGELOG.md)
- [Внутреннее устройство пакета](Frameworks/com.saigor33.processor/Agents.md)
- [Правила для агентов](AGENTS.md)

## Demo

1. Откройте сцену `Demo/Assets/Scenes/Client.Processor.unity`.
2. Войдите в Play mode.
3. В OnGUI-панели переключайте режимы `Processor` / `Unity coroutine` и запускайте сценарии `Serial`, `Parallel`, `Exception`, `Abort`, `Cancel`, `Frames`.

В Edit mode действия `DemoContextMenu` прокручивают processor-сценарии на 20 шагов. Frame-пример и режим Unity coroutine требуют Play mode.

## Тесты

В репозитории 53 EditMode-теста в `Frameworks/com.saigor33.processor.tests`. Запуск: `Window > General > Test Runner > EditMode > Run All`.

## Совместимость

- Пакеты поддерживают Unity 2021.3 или новее.
- Demo-проект зафиксирован на Unity 6000.3.3f1.
- Runtime-сборка использует `noEngineReferences: true` и не ссылается на `UnityEngine`.
- Дополнительные пакеты для runtime не нужны. Unity Test Framework 1.4.6 используется только тестовым пакетом.

## Лицензия

MIT. См. [LICENSE](LICENSE).
