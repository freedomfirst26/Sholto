# BLOCKED

Nothing blocked Wave 0. One host was refused by the network allowlist, with no effect on the result:

- `av-build-tel-api-v1.avaloniaui.net` (Avalonia's build telemetry) answered 403 during `dotnet build`. The build
  still succeeded (Release, `Sholto.slnx`, 0 errors); only the telemetry upload was lost.
