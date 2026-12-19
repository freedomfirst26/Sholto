# Data bus

Part of the [architecture overview](README.md).

The one in-process bus that every interface and the core talk through. It carries three message kinds: Commands in, Queries in with a typed answer, Events out. It references nothing.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.Data`](../../src/Sholto.Data/README.md) | The bus: Commands, Queries, Events, `DataBus`, `IAppThread`, `IFrameClock` and logging contracts. Holds records, enums and interfaces; no logic. |

## Project references

- `Sholto.Data` references nothing.

## Threads and processes

The main process, the UI thread.

- `Sholto.Data`: `DataBus.Send` is synchronous and runs on the caller's thread, which is the UI thread in the app.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **A.** `DataBus.Send` is synchronous: the Command handler runs on the sender's thread (the UI thread) before `Send` returns.
- **Every flow** returns through the bus as Events.
