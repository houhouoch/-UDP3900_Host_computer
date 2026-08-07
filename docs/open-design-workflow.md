# Open Design workflow

Open Design is connected as a design workspace for PVNext. It is not a runtime dependency of the Avalonia application.

## Start it

From VS Code, run `Terminal > Run Task > PVNext: Open Design Studio`, or from PowerShell:

```powershell
pwsh -NoProfile -File .\scripts\open-design.ps1
```

The installed desktop version is expected at `%LOCALAPPDATA%\Programs\Open Design\Open Design.exe`.

## Use it with Codex

Open Design is registered as the global Codex MCP server named `open-design`. Restart Codex after the first installation so the new MCP tools are loaded.

Recommended flow:

1. Open this repository and read `DESIGN.md` as the PVNext visual contract.
2. In Open Design, create or open the `PVNext UI Design` project.
3. Choose Local Codex when the work should run through the local Codex CLI.
4. Generate one screen or one vertical flow at a time.
5. Review the Preview/Studio result and adjust it visually.
6. Ask Codex to pull the accepted artifact and translate it to Avalonia XAML/MVVM.
7. Build and smoke-test PVNext before accepting the implementation.

Example brief:

```text
Design a 1440x900 Windows automated-test workstation for PVNext.
Follow the repository DESIGN.md exactly. Create engineer mode with a
connection toolbar, voltage/current metrics, a bounded live chart,
test controls, step results, SCPI console and sequence editor. Include
Chinese and English language selection. Deliver a desktop prototype,
not a marketing page.
```

## Boundary

- Open Design produces editable HTML/CSS prototypes and design artifacts.
- PVNext production UI remains Avalonia XAML.
- Do not copy generated React/Electron runtime code into `PVNext.App`.
- Instrument communication remains behind `IInstrumentSession`.
