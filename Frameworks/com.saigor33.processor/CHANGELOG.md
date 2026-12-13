# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.1.1] - 2026-12-13

### Changed

- Restructured the repository README as an overview: how it works, differences from Unity coroutines, frame-by-frame example, quick start, pinned installation, and repository layout.
- Added frame boundaries and lifetime rows to the coroutine comparison table.
- Clarified that exceptions are caught for the whole nested enumerator chain and that `exception.Data["FullProcessStackTrace"]` holds the full enumerator stack.

## [2.1.0] - 2026-12-12

### Changed

- Lowered the minimum Unity version from 6000.3 to 2021.3.
- Updated the test package to use Unity Test Framework 1.4.6.

## [2.0.0] - 2026-12-12

### Changed

- **Breaking:** renamed the namespace from `Frameworks.Processor` to `saigor33.Processor`.
- **Breaking:** renamed the UPM package from `com.saigor33.frameworks.processor` to `com.saigor33.processor`.
- **Breaking:** renamed the assembly definition from `saigor33.Frameworks.Processor` to `saigor33.Processor`.
- **Breaking:** renamed the test package, test assembly and test namespace to `com.saigor33.processor.tests`, `saigor33.Processor.Tests` and `saigor33.Processor.Tests`.
- Updated the demo namespace and scene to `Client.Processor.Demo` and `Client.Processor.unity`.
- Updated package display names, documentation and exception message prefixes.

## [1.0.0] - 2026-11-30

### Added

- Deterministic `IEnumerator` process scheduler with explicit `Move()` steps.
- `SerialProcessor` and `ParallelProcessor`.
- Nested enumerators without depth limits.
- Explicit process state, failure flag and stored exception.
- Cancellation through `IProcessHandler` and `ICancellationToken`.
- Cooperative abort through `IProcessAborter`.
- Guaranteed `finally`/`using` execution and exception aggregation.
- Full enumerator stack in `exception.Data["FullProcessStackTrace"]`.
- EditMode tests and a demo project.

[2.1.1]: https://github.com/saigor33/Frameworks.Processor/releases/tag/v2.1.1
[2.1.0]: https://github.com/saigor33/Frameworks.Processor/releases/tag/v2.1.0
[2.0.0]: https://github.com/saigor33/Frameworks.Processor/releases/tag/v2.0.0
[1.0.0]: https://github.com/saigor33/Frameworks.Processor/releases/tag/v1.0.0
