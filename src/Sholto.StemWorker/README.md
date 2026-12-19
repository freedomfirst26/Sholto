# Sholto.StemWorker

The `sholto-stems` executable: htdemucs stem separation through ONNX Runtime.

- **Depends on:** nothing (an exe with no project references; Host references it for build order only).
- **Runs on:** Its own process. CUDA when the optional GPU pack is installed, CPU otherwise.
- **Layer:** [External processes](../../docs/architecture/external-processes.md), part of the [architecture overview](../../docs/architecture/README.md).
