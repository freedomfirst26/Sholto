# Sholto.Data

The bus: Commands, Queries, Events, `DataBus`, `IAppThread`, `IFrameClock` and logging contracts. Holds records, enums and interfaces; no logic.

- **Depends on:** nothing.
- **Runs on:** `DataBus.Send` is synchronous and runs on the caller's thread, which is the UI thread in the app.
- **Layer:** [Data bus](../../docs/architecture/data-bus.md), part of the [architecture overview](../../docs/architecture/README.md).
