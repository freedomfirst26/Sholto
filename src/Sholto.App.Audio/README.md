# Sholto.App.Audio

Decoding and playback: `Deck`, `DeckMixer`, `CueOutputRouter`, effects, `TrackAnalysis`, `BatchAnalyzer`, PipeWire routing, mix recording, dropout watching.

- **Depends on:** Data, App.Analysis, App.Dsp (plus NAudio, NLayer, SoundFlow).
- **Runs on:** The real-time audio thread (promoted through rtkit; it only reads deck state). Also `sholto-xrun-watch`, the mix-recording writer thread, and batch analysis on the `sholto-bg-N` threads. Commands reach it from the UI thread.
- **Layer:** [Audio engine](../../docs/architecture/audio-engine.md), part of the [architecture overview](../../docs/architecture/README.md).
