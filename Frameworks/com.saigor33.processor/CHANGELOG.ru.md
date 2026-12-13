# История изменений

Все значимые изменения пакета документируются в этом файле.

Формат основан на [Keep a Changelog](https://keepachangelog.com/ru/1.1.0/),
проект следует [семантическому версионированию](https://semver.org/lang/ru/).

## [2.1.1] - 2026-12-13

### Изменено

- README репозитория перестроен как обзор: как это работает, отличия от Unity coroutines, пример разбиения по кадрам, быстрый старт, установка с закреплённой версией и структура репозитория.
- В таблицу отличий добавлены строки о границах кадров и времени жизни.
- Уточнено, что исключения ловятся для всей цепочки вложенных энумераторов, а полный стек лежит в `exception.Data["FullProcessStackTrace"]`.

## [2.1.0] - 2026-12-12

### Изменено

- Минимальная версия Unity понижена с 6000.3 до 2021.3.
- Тестовый пакет переведён на Unity Test Framework 1.4.6.

## [2.0.0] - 2026-12-12

### Изменено

- **Критическое изменение:** пространство имён `Frameworks.Processor` переименовано в `saigor33.Processor`.
- **Критическое изменение:** UPM-пакет `com.saigor33.frameworks.processor` переименован в `com.saigor33.processor`.
- **Критическое изменение:** assembly definition `saigor33.Frameworks.Processor` переименован в `saigor33.Processor`.
- **Критическое изменение:** тестовый пакет, тестовая сборка и пространство имён тестов переименованы в `com.saigor33.processor.tests`, `saigor33.Processor.Tests` и `saigor33.Processor.Tests`.
- Пространство имён и сцена Demo обновлены на `Client.Processor.Demo` и `Client.Processor.unity`.
- Обновлены displayName пакетов, документация и префиксы сообщений исключений.

## [1.0.0] - 2026-11-30

### Добавлено

- Детерминированный планировщик процессов на `IEnumerator` с явными шагами `Move()`.
- `SerialProcessor` и `ParallelProcessor`.
- Вложенные энумераторы без ограничения глубины.
- Явное состояние процесса, флаг ошибки и сохранённое исключение.
- Отмена через `IProcessHandler` и `ICancellationToken`.
- Кооперативный abort через `IProcessAborter`.
- Гарантированное выполнение `finally`/`using` и агрегация исключений.
- Полный стек энумераторов в `exception.Data["FullProcessStackTrace"]`.
- EditMode-тесты и Demo-проект.

[2.1.1]: https://github.com/saigor33/Frameworks.Processor/releases/tag/v2.1.1
[2.1.0]: https://github.com/saigor33/Frameworks.Processor/releases/tag/v2.1.0
[2.0.0]: https://github.com/saigor33/Frameworks.Processor/releases/tag/v2.0.0
[1.0.0]: https://github.com/saigor33/Frameworks.Processor/releases/tag/v1.0.0
