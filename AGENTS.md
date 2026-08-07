# PVNext engineering rules

- Build and test through `.dotnet/dotnet.exe`; the repository pins .NET 10 in `global.json`.
- Keep `PVNext.Core` free of Avalonia, SQLite, VISA, PDF and OS-specific dependencies.
- All instrument operations must go through `IInstrumentSession`; UI code must not call NI-VISA or sockets directly.
- Every new device command is tested against `SimulatedInstrumentSession` before real-hardware verification.
- UI state uses MVVM. Code-behind is limited to view-only concerns such as ScottPlot rendering.
- Test plans remain JSON-compatible and retain an explicit `formatVersion`.
- Never remove timeout, cancellation or failure reporting from instrument I/O.
- Run `dotnet build`, `dotnet test`, dependency vulnerability audit and the UI smoke test before completion.
- Real NI-VISA and physical-instrument results must be reported separately from simulator results.
