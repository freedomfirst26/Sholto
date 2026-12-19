# Audio engine

Part of the [architecture overview](README.md).

Decoding, decks, effects and mixing. The mix runs on its own real-time audio thread. It also holds the DSP primitives shared with analysis.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.App.Audio`](../../src/Sholto.App.Audio/README.md) | Decoding and playback: `Deck`, `DeckMixer`, `CueOutputRouter`, effects, `TrackAnalysis`, `BatchAnalyzer`, PipeWire routing, mix recording, dropout watching. |
| [`Sholto.App.Dsp`](../../src/Sholto.App.Dsp/README.md) | Shared DSP primitives: waveform and EQ crossover frequencies, the equal-power crossfade curve. |

## Project references

- `Sholto.App.Audio` references Data, App.Analysis, App.Dsp (plus NAudio, NLayer, SoundFlow).
- `Sholto.App.Dsp` references nothing.

## Threads and processes

The main process: UI thread for control, the real-time audio thread for mixing, background threads for batch work and watching.

- `Sholto.App.Audio`: The real-time audio thread (promoted through rtkit; it only reads deck state). Also `sholto-xrun-watch`, the mix-recording writer thread, and batch analysis on the `sholto-bg-N` threads. Commands reach it from the UI thread.
- `Sholto.App.Dsp`: Pure functions; they run on the caller's thread, including the audio thread.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **A.** `Deck` and `DeckMixer` take parameter and transport changes from the UI thread. `CueOutputRouter.GenerateAudio` mixes the decks on the real-time audio thread and writes to SoundFlow output. The thread is promoted through rtkit and only reads deck state.
- **B.** `BatchAnalyzer` skips tracks whose analysis is stored, otherwise decodes and calls the analysers on `sholto-bg-N` threads. It is paused while a deck plays.
- **C.** `TrackAnalysis` receives `StemsReady`, and the deck switches to stem mode.

## Known layering exceptions

- `Sholto.App.Audio` references `Sholto.App.Analysis`. The real-time engine depends on analysis, and `EngineAudio.SampleRate` lives in Analysis.
- `Sholto.App.Dsp` has no test project.
