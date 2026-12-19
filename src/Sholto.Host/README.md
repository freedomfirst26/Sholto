# Sholto.Host

The exe (assembly `Sholto`) and composition root: `Program`, `SholtoStartup`, `AppStackFactory` and the `*StackFactory`s, `SholtoOptions`, crash logging.

- **Depends on:** all 17 other src projects (StemWorker only outside publish).
- **Runs on:** Starts on the main thread, then builds services on the UI thread once Avalonia is set up.
- **Layer:** [Host (composition root)](../../docs/architecture/host.md), part of the [architecture overview](../../docs/architecture/README.md).
