# Sholto.Interface.Controller

DDJ-FLX4 MIDI in and out over ALSA raw MIDI: `AlsaRawMidi`, `MidiManager`, the gesture recognizer, and `ControllerFeedback` (LEDs).

- **Depends on:** Data (no Avalonia).
- **Runs on:** A raw-MIDI reader task reads bytes; `ControllerInput` posts its drain onto the UI thread. LED output is driven by bus events.
- **Layer:** [Interface adapters](../../docs/architecture/interface-adapters.md), part of the [architecture overview](../../docs/architecture/README.md).
