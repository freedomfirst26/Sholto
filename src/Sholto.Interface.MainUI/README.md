# Sholto.Interface.MainUI

The Avalonia UI library: views, view models, custom-drawn controls, themes. Implements `IAppThread` and `IFrameClock` over the Avalonia dispatcher.

- **Depends on:** Data, Interface.Keyboard, Interface.Controller, Interface.Controller.Mappings, Interface.Faceplate, Interface.Faceplate.Devices (plus Avalonia packages).
- **Runs on:** The UI thread. Heavy visuals compute off-thread and post back to it.
- **Layer:** [Interface adapters](../../docs/architecture/interface-adapters.md), part of the [architecture overview](../../docs/architecture/README.md).
