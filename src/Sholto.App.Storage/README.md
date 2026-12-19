# Sholto.App.Storage

EF Core and SQLite persistence: `SholtoDbContext`, migrations, analysis stores, settings store, crates, markers, tags, backup.

- **Depends on:** App.Analysis, App.Library, App.Settings (plus EF Core SQLite).
- **Runs on:** Whichever thread calls it: the UI thread for most services, the `sholto-bg-N` threads for analysis writes. SQLite runs in WAL mode.
- **Layer:** [Storage](../../docs/architecture/storage.md), part of the [architecture overview](../../docs/architecture/README.md).
