# Architecture

Sholto is a 2-deck DJ application. The interfaces and the core never reference each other. Everything crosses the **Data bus**, and the **Host** wires it all once at startup.

## 100k feet

![Sholto at 100k feet](layers-100k.svg)

Orange marks the two hardware paths: MIDI in from the FLX4, and audio out from the real-time thread.

## The layers

| Layer | Projects |
|---|---|
| [Interface adapters](interface-adapters.md) | `Interface.MainUI`, `Interface.Keyboard`, `Interface.Controller`, `Interface.Controller.Mappings`, `Interface.Faceplate`, `Interface.Faceplate.Devices` |
| [Data bus](data-bus.md) | `Data` |
| [Application core](application-core.md) | `App`, `App.Library`, `App.Settings` |
| [Audio engine](audio-engine.md) | `App.Audio`, `App.Dsp` |
| [Analysis](analysis.md) | `App.Analysis`, `App.BeatTracking` |
| [Storage](storage.md) | `App.Storage` |
| [External processes](external-processes.md) | `App.ExternalTools`, `StemWorker` |
| [Host (composition root)](host.md) | `Host` |
| [Dev tools](dev-tools.md) | `Interface.Bench`, `Interface.MainUI.Harness` |

- [Interface adapters](interface-adapters.md): What the DJ touches: the window, the DDJ-FLX4 and the keyboard. These projects only send Commands and Queries and listen for Events on the bus. They never call the core directly.
- [Data bus](data-bus.md): The one in-process bus that every interface and the core talk through. It carries three message kinds: Commands in, Queries in with a typed answer, Events out. It references nothing.
- [Application core](application-core.md): The headless core that handles Commands on the UI thread. It owns the two decks, the mixer, the library session and search, and publishes Events back. It uses no UI toolkit.
- [Audio engine](audio-engine.md): Decoding, decks, effects and mixing. The mix runs on its own real-time audio thread. It also holds the DSP primitives shared with analysis.
- [Analysis](analysis.md): Beats, key, waveform peaks and song sections for a track, plus the scheduling that keeps this work off the audio thread.
- [Storage](storage.md): The SQLite library behind EF Core: analysis cache, settings, crates, markers and tags.
- [External processes](external-processes.md): Work that runs outside the main process: the stem worker, ffmpeg and the PipeWire tools. `Sholto.App.ExternalTools` is the one place that starts them.
- [Host (composition root)](host.md): The only place that knows every project. It builds and wires every layer once, at startup.
- [Dev tools](dev-tools.md): Dev-only projects that are not shipped. Bench is a headless interface; the Harness drives the real window with no screen.

Hardware and the OS (the DDJ-FLX4 over USB MIDI, the sound card through PipeWire, the NVIDIA GPU, the disk) are not projects. They sit under the layers.

## Dependency rules

- `Sholto.Data` references nothing.
- Interface adapters reference `Sholto.Data` and each other, never `Sholto.App.*`.
- App projects (`Sholto.App.*`) reference `Sholto.Data` and each other, never Avalonia and never `Sholto.Interface.*`.
- Only `Sholto.Host` references everything.
- Dev tools may reference more, and are not shipped.

Tests in `tests/Sholto.Architecture.Tests` enforce these:

| Test class | Rule |
|---|---|
| `DataLayerTests` | `Sholto.Data` references no other Sholto assembly |
| `DataThinLayerTests` | `Sholto.Data` holds only records, enums, interfaces and const-only classes (short allowlist) |
| `HeadlessCoreTests` | every `Sholto.App*` assembly references no Avalonia and no `Sholto.Interface.*` |
| `InterfaceLayerTests` | `Sholto.Interface.*` reference no `Sholto.App.*`; Controller and Controller.Mappings reference no Avalonia; Bench references no Avalonia, no MainUI, no Host |

The same project also checks code conventions (no statics, one type per file, namespace matches folder, factory naming). Not enforced by a test: the order between App projects (for example Storage to Analysis) and Keyboard's use of Avalonia.

## Runtime flows

- **A. Controller to audio.** MIDI from the FLX4 becomes a Command on the bus, reaches a deck, and is heard through the real-time audio thread.
- **B. Library scan to storage.** Tags are read, then analysis runs on idle-priority background threads and is stored in SQLite.
- **C. Stem separation.** A separate worker process, started by `Sholto.App.ExternalTools`.

Each layer page lists the flows that pass through it.

## Threads

- **UI thread:** the one app thread. The bus runs here, and the core assumes a single thread and takes no locks. It is lent to the App through `IAppThread` and `IFrameClock`, which MainUI implements over the Avalonia dispatcher.
- **Real-time audio thread:** mixes decks. Promoted through rtkit. Stays on its own thread.
- **`sholto-bg-N` threads:** analysis, at idle priority, paused while a deck plays.
- **Controller reader task:** reads raw MIDI and posts onto the UI thread.
- **`sholto-stems` process:** stem separation.

## The composition root

`Sholto.Host` is the exe (assembly `Sholto`) and the only project that references every other project. `Program` starts Avalonia, `SholtoStartup` builds the services once the UI is up, and `AppStackFactory` and the `*StackFactory`s build the controller, input, analysis, external-tool, database and core stacks and hand each its collaborators. Nothing else constructs the object graph. `SholtoOptions` registers every options class. Its reference to `Sholto.StemWorker` is for build order only and is dropped when publishing, so the worker is built beside the exe. See [Host](host.md).

## Known layering exceptions

None of these is a lower layer referencing the UI.

| Reference | Page |
|---|---|
| `Audio` to `Analysis` | [Audio engine](audio-engine.md) |
| `Interface.Keyboard` to Avalonia | [Interface adapters](interface-adapters.md) |
| `MainUI` to its sibling adapters | [Interface adapters](interface-adapters.md) |
| `Host` to `StemWorker` (build order) | [Host](host.md) |
| `MainUI.Harness` to `Host` | [Dev tools](dev-tools.md) |

No test project exists for `Dsp`, `Settings`, `Controller.Mappings`, `Faceplate.Devices` or `MainUI.Harness`.
