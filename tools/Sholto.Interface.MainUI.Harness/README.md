# Sholto.Interface.MainUI.Harness

Dev-only MainUI harness: drives the real window with no screen through Avalonia.Headless (`ui`, `screenshot`).

- **Depends on:** Bench, Host, MainUI and most src projects (plus Avalonia.Headless).
- **Runs on:** Its own process; the headless Avalonia UI thread.
- **Layer:** [Dev tools](../../docs/architecture/dev-tools.md), part of the [architecture overview](../../docs/architecture/README.md).
