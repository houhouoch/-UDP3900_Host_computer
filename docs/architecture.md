# Architecture

```text
PVNext.App (Avalonia / MVVM / ScottPlot)
  -> PVNext.Core (contracts, authorization, plans, test engine)
  -> PVNext.Infrastructure (TCP, NI-VISA, SQLite, CSV, PDF)
  -> PVNext.Product (first product-level command driver)
  -> PVNext.Simulator (deterministic SCPI instrument)
```

`PVNext.Core` owns all public contracts. Infrastructure and product projects point inward to Core; Core never references them. The application is the composition root.

## Runtime flow

1. The operator selects Simulator, TCP or VISA and connects.
2. The product driver validates `*IDN?` and reads instrument state.
3. The test engine executes the versioned JSON plan with cancellation and per-step result capture.
4. Measurements are sent to the bounded UI chart and retained in the run object.
5. The completed run is committed to SQLite, CSV and PDF from the same in-memory result.

NI-VISA and TCP implement the same `IInstrumentSession`; test steps do not know the transport type.
