# Dev tools

Part of the [architecture overview](README.md).

Dev-only projects that are not shipped. Bench is a headless interface; the Harness drives the real window with no screen.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.Interface.Bench`](../../tools/Sholto.Interface.Bench/README.md) | Dev-only headless interface: renders decks to WAV, measures them, runs scripted scan, gesture and MIDI scenarios as Commands. |
| [`Sholto.Interface.MainUI.Harness`](../../tools/Sholto.Interface.MainUI.Harness/README.md) | Dev-only MainUI harness: drives the real window with no screen through Avalonia.Headless (`ui`, `screenshot`). |

## Project references

- `Sholto.Interface.Bench` references Data, App, App.Audio, App.BeatTracking, App.Analysis, App.Dsp, App.Library, App.Storage (read-only, for `phrases`), Interface.Controller, Interface.Controller.Mappings (plus SoundFlow; no Avalonia).
- `Sholto.Interface.MainUI.Harness` references Bench, Host, MainUI and most src projects (plus Avalonia.Headless).

## Threads and processes

Their own processes.

- `Sholto.Interface.Bench`: Its own process. It uses an immediate `IAppThread` and a manual clock, so everything runs on the calling thread.
- `Sholto.Interface.MainUI.Harness`: Its own process; the headless Avalonia UI thread.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- Bench sends scripted Commands on the bus, so it exercises flows A and B with no window. The Harness drives the real window.

## Known layering exceptions

- `Sholto.Interface.MainUI.Harness` references `Sholto.Host`, the exe and composition root.
- `Sholto.Interface.MainUI.Harness` has no test project.
