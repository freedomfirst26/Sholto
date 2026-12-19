# Sholto.App.Analysis

Analysis domain and orchestration: analysers, analysis stages, stem gate, store and provider interfaces, background scheduling, `EngineAudio.SampleRate`.

- **Depends on:** Data, App.Dsp.
- **Runs on:** Work runs on the idle-priority `sholto-bg-N` threads (`BackgroundTaskScheduler`), paused while a deck plays.
- **Layer:** [Analysis](../../docs/architecture/analysis.md), part of the [architecture overview](../../docs/architecture/README.md).
