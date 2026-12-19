# Host (composition root)

Part of the [architecture overview](README.md).

The only place that knows every project. It builds and wires every layer once, at startup.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.Host`](../../src/Sholto.Host/README.md) | The exe (assembly `Sholto`) and composition root: `Program`, `SholtoStartup`, `AppStackFactory` and the `*StackFactory`s, `SholtoOptions`, crash logging. |

## Project references

- `Sholto.Host` references all 17 other src projects (StemWorker only outside publish).

## Threads and processes

The main process, at startup.

- `Sholto.Host`: Starts on the main thread, then builds services on the UI thread once Avalonia is set up.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- It builds every object the flows pass through. It takes part in no flow at run time.

## Known layering exceptions

- `Sholto.Host` references `Sholto.StemWorker`, which is an exe. The reference is for build order only and is dropped when publishing.
