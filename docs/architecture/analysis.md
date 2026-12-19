# Analysis

Part of the [architecture overview](README.md).

Beats, key, waveform peaks and song sections for a track, plus the scheduling that keeps this work off the audio thread.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.App.Analysis`](../../src/Sholto.App.Analysis/README.md) | Analysis domain and orchestration: analysers, analysis stages, stem gate, store and provider interfaces, background scheduling, `EngineAudio.SampleRate`. |
| [`Sholto.App.BeatTracking`](../../src/Sholto.App.BeatTracking/README.md) | In-process beat tracker: a C# implementation of the Beat This! network, with ONNX Runtime on CUDA when the GPU pack loads. |

## Project references

- `Sholto.App.Analysis` references Data, App.Dsp.
- `Sholto.App.BeatTracking` references Analysis, Data (plus ONNX Runtime).

## Threads and processes

The main process, `sholto-bg-N` threads.

- `Sholto.App.Analysis`: Work runs on the idle-priority `sholto-bg-N` threads (`BackgroundTaskScheduler`), paused while a deck plays.
- `Sholto.App.BeatTracking`: The `sholto-bg-N` analysis threads.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **B.** The analysers (beats from BeatTracking, key, waveform) run on idle-priority `sholto-bg-N` threads, paused while a deck plays. Results go to `BasicAnalysisStore` in Storage. A later deck load asks the same provider chain (`DbAnalysisProvider` over the store) and gets a cache hit; `TrackAnalysis` then fires `BasicReady` and `KeyReady`.
- **C.** `StemAnalysisStage` uses `GatedStemSeparator`, which lets one separation run at a time.
