# AGENTS.md

Guidance for AI agents working in this repository.

## Layout

- Runtime package: `Frameworks/com.saigor33.processor`.
- Test package: `Frameworks/com.saigor33.processor.tests`.
- Demo project: `Demo` (Unity 6000.3.3f1). The packages themselves support Unity 2021.3+.
- Package docs: `README.md` / `README.ru.md`, `CHANGELOG.md` / `CHANGELOG.ru.md`, `LICENSE.md` in the package root.
- Package internals: `Frameworks/com.saigor33.processor/Agents.md`.

## Constraints

- Minimum Unity version: **2021.3**.
- The runtime assembly uses `noEngineReferences: true`: do not reference `UnityEngine` from `Frameworks/com.saigor33.processor`.
- Public API names are camelCase. Renaming requires a major version and a CHANGELOG entry.
- Do not edit `.meta` files by hand. Let Unity generate them.
- Keep `README.md` / `README.ru.md` and the package READMEs in sync.

## Workflow

- One logical change per commit.
- User-visible changes go to `CHANGELOG.md` and `CHANGELOG.ru.md`.
- Bump `version` in `package.json` following SemVer and tag releases as `vX.Y.Z`.
- Use Conventional Commits: `feat:`, `fix:`, `docs:`, `chore:`.
- Update the demo and documentation when a public API, namespace, package name or scene path changes.

## Tests

- EditMode tests: `Window > General > Test Runner > EditMode > Run All`.
- Batch mode:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.3f1\Editor\Unity.exe" `
  -batchmode -nographics `
  -projectPath "C:\MyFolder\Projects\Frameworks.Processor\Demo" `
  -runTests -testPlatform EditMode `
  -testResults "C:\MyFolder\Projects\Frameworks.Processor\TestResults\editmode.xml" `
  -logFile "C:\MyFolder\Projects\Frameworks.Processor\TestResults\editmode.log"
```
