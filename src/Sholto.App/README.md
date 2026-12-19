# Sholto.App

The headless core: decks (`DeckSession`), command handlers, mixer, library session, Glance search, cue routing, lifecycle. The only source of truth for domain state.

- **Depends on:** Data, App.Analysis, App.Audio, App.Dsp, App.ExternalTools, App.Library, App.Settings, App.Storage.
- **Runs on:** The UI thread, lent through `IAppThread`. It takes no locks.
- **Layer:** [Application core](../../docs/architecture/application-core.md), part of the [architecture overview](../../docs/architecture/README.md).
