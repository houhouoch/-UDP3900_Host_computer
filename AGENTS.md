# PVNext engineering rules

- Before changing behavior, read `docs/PV2700_BEHAVIOR_BASELINE.md`, `docs/architecture.md` and `docs/PUBLIC_REPOSITORY_BOUNDARY.md`.
- Build and test through `.dotnet/dotnet.exe` on Windows or `.dotnet/dotnet` on macOS; the repository pins .NET 10 in `global.json`.
- Keep `PVNext.Core` free of Avalonia, SQLite, VISA, PDF and OS-specific dependencies.
- All instrument operations must go through `IInstrumentSession`; UI code must not call NI-VISA or sockets directly.
- Every new device command is tested against `SimulatedInstrumentSession` before real-hardware verification.
- UI state uses MVVM. Code-behind is limited to view-only concerns such as ScottPlot rendering.
- Test plans remain JSON-compatible and retain an explicit `formatVersion`.
- Never remove timeout, cancellation or failure reporting from instrument I/O.
- Run `dotnet build`, `dotnet test`, dependency vulnerability audit and the UI smoke test before completion.
- Real NI-VISA and physical-instrument results must be reported separately from simulator results.
- This is a clean-room implementation. Never commit recovered PV2700 source, decompiled XAML/BAML, vendor executables, DLLs, installers, keys or credentials.
- Mock and TCP are the cross-platform development paths. Treat NI-VISA and the current ControlCAN/CANalyst-II library as Windows-only until a native adapter implementation is added and verified.
