# Sholto.App.ExternalTools

The boundary to subprocesses: finds and runs ffmpeg and `sholto-stems`, tracks the worker so a batch run can SIGSTOP it, probes the real-time audio state.

- **Depends on:** App.Analysis, Data.
- **Runs on:** Called from the `sholto-bg-N` threads; it spawns child processes.
- **Layer:** [External processes](../../docs/architecture/external-processes.md), part of the [architecture overview](../../docs/architecture/README.md).
