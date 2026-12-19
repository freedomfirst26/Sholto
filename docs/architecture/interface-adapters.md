# Interface adapters

Part of the [architecture overview](README.md).

What the DJ touches: the window, the DDJ-FLX4 and the keyboard. These projects only send Commands and Queries and listen for Events on the bus. They never call the core directly.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.Interface.MainUI`](../../src/Sholto.Interface.MainUI/README.md) | The Avalonia UI library: views, view models, custom-drawn controls, themes. Implements `IAppThread` and `IFrameClock` over the Avalonia dispatcher. |
| [`Sholto.Interface.Keyboard`](../../src/Sholto.Interface.Keyboard/README.md) | Key input: keyboard gestures and their translation to Commands. |
| [`Sholto.Interface.Controller`](../../src/Sholto.Interface.Controller/README.md) | DDJ-FLX4 MIDI in and out over ALSA raw MIDI: `AlsaRawMidi`, `MidiManager`, the gesture recognizer, and `ControllerFeedback` (LEDs). |
| [`Sholto.Interface.Controller.Mappings`](../../src/Sholto.Interface.Controller.Mappings/README.md) | Controller gesture to Command mappings: `ControllerMappingCatalog` and the `DdjFlx4/` mapping. |
| [`Sholto.Interface.Faceplate`](../../src/Sholto.Interface.Faceplate/README.md) | The on-screen controller guide: overlay, view models, device-agnostic parts. Joined to the Controller by gesture name only. |
| [`Sholto.Interface.Faceplate.Devices`](../../src/Sholto.Interface.Faceplate.Devices/README.md) | Per-device faceplate layouts (`DdjFlx4/`): the drawing and the guide JSON. |

## Project references

- `Sholto.Interface.MainUI` references Data, Interface.Keyboard, Interface.Controller, Interface.Controller.Mappings, Interface.Faceplate, Interface.Faceplate.Devices (plus Avalonia packages).
- `Sholto.Interface.Keyboard` references Data (plus Avalonia, for `Key` and input types).
- `Sholto.Interface.Controller` references Data (no Avalonia).
- `Sholto.Interface.Controller.Mappings` references Interface.Controller (reaches Data through it; no Avalonia).
- `Sholto.Interface.Faceplate` references Data (plus Avalonia).
- `Sholto.Interface.Faceplate.Devices` references Interface.Faceplate (plus Avalonia).

## Threads and processes

The main process. A raw-MIDI reader task, and the UI thread.

- `Sholto.Interface.MainUI`: The UI thread. Heavy visuals compute off-thread and post back to it.
- `Sholto.Interface.Keyboard`: The UI thread (Avalonia key events).
- `Sholto.Interface.Controller`: A raw-MIDI reader task reads bytes; `ControllerInput` posts its drain onto the UI thread. LED output is driven by bus events.
- `Sholto.Interface.Controller.Mappings`: The UI thread. It holds mapping tables and runs inside the recognizer step.
- `Sholto.Interface.Faceplate`: The UI thread.
- `Sholto.Interface.Faceplate.Devices`: The UI thread.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **A. Controller to deck to audio.** Jog, pad or fader moves; MIDI bytes arrive at `AlsaRawMidi` (reader task); `MidiManager` and `GestureRecognizer` with the FLX4 mapping make a Command; `ControllerInput` posts its drain to the UI thread; `DataBus.Send` hands it on. Back out: deck Events on the bus reach view models and `ControllerFeedback` (LEDs over MIDI).
- **B (UI side).** Library rows and analysis progress arrive as Events and update the track list.

## Known layering exceptions

- `Sholto.Interface.Keyboard` references Avalonia (for key types). The architecture test `NonUiInterfaceAssemblyReferencesNoAvalonia` checks only Controller and Controller.Mappings.
- `Sholto.Interface.MainUI` references its sibling adapters: Controller, Controller.Mappings, Keyboard, Faceplate and Faceplate.Devices.
- `Sholto.Interface.Controller.Mappings` and `Sholto.Interface.Faceplate.Devices` have no test project of their own.
