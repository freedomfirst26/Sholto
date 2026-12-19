# Sholto.Interface.Bench

Dev-only headless interface: renders decks to WAV, measures them, runs scripted scan, gesture and MIDI scenarios as Commands.

- **Depends on:** Data, App, App.Audio, App.BeatTracking, App.Analysis, App.Dsp, App.Library, App.Storage (read-only, for `phrases`), Interface.Controller, Interface.Controller.Mappings (plus SoundFlow; no Avalonia).
- **`channel-test`:** plays a 440 Hz tone on one of a 4-channel device's outputs (`--channel 1-4`), to hear where master and cue land.
- **Runs on:** Its own process. It uses an immediate `IAppThread` and a manual clock, so everything runs on the calling thread.
- **Layer:** [Dev tools](../../docs/architecture/dev-tools.md), part of the [architecture overview](../../docs/architecture/README.md).
