# PVNext Automated Test Workbench

PVNext is a new Windows 10/11 x64 upper-computer application built with C#, .NET 10, Avalonia and MVVM. It is independent from the recovered PV2700 codebase and has no DevExpress dependency.

## Implemented vertical slice

- Engineer and operator interfaces with role-based capability checks.
- Runtime Simplified Chinese and English switching with persisted preference.
- Simulator, TCP SCPI and NI-VISA USB/GPIB sessions behind one interface.
- Manual SCPI console and 10 Hz bounded live chart.
- JSON-backed visual sequence editor.
- Connect, write, query, delay, wait, range assertion, loop and marker steps.
- Cancellation-aware test engine with PASS/FAIL/FAULTED states.
- SQLite run history, UTF-8 CSV export and PDF test reports.
- xUnit simulator, protocol, persistence and report tests.
- Self-contained win-x64 publishing and Inno Setup definition.

## Open in VS Code

```powershell
cd D:\ITECH\PVNext
code .
```

Install the extensions recommended by VS Code. Then use `Terminal > Run Task`:

- `PVNext: Build`
- `PVNext: Test`
- `PVNext: Run Simulator UI`
- `PVNext: Publish win-x64`
- `PVNext: Open Design Studio`

The project uses its own SDK at `.dotnet\dotnet.exe`, so Visual Studio is not required.

## Command-line verification

```powershell
.\.dotnet\dotnet.exe build PVNext.sln
.\.dotnet\dotnet.exe test PVNext.sln
pwsh -NoProfile -File .\scripts\run-ui-smoke.ps1
pwsh -NoProfile -File .\scripts\publish.ps1
```

## Runtime data

User data is stored under `%LOCALAPPDATA%\ITECH\PVNext`:

- `data\pvnext.db`
- `plans\default-plan.json`
- `reports\*.csv` and `*.pdf`
- `logs\pvnext-*.log`

The default connection is the built-in simulator. NI-VISA operation requires a separately installed and licensed NI-VISA runtime and a resource visible in NI MAX.

Open Design is used only for visual prototyping and design handoff. The production application remains Avalonia. See [Open Design workflow](docs/open-design-workflow.md) and the repository [design contract](DESIGN.md).

See [architecture](docs/architecture.md), [SCPI contract](docs/protocol-scpi.md), [test-plan format](docs/test-plan-format.md), and [UI rules](docs/ui-guidelines.md).
