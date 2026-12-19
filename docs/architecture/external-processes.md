# External processes

Part of the [architecture overview](README.md).

Work that runs outside the main process: the stem worker, ffmpeg and the PipeWire tools. `Sholto.App.ExternalTools` is the one place that starts them.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.App.ExternalTools`](../../src/Sholto.App.ExternalTools/README.md) | The boundary to subprocesses: finds and runs ffmpeg and `sholto-stems`, tracks the worker so a batch run can SIGSTOP it, probes the real-time audio state. |
| [`Sholto.StemWorker`](../../src/Sholto.StemWorker/README.md) | The `sholto-stems` executable: htdemucs stem separation through ONNX Runtime. |

## Project references

- `Sholto.App.ExternalTools` references App.Analysis, Data.
- `Sholto.StemWorker` references nothing (an exe with no project references; Host references it for build order only).

## Threads and processes

`sholto-stems` is a separate process. ffmpeg and the PipeWire tools (`pw-link`, `pw-top`, `pw-dump`), `busctl` (rtkit), `systemd-run`, `chrt` and `ionice` are called as commands.

- `Sholto.App.ExternalTools`: Called from the `sholto-bg-N` threads; it spawns child processes.
- `Sholto.StemWorker`: Its own process. CUDA when the optional GPU pack is installed, CPU otherwise.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **C.** `StemWorkerTool` and `ExternalToolRunner` start `sholto-stems` through `systemd-run`, `chrt` and `ionice` wrappers (idle CPU and IO class). The worker runs ffmpeg for input, then htdemucs on ONNX (CUDA or CPU), and writes four stem WAVs to the analysis folder. Progress comes back as tqdm lines on stderr. Success means four non-empty stem files exist, not just exit code 0. A batch run can SIGSTOP the worker while a deck plays.
