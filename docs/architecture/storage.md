# Storage

Part of the [architecture overview](README.md).

The SQLite library behind EF Core: analysis cache, settings, crates, markers and tags.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.App.Storage`](../../src/Sholto.App.Storage/README.md) | EF Core and SQLite persistence: `SholtoDbContext`, migrations, analysis stores, settings store, crates, markers, tags, backup. |

## Project references

- `Sholto.App.Storage` references App.Analysis, App.Library, App.Settings (plus EF Core SQLite).

## Threads and processes

The main process.

- `Sholto.App.Storage`: Whichever thread calls it: the UI thread for most services, the `sholto-bg-N` threads for analysis writes. SQLite runs in WAL mode.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **B.** `BasicAnalysisStore` writes analysis through EF Core into SQLite; a later deck load reads it back.
