# C# Installer Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the six installer scripts with one C# installer, `sholto-setup`, shared by Linux and Windows, so the
two installers can no longer drift; delete every `.ps1`.

**Architecture:** A reference-free library (`Sholto.App.GpuPack`) holds the GPU pack pins file and the one pack
locator that the installer, the stem worker and the beat tracker share. A library (`Sholto.App.Setup`) holds every
installer step behind an interface plus the one `SetupFlow`; a console exe (`Sholto.Setup`, assembly `sholto-setup`)
parses the command line and is the only place that picks Linux or Windows leaves. release.yml ships the exe in both
archives and as a standalone asset; `get-sholto.sh` and `install.sh` shrink to bootstraps.

**Tech Stack:** .NET 10, in-box only: `HttpClient`, `IncrementalHash`, `System.IO.Compression`, `System.Formats.Tar`,
`System.Text.Json`, `Microsoft.Win32.Registry`, built-in COM (`[ComImport]`), `[DllImport]`. xUnit.

**Spec:** [docs/plans/csharp-installer/README.md](README.md). Read it first: it has the script-by-script map, the drift
list each task fixes, and the reasons behind the shapes below.

## Global Constraints

- **Base:** cut every work branch from `origin/develop` after the previous wave has merged. Wave 0 starts from 28aa55db
  or later.
- **No new NuGet packages.** Everything listed in Tech Stack is in the .NET 10 shared framework.
- **`sholto-setup` is never trimmed and never NativeAOT** (built-in COM; win-x64 must cross-publish from ubuntu).
- **P/Invoke:** `[DllImport]` externs only, in a nested `private static class Native` commented
  `// FORCED STATIC: P/Invoke externs` (precedent: `LinuxThreadScheduling`). Never `[LibraryImport]`: `NoStaticsTests`
  fails its generated stubs. COM: `[ComImport]` interfaces and coclass only, never `[GeneratedComInterface]`.
- **Windows classes** carry `[SupportedOSPlatform("windows")]`, make no native call in their constructor, and return
  `false`/`null` on a native failure instead of throwing.
- **CLAUDE.md conventions:** no statics; primary constructors; one type per file; namespace = project + folder;
  constructor parameters are interfaces for types we own; `XFactory : IXFactory` with `Create`; no Parser, Mapper,
  Converter, Maker, Creator, Provider or Json suffix.
- **Folder names inside `Sholto.App.Setup`** must not shadow a type: never `Console`, `Environment` or `GpuPack`. Use
  `Output`, `Paths`, `Gpu` (names below).
- **Exact values (copy verbatim):**
  - pack id `ort-1.32.0+cuda-13.5.76+cudnn-9.29.0.40`; marker file `PACK-ID`; min driver `580`;
  - pack folder variable `SHOLTO_GPU_DIR` (the only one; `SHOLTO_GPU_PACK` goes); default folder
    `<LocalApplicationData>/sholto/gpu`;
  - install folder variable `SHOLTO_DIR`; exe names `sholto-setup` / `sholto-setup.exe`;
  - release assets `sholto-linux-x64.tar.gz`, `sholto-windows-x64.zip`, `sholto-setup-linux-x64`,
    `sholto-setup-windows-x64.exe`;
  - exit codes 0 ok, 1 a required step failed, 2 usage.
- **User-facing text:** where a step says "today's text", copy the line from the named script line at 28aa55db, with
  `$SHOLTO_GPU_DIR`-style variables filled in. Same words on both OSes; only the glyphs differ.
- **Tests:** each task runs only its own new test classes while it works
  (`dotnet test <project> -c Release --filter "FullyQualifiedName~<Class>"`). The full suite
  (`dotnet test Sholto.slnx -c Release`) runs **once**, before the task's final push; put the pass/fail counts in the
  commit body. Windows-only tests use `[WindowsOnlyFact("reason")]`.
- **Git:** CLAUDE.md › Git conventions; subjects `feat` / `fix` / `refactor` / `docs` / `test`; no Claude co-author trailer.
  **Each builder merges its own work into develop**: push the branch, `gh pr create -R freedomfirst26/sholto --base develop`,
  `gh pr merge --merge --delete-branch`. A cloud session that may not open PRs (CLAUDE.md › Where work runs) pushes its
  `claude/*` branch and reports it; the desktop agent that launched it opens and merges the PR. If develop moved and
  the merge conflicts, merge `origin/develop` into the branch, re-run the suite once, push, merge.
- **Shared files:** `Sholto.slnx`, every new `.csproj` and the shared test doubles belong to Task 1 only. Docs,
  `CHANGELOG.md`, `CLAUDE.md`, `TODO.md` and `site/` belong to Task 12 only.
- **Do not cut a release** until Tasks 10-12 have merged and Task 13 has passed.
- **If the windows-parity plan runs at the same time:** both add `WindowsOnlyFactAttribute`; whoever lands second
  reuses the first. No other file overlaps except `CHANGELOG.md`.

## Review Focus

1. **A pinned wheel whose libraries sit where the pattern does not reach** (CUDA 13 wheels may nest, e.g.
   `nvidia/cu13/bin/x86_64/*.dll`). That download is a failure: no `PACK-ID`, the old pack untouched, "stems stay on
   the CPU", exit 0. Pinned by Task 3 (`**` globs) and Task 8 (`A_wheel_with_no_matching_library_fails_and_writes_no_marker`).
2. **The network drops, or one hash mismatches, on the 5th of 7 files.** No half pack, no staging left, the old pack
   untouched, exit 0. Pinned by Task 8 (`A_checksum_failure_mid_pack_leaves_the_old_pack_and_no_staging`).
3. **A pack installed by the old scripts** (`PACK-ID` ending in LF, or CRLF from `Set-Content`). "already installed",
   no 2 GB download. Pinned by Task 2 and Task 8.
4. **No terminal** (`curl | bash` without `/dev/tty`, `CI=1`, `--yes`). Never prompts, never runs sudo for the group,
   prints the command. Pinned by Task 4 (`Without_a_terminal_it_prints_the_command_and_runs_nothing`).
5. **Updating while Sholto runs, or running `install` from inside the folder it replaces.** Refuses with a message,
   or re-runs from a temp copy; nothing half-replaced. Pinned by Task 6 and Task 10.

## Waves and file ownership

| Wave | Tasks | Runs | Needs Sebastian's PC |
|---|---|---|---|
| 0 | 1 | alone | no |
| 1 | 2, 3, 4, 5, 6, 7 | in parallel | no |
| 2 | 8, 9 | in parallel | no |
| 3 | 10, 11, 12 | in parallel | no |
| V | 13 | after an RC tag | yes (Windows + NVIDIA; Linux desktop) |

**File ownership.** Two tasks in one wave never touch the same file. A glob below never includes Task 1's contract
files: nobody edits those after Task 1. Task 2 may add its item lines to `Sholto.App.GpuPack.csproj`, and Tasks 2 and 4
may add project references to the csproj files they own; no other wave-1 task touches a csproj.

- **Task 1:** `Sholto.slnx`; the three new `src/*/*.csproj`; `src/Sholto.Setup/Program.cs` (stub); the Task 1 contract files; `src/Sholto.App.GpuPack/GpuPackOs.cs`; `src/Sholto.Host/Sholto.Host.csproj`; `src/Sholto.App.ExternalTools/ExternalToolNames.cs`; both new test projects (csproj + `Fakes/` + `SetupOptionsTests.cs`); `tests/Sholto.TestSupport.Platform/WindowsOnlyFactAttribute.cs`; `tests/Sholto.Architecture.Tests/{Sholto.Architecture.Tests.csproj,HeadlessCoreTests.cs,NoStaticsTests.cs}`
- **Task 2:** `src/Sholto.App.GpuPack/**` (except `GpuPackOs.cs`); `src/Sholto.StemWorker/{Inference/*GpuPack*,Inference/OnnxRuntimeLoader.cs,Inference/StemSessionFactory.cs,Cli/StemWorkerCliFactory.cs,StemWorkerOptions.cs,Sholto.StemWorker.csproj}`; `src/Sholto.App.BeatTracking/{Gpu/*GpuPack*,Gpu/OnnxRuntimeActivator.cs,BeatAnalyzerFactory.cs,Sholto.App.BeatTracking.csproj}`; `tests/Sholto.App.GpuPack.Tests/*Tests.cs`; `tests/Sholto.App.BeatTracking.Tests/BeatNetworkLoaderTests.cs`; `tests/Sholto.StemWorker.Tests/StemWorkerOptionsTests.cs`
- **Task 3:** `src/Sholto.App.Setup/{Output/SetupConsole.cs,Output/SetupGlyphs.cs,Processes/ProcessRunner.cs,Downloads/VerifiedDownloader.cs,Archives/*}` (impls); matching `tests/Sholto.App.Setup.Tests/{Output,Processes,Downloads,Archives}/*Tests.cs`
- **Task 4:** `src/Sholto.App.Setup/{Dependencies/Linux*,Realtime/*,AppMenu/Linux*,AppMenu/*DesktopEntryFactory.cs,Paths/ProcessEnvironmentPath.cs}`; `src/Sholto.App.ExternalTools/{PipeWireRealtimeGroup.cs,IPipeWireRealtimeGroup.cs,LinuxRealtimeAudioProbe.cs}`; their tests
- **Task 5:** `src/Sholto.App.Setup/{Dependencies/Windows*,Dependencies/IFfmpegLocator.cs,Paths/*User*,Paths/*SettingChange*,Paths/WindowsEnvironmentPath.cs,AppMenu/Windows*,AppMenu/IShellLinkW.cs,AppMenu/ShellLinkCoClass.cs,Output/*ConsoleOwnership.cs}`; their tests
- **Task 6:** `src/Sholto.App.Setup/Releases/*` except `InstallLayout.cs`; `tests/Sholto.App.Setup.Tests/Releases/*Tests.cs`
- **Task 7:** `src/Sholto.App.ExternalTools/{ExternalToolOptions.cs,ExternalToolOptionsFactory.cs,ToolSet.cs}`; `src/Sholto.Interface.MainUI/ViewModels/SystemReportCapability.cs`; `tests/Sholto.App.ExternalTools.Tests/ExternalToolOptionsTests.cs` (+ a ToolSet test file); `tests/Sholto.Interface.MainUI.Tests/SystemReportViewModelTests.cs`; `pictures/system-report.webp`
- **Task 8:** `src/Sholto.App.Setup/Gpu/*` except the Task 1 contracts; `tests/Sholto.App.Setup.Tests/Gpu/*Tests.cs`
- **Task 9:** `src/Sholto.App.Setup/{Flow/*,Verification/*}`; `tests/Sholto.App.Setup.Tests/{Flow,Verification}/*Tests.cs`
- **Task 10:** `src/Sholto.Setup/**` except the csproj; `tests/Sholto.App.Setup.Tests/Cli/*Tests.cs`
- **Task 11:** `get-sholto.sh`, `install.sh`; deletes `install-deps.sh`, `sholto-deps.sh`, the three `.ps1`, `tests/Sholto.App.ExternalTools.Tests/WindowsInstallerScriptsTests.cs`; `.github/workflows/release.yml`; `tests/Sholto.App.Setup.Tests/Packaging/ReleaseScriptsTests.cs`
- **Task 12:** `README.md`, `docs/**` (except `docs/plans/**`), `site/index.html`, `CHANGELOG.md`, `CLAUDE.md`, `TODO.md`, `THIRD-PARTY-NOTICES.md`; `src/Sholto.App.Analysis/Stems/StemPaths.cs`, `src/Sholto.App.ExternalTools/ExternalToolFinder.cs`, `src/Sholto.App.Audio/FfmpegDecodeStrategy.cs` (comments and one message); `tests/Sholto.App.Setup.Tests/Packaging/DocsInstallCommandsTests.cs`

---

### Task 1: Scaffold the three projects and the shared contracts (wave 0)

**Files:**
- Create: `src/Sholto.App.GpuPack/Sholto.App.GpuPack.csproj` (net10.0, no references), `GpuPackOs.cs`
- Create: `src/Sholto.App.Setup/Sholto.App.Setup.csproj` (references App.GpuPack and App.ExternalTools;
  `InternalsVisibleTo` `Sholto.App.Setup.Tests`), and the contract files listed under Interfaces
- Create: `src/Sholto.Setup/Sholto.Setup.csproj` (`OutputType Exe`, `AssemblyName sholto-setup`, `RootNamespace Sholto.Setup`,
  `InvariantGlobalization true`, `ApplicationIcon` linked from `..\Sholto.Host\Assets\sholto.ico`, references App.Setup),
  `Program.cs` (stub: writes `sholto-setup: not built yet` to stderr, returns 2; Task 10 replaces it)
- Create: `tests/Sholto.App.GpuPack.Tests/Sholto.App.GpuPack.Tests.csproj`,
  `tests/Sholto.App.Setup.Tests/Sholto.App.Setup.Tests.csproj` (references App.Setup, App.GpuPack, the Sholto.Setup exe,
  App.ExternalTools, TestSupport.Platform; copy the package list from `Sholto.StemWorker.Tests.csproj`)
- Create: `tests/Sholto.App.Setup.Tests/Fakes/{RecordingConsole.cs,RecordingProcessRunner.cs,StubHttpHandler.cs,TempFolder.cs}`
- Create: `tests/Sholto.App.Setup.Tests/SetupOptionsTests.cs`, `tests/Sholto.App.Setup.Tests/SetupAssemblyNameTests.cs`
- Create (only if absent on develop): `tests/Sholto.TestSupport.Platform/WindowsOnlyFactAttribute.cs`, the mirror of
  `LinuxOnlyFactAttribute.cs` (`Skip` set when `!OperatingSystem.IsWindows()`)
- Modify: `Sholto.slnx` (the five projects, in their folders); `src/Sholto.App.ExternalTools/ExternalToolNames.cs` (add
  `public const string Setup = "sholto-setup";`); `src/Sholto.Host/Sholto.Host.csproj` (a `ProjectReference` to
  `Sholto.Setup` with the same `'$(_IsPublishing)' != 'true'` condition as the stem worker's, so dev builds have
  `sholto-setup` beside `Sholto`)
- Modify: `tests/Sholto.Architecture.Tests/Sholto.Architecture.Tests.csproj` (reference the three new projects),
  `HeadlessCoreTests.cs` (`[InlineData("Sholto.App.GpuPack")]`, `[InlineData("Sholto.App.Setup")]`),
  `NoStaticsTests.cs` (scan `sholto-setup.dll` beside `sholto-stems.dll`)

**Interfaces (Produces).** Exactly these; each in its own file, namespace = folder.

```csharp
// Sholto.App.GpuPack
public enum GpuPackOs { Linux, Windows }

// Sholto.App.Setup
public enum SetupVerb { Install, Deps, Verify, CheckPins, Help }
public sealed record SetupRequest(SetupVerb Verb, string? Dir, string? Tag, bool AssumeYes, bool NoGpu,
    bool NoStems, bool NoRun, GpuPackOs? PinsOs);
public sealed class SetupExitCodes { public const int Ok = 0; public const int Failed = 1; public const int Usage = 2; }
public sealed class SetupOptions   // plain POCO, settable properties, defaults below
// Sholto.App.Setup.Output
public interface ISetupConsole { void Heading(string text); void Ok(string text); void Info(string text);
    void Warn(string text); bool CanAsk { get; } bool Confirm(string question); }   // Confirm: default No
// Sholto.App.Setup.Processes
public sealed record ProcessResult(int? ExitCode, string Output);                    // ExitCode null = timed out
public interface IProcessRunner {
    int? RunInteractive(string fileName, IReadOnlyList<string> arguments);           // inherits this console; null = could not start
    ProcessResult? Capture(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout); } // null = could not start
// Sholto.App.Setup.Downloads
public interface IVerifiedDownloader {                                               // sha256 null = no check
    Task<bool> DownloadAsync(Uri url, string? sha256, string destination, CancellationToken ct); }
// Sholto.App.Setup.Archives
public interface IZipEntryExtractor {
    int ExtractFlat(string zipPath, IReadOnlyList<string> patterns, string folder);  // files written
    void ExtractAll(string zipPath, string folder); }
public interface ITarGzExtractor { void ExtractAll(string archivePath, string folder); }
// Sholto.App.Setup.Paths
public interface IEnvironmentPath { string Current(); }    // PATH as a program started now would see it
// Sholto.App.Setup.Dependencies
public interface IRuntimeDependencies { bool Install(); }  // true when ffmpeg is then findable the way the app finds it
// Sholto.App.Setup.Realtime
public interface IRealtimeGroupOffer { void Offer(); void Report(); }
// Sholto.App.Setup.AppMenu
public interface IAppMenuEntry { void Write(InstallLayout layout); }
// Sholto.App.Setup.Releases
public sealed record InstallLayout(string Root, string AppDir, string VersionFile, string AppExecutable,
    string SetupExecutable, bool ReplaceWholeAppDir);
// Sholto.App.Setup.Gpu
public enum GpuPackOutcome { Skipped, AlreadyInstalled, Installed, Failed }
public interface IGpuPackInstaller { Task<GpuPackOutcome> InstallAsync(bool skip, CancellationToken ct); string Status(); }
public interface IGpuPinChecker { Task<bool> CheckAsync(GpuPackOs os, CancellationToken ct); }
```

`SetupOptions` defaults (each pinned by `SetupOptionsTests.Defaults_are_todays_values`):
`Repository = "freedomfirst26/sholto"`, `ReleasesApi = "https://api.github.com/repos/freedomfirst26/sholto/releases"`,
`UserAgent = "sholto-setup"`, `LinuxArchive = "sholto-linux-x64.tar.gz"`, `WindowsArchive = "sholto-windows-x64.zip"`,
`AptPackages = ["ffmpeg", "libpulse0", "libfontconfig1", "libglib2.0-0"]`, `LinuxLibraryDir = "/usr/lib/x86_64-linux-gnu"`,
`FfmpegWingetId = "Gyan.FFmpeg"`, `LinuxInstallFolder = "sholto"` (under home), `WindowsInstallFolder = "Sholto"` (under
LocalApplicationData), `WindowsAppFolder = "app"`, `VersionFileName = ".version"`, `IconFileName = "sholto.png"`,
`MenuName = "Sholto"`, `MenuComment = "DJ software for the Pioneer DDJ-FLX4"`, `ShortcutDescription = "Sholto DJ"`,
`DesktopCategories = "AudioVideo;Audio;Music;"`, `DownloadAttempts = 3`, `DownloadStallTimeout = 2 min`,
`SelfTestTimeout = 30 min`, `DriverProbeTimeout = 10 s`,
`RetiredLinuxFiles = ["install-deps.sh", "sholto-deps.sh", "get-sholto.sh"]` (left in `~/sholto` by old tarballs).

Shared test doubles (Produces, for every later task): `RecordingConsole : ISetupConsole` (`Lines` as
`"ok: …"`/`"info: …"`/`"warn: …"`; `CanAsk` and the `Confirm` answer settable); `RecordingProcessRunner : IProcessRunner`
(`Calls` as `"file arg1 arg2"` strings; scripted results per file name; default exit 0); `StubHttpHandler : HttpMessageHandler`
(maps URL to status + bytes, counts requests, can throw on the first N); `TempFolder : IDisposable` (`Path`, deleted on dispose).

- [ ] **Step 1: Write the failing tests**
  - `SetupOptionsTests.Defaults_are_todays_values`: every default above, exactly.
  - `SetupAssemblyNameTests.The_exe_is_named_what_the_app_and_release_call_it`: `<AssemblyName>` in
    `src/Sholto.Setup/Sholto.Setup.csproj` == `ExternalToolNames.Setup` == `"sholto-setup"`.
- [ ] **Step 2: Run them; expect FAIL** (types missing). `dotnet test tests/Sholto.App.Setup.Tests -c Release`
- [ ] **Step 3: Create the projects, contracts, options, fakes and the architecture-test edits listed above.**
- [ ] **Step 4: Run** `dotnet test tests/Sholto.App.Setup.Tests -c Release` and `dotnet test tests/Sholto.Architecture.Tests -c Release`. Expected: PASS
  (the architecture tests now load `Sholto.App.GpuPack.dll`, `Sholto.App.Setup.dll` and `sholto-setup.dll`).
- [ ] **Step 5: Full suite once, commit, push, merge.** `git commit -m "feat: scaffold sholto-setup and its shared contracts"`

### Task 2: One GPU pack pins file and one locator (wave 1)

**Files:**
- Create in `src/Sholto.App.GpuPack/`: `gpu-pack.json` (`EmbeddedResource`), `GpuPackManifest.cs`, `GpuPackComponent.cs`,
  `GpuPackPlatform.cs`, `GpuPackDownload.cs`, `IGpuPackManifestResource.cs`, `GpuPackManifestResource.cs`,
  `IGpuPackManifestFactory.cs`, `GpuPackManifestFactory.cs`, `IGpuPackFolder.cs`, `GpuPackFolder.cs`,
  `IGpuPackFolderFactory.cs`, `GpuPackFolderFactory.cs`
- Delete: `src/Sholto.StemWorker/Inference/{GpuPackLocator.cs,IGpuPackLocator.cs}`, `src/Sholto.App.BeatTracking/Gpu/{BeatGpuPack.cs,IBeatGpuPack.cs}`
- Modify: `OnnxRuntimeLoader.cs`, `StemSessionFactory.cs`, `StemWorkerCliFactory.cs` (take `IGpuPackFolder`);
  `StemWorkerOptions.cs` (remove `GpuPackVariable`); `OnnxRuntimeActivator.cs`, `BeatAnalyzerFactory.cs` (take `IGpuPackFolder`);
  both csproj files (add the `Sholto.App.GpuPack` reference; their GPU pack comments, e.g. `Sholto.StemWorker.csproj:25`,
  now say the pack is installed by `sholto-setup` and pinned in `gpu-pack.json`)
- Test: `tests/Sholto.App.GpuPack.Tests/{GpuPackPinsTests.cs,GpuPackFolderTests.cs}`; modify
  `BeatNetworkLoaderTests.cs:36` and `StemWorkerOptionsTests.cs:22`

**Interfaces:**
- Consumes: `GpuPackOs` (Task 1).
- Produces:
  - `GpuPackManifest(string Id, int MinDriverMajor, string OnnxRuntimeVersion, IReadOnlyList<GpuPackComponent> Components, GpuPackPlatform Linux, GpuPackPlatform Windows)` with `GpuPackPlatform For(GpuPackOs os)`
  - `GpuPackComponent(string Name, string Version)`; `GpuPackDownload(string Name, Uri Url, string Sha256)`
  - `GpuPackPlatform(GpuPackDownload OnnxRuntime, IReadOnlyList<string> OnnxRuntimeEntries, IReadOnlyList<GpuPackDownload> Wheels, string WheelLibraryPattern, string CoreLibrary, string ProviderLibrary, IReadOnlyList<string> LoadOrder)`
  - `IGpuPackManifestResource.Read() : string` (the embedded JSON); `IGpuPackManifestFactory.Create(string json) : GpuPackManifest`
  - `IGpuPackFolder`: `string Target` (where the pack lives or would go), `string? Folder`, `string? CoreLibrary`,
    `IReadOnlyList<string> RuntimeLibraries` (these three keep today's `IGpuPackLocator` contract exactly),
    `string? InstalledId` (`PACK-ID` content, trimmed of whitespace including CR/LF; null when absent)
  - `GpuPackFolder(GpuPackPlatform platform, string target) : IGpuPackFolder` (Windows or Linux names come from `platform`)
  - `IGpuPackFolderFactory.Create(GpuPackManifest manifest) : IGpuPackFolder` — this OS's platform; target =
    `SHOLTO_GPU_DIR` when set, else `<LocalApplicationData>/sholto/gpu`. `GpuPackFolderFactory.FolderVariable` const = `"SHOLTO_GPU_DIR"`.

`gpu-pack.json` shape (values: copy every URL and SHA-256 verbatim from `sholto-deps.sh:37-46` and `sholto-deps.ps1:26-36`;
versions from `sholto-deps.sh:20-22`; load order and library names from `GpuPackLocator.cs`):

```json
{
  "id": "ort-1.32.0+cuda-13.5.76+cudnn-9.29.0.40",
  "minDriverMajor": 580,
  "onnxRuntimeVersion": "1.32.0",
  "components": [ { "name": "nvidia-cuda-runtime", "version": "13.5.76" }, "… nvjitlink, cublas, cufft, curand, cudnn-cu13, in sholto-deps.sh order" ],
  "linux": {
    "onnxRuntime": { "name": "onnxruntime-gpu", "url": "…", "sha256": "…" },
    "onnxRuntimeEntries": [ "runtimes/linux-x64/native/libonnxruntime.so", "…/libonnxruntime_providers_cuda.so", "…/libonnxruntime_providers_shared.so" ],
    "wheels": [ { "name": "nvidia-cuda-runtime", "url": "…", "sha256": "…" }, "…" ],
    "wheelLibraryPattern": "nvidia/**/lib/*.so*",
    "coreLibrary": "libonnxruntime.so", "providerLibrary": "libonnxruntime_providers_cuda.so",
    "loadOrder": [ "libcudart.so.*", "libnvJitLink.so.*", "libcublasLt.so.*", "libcublas.so.*", "libcufft.so.*", "libcurand.so.*", "libcudnn.so.*" ]
  },
  "windows": { "…": "the same keys, Windows values (below)" }
}
```

`windows`: `onnxRuntimeEntries` = `runtimes/win-x64/native/` + `onnxruntime.dll`, `onnxruntime_providers_cuda.dll`,
`onnxruntime_providers_shared.dll`; `wheelLibraryPattern` = `nvidia/**/bin/**/*.dll`; `coreLibrary` = `onnxruntime.dll`;
`providerLibrary` = `onnxruntime_providers_cuda.dll`; `loadOrder` = `cudart64_*.dll`, `nvJitLink_*.dll`, `cublasLt64_*.dll`,
`cublas64_*.dll`, `cufft64_*.dll`, `curand64_*.dll`, `cudnn64_*.dll`. Both wheel patterns use `**` on purpose: CUDA 13
wheels may nest their libraries one level deeper than the old scripts assumed (spec, drift 9).

- [ ] **Step 1: Write the failing tests** (`GpuPackPinsTests` reads the real embedded manifest)
  - `The_id_is_built_from_the_versions_and_is_the_one_installed_packs_carry`: `Id == $"ort-{OnnxRuntimeVersion}+cuda-{nvidia-cuda-runtime}+cudnn-{nvidia-cudnn-cu13}"` and `== "ort-1.32.0+cuda-13.5.76+cudnn-9.29.0.40"`.
  - `Both_platforms_pin_every_component_and_nothing_else`: `Linux.Wheels` names == `Windows.Wheels` names == `Components` names, same order.
  - `Every_wheel_url_names_its_component_version`: the URL's file name contains `$"-{version}-"`; the nupkg URLs end `$".{OnnxRuntimeVersion}.nupkg"`.
  - `Linux_pins_manylinux_x86_64_and_windows_pins_win_amd64`: Linux wheel file names contain `x86_64`; Windows ones end `win_amd64.whl`; nupkg URLs contain `gpu.linux` / `gpu.windows`.
  - `Every_checksum_is_64_lowercase_hex`.
  - `The_onnx_runtime_package_references_equal_the_pack_version`: every `Microsoft.ML.OnnxRuntime*` `PackageReference Version` in `Sholto.StemWorker.csproj` and `Sholto.App.BeatTracking.csproj` == `OnnxRuntimeVersion`.
  - `The_minimum_driver_is_580`.
  - `GpuPackFolderTests` (temp folders, both platforms constructed directly):
    `No_provider_means_not_installed` (`Folder` null, `RuntimeLibraries` empty);
    `With_the_provider_it_finds_the_core_and_the_libraries_in_load_order` (Linux names, then Windows names);
    `An_old_script_marker_reads_as_installed` (`PACK-ID` = id + `"\n"` and id + `"\r\n"` both give `InstalledId == id`);
    `No_marker_means_no_installed_id`.
- [ ] **Step 2: Run; expect FAIL.** `dotnet test tests/Sholto.App.GpuPack.Tests -c Release`
- [ ] **Step 3: Implement** the records, `GpuPackManifestResource` (reads the embedded `gpu-pack.json`),
  `GpuPackManifestFactory` (`System.Text.Json`, camelCase, case-insensitive, throws `InvalidDataException` on a missing
  key), `GpuPackFolder` (today's locator logic, names from the platform), `GpuPackFolderFactory`.
- [ ] **Step 4: Switch the readers.** Stem worker and beat tracker build the folder in their composition roots
  (`StemWorkerCliFactory.Create`, `BeatAnalyzerFactory.Create`) from the manifest; delete the two old locators and
  `StemWorkerOptions.GpuPackVariable`; update `BeatNetworkLoaderTests:36` and the options defaults test.
- [ ] **Step 5: Run** the GpuPack, StemWorker and BeatTracking test projects. Expected: PASS.
- [ ] **Step 6: Full suite once, commit, push, merge.** `refactor: one GPU pack pins file and locator for the installer, stems and beats`

### Task 3: Downloads, archives, processes and console output (wave 1)

**Files:**
- Create: `src/Sholto.App.Setup/Output/{SetupConsole.cs,SetupGlyphs.cs}`, `Processes/ProcessRunner.cs`,
  `Downloads/VerifiedDownloader.cs`, `Archives/{ZipEntryExtractor.cs,TarGzExtractor.cs,IGlobRegexFactory.cs,GlobRegexFactory.cs}`
- Test: `tests/Sholto.App.Setup.Tests/{Output/SetupConsoleTests.cs,Processes/ProcessRunnerTests.cs,Downloads/VerifiedDownloaderTests.cs,Archives/GlobRegexFactoryTests.cs,Archives/ZipEntryExtractorTests.cs,Archives/TarGzExtractorTests.cs}`

**Interfaces:**
- Consumes: Task 1 contracts and `SetupOptions`.
- Produces: `SetupGlyphs(string Ok, string Info, string Warn)`; `SetupConsole(TextWriter output, TextReader input, SetupGlyphs glyphs, bool canAsk) : ISetupConsole`;
  `ProcessRunner : IProcessRunner`; `VerifiedDownloader(HttpClient http, ISetupConsole console, SetupOptions options) : IVerifiedDownloader`;
  `IGlobRegexFactory.Create(string glob) : Regex`; `ZipEntryExtractor(IGlobRegexFactory globs) : IZipEntryExtractor`;
  `TarGzExtractor : ITarGzExtractor`.

- [ ] **Step 1: Write the failing tests**
  - `SetupConsoleTests`: `Lines_carry_the_glyph_then_the_text` (glyphs `✓`, `·`, `✗` → `"  ✓ text"`, `"  · text"`, `"  ✗ text"`);
    `Confirm_is_yes_only_for_y_or_yes` (input `"y"`, `"YES"` true; `""`, `"n"`, end of input false).
  - `ProcessRunnerTests` (`[LinuxOnlyFact]`): `Capture_returns_exit_code_and_output` (`/bin/sh -c "echo hi; exit 3"` → `(3, "hi\n")`);
    `Capture_kills_after_the_timeout` (`sleep 5`, 200 ms → `ExitCode` null); `A_missing_program_is_null`.
  - `VerifiedDownloaderTests` (`StubHttpHandler`, temp folder):
    `A_matching_file_is_kept` (true, bytes on disk);
    `A_checksum_mismatch_deletes_the_file_and_names_both_hashes` (false; no file; a warn line containing `checksum mismatch for <file name> (got <hex>, expected <hex>)`, today's text from sholto-deps.sh:98);
    `A_dropped_connection_is_retried` (throws on attempt 1, succeeds on 2 → true, 2 requests);
    `It_gives_up_after_three_attempts` (3 requests, false);
    `A_404_is_not_retried` (1 request, false);
    `A_stalled_download_is_retried` (body that blocks; `DownloadStallTimeout` 200 ms → false after 3 attempts);
    `No_checksum_skips_the_check`.
  - `GlobRegexFactoryTests`: `nvidia/**/lib/*.so*` matches `nvidia/cudnn/lib/libcudnn.so.9` and `nvidia/cu13/lib/libcudart.so.13`,
    not `nvidia/cudnn/include/cudnn.h`; `nvidia/**/bin/**/*.dll` matches `nvidia/cu13/bin/x86_64/cudart64_13.dll` and
    `nvidia/cudnn/bin/cudnn64_9.dll`; an exact path matches only itself.
  - `ZipEntryExtractorTests` (zip built in the test): `Matching_entries_land_flat` (returns 2, no sub-folders);
    `No_match_writes_nothing_and_returns_zero`; `ExtractAll_keeps_the_layout`.
  - `TarGzExtractorTests` (tarball built with `TarWriter`): `It_keeps_the_layout`; `[LinuxOnlyFact] It_keeps_the_executable_bit` (mode 0755 in → `UnixFileMode.UserExecute` set).
- [ ] **Step 2: Run; expect FAIL.**
- [ ] **Step 3: Implement.** `ProcessRunner`: `UseShellExecute = false`; `RunInteractive` redirects nothing;
  `Capture` merges stdout and stderr. `VerifiedDownloader`: `HttpCompletionOption.ResponseHeadersRead`, stream to the
  destination through `IncrementalHash` (SHA-256), a token that cancels when no bytes arrive for `DownloadStallTimeout`,
  retry on `HttpRequestException`/`IOException`/stall up to `DownloadAttempts`, never on 4xx; delete the file on any failure;
  one `Info` line per file naming it and its size in MB when known. `GlobRegexFactory`: anchored; `**/` = `(?:[^/]+/)*`,
  `*` = `[^/]*`, `?` = `[^/]`, everything else escaped. `ZipEntryExtractor.ExtractFlat`: entry `FullName` against each
  pattern, write `Path.Combine(folder, entry.Name)`, overwrite. `TarGzExtractor`: `GZipStream` + `TarFile.ExtractToDirectory(…, overwriteFiles: true)`.
- [ ] **Step 4: Run** `dotnet test tests/Sholto.App.Setup.Tests -c Release --filter "FullyQualifiedName~Output|FullyQualifiedName~Processes|FullyQualifiedName~Downloads|FullyQualifiedName~Archives"`. Expected: PASS.
- [ ] **Step 5: Full suite once, commit, push, merge.** `feat: verified downloads, archive extraction and console output for sholto-setup`

### Task 4: Linux leaves: apt, libpulse, real-time group, .desktop (wave 1)

**Files:**
- Create: `src/Sholto.App.ExternalTools/{IPipeWireRealtimeGroup.cs,PipeWireRealtimeGroup.cs}`; modify
  `LinuxRealtimeAudioProbe.cs` to use it (behaviour unchanged; `LinuxRealtimeAudioProbeTests` must pass untouched)
- Create in `src/Sholto.App.Setup/`: `Dependencies/LinuxRuntimeDependencies.cs`, `Realtime/{GroupMembershipState.cs,IGroupMembership.cs,LinuxGroupMembership.cs,LinuxRealtimeGroupOffer.cs,NullRealtimeGroupOffer.cs}`,
  `AppMenu/{IDesktopEntryFactory.cs,DesktopEntryFactory.cs,LinuxDesktopEntry.cs}`, `Paths/ProcessEnvironmentPath.cs`
- Test: `tests/Sholto.App.ExternalTools.Tests/PipeWireRealtimeGroupTests.cs`; `tests/Sholto.App.Setup.Tests/{Dependencies/LinuxRuntimeDependenciesTests.cs,Realtime/LinuxGroupMembershipTests.cs,Realtime/LinuxRealtimeGroupOfferTests.cs,AppMenu/DesktopEntryFactoryTests.cs,AppMenu/LinuxDesktopEntryTests.cs}`

**Interfaces:**
- Consumes: `ISetupConsole`, `IProcessRunner`, `IRuntimeDependencies`, `IRealtimeGroupOffer`, `IAppMenuEntry`,
  `IEnvironmentPath`, `InstallLayout`, `SetupOptions` (Task 1); `IExternalToolFinder` (existing).
- Produces:
  - `IPipeWireRealtimeGroup`: `string? Find()` (the group `/etc/security/limits.d/*pw*rlimits*` grants `rtprio` to);
    `string FixCommand(string group)` = `$"sudo usermod -aG {group} $USER"`. `PipeWireRealtimeGroup(string limitsDir)`.
  - `GroupMembershipState { InSession, ListedNotInSession, NotListed, NoGroup }`;
    `IGroupMembership.For(string group) : GroupMembershipState`;
    `LinuxGroupMembership(string groupFile, string procSelfStatus, string userName)` (session groups = the gids on the
    `Groups:` line of `/proc/self/status`; "listed" = the user in the group's member field of `/etc/group`).
  - `LinuxRealtimeGroupOffer(IPipeWireRealtimeGroup group, IGroupMembership membership, IProcessRunner runner, ISetupConsole console, string userName) : IRealtimeGroupOffer`; `NullRealtimeGroupOffer`.
  - `LinuxRuntimeDependencies(IProcessRunner runner, IExternalToolFinder finder, ISetupConsole console, SetupOptions options) : IRuntimeDependencies`.
  - `IDesktopEntryFactory.Create(InstallLayout layout, bool hasIcon) : string`; `LinuxDesktopEntry(IDesktopEntryFactory entries, IProcessRunner runner, IExternalToolFinder finder, string applicationsDir) : IAppMenuEntry`.
  - `ProcessEnvironmentPath : IEnvironmentPath` (this process's PATH).

- [ ] **Step 1: Write the failing tests**
  - `PipeWireRealtimeGroupTests`: `@pipewire - rtprio 95` → `"pipewire"`; a commented line → null; no folder → null;
    `FixCommand("audio") == "sudo usermod -aG audio $USER"`.
  - `LinuxGroupMembershipTests`: four temp-file cases, one per state.
  - `LinuxRealtimeGroupOfferTests` (`RecordingConsole`, `RecordingProcessRunner`): one test per state with today's text from
    sholto-deps.sh:219-238; `Without_a_terminal_it_prints_the_command_and_runs_nothing` (`CanAsk` false → info line
    `Not changing groups automatically. To fix it, run: sudo usermod -aG pipewire $USER`, no call);
    `A_yes_runs_usermod_for_this_user` (`sudo usermod -aG pipewire sebastian`, then the "Added to…" line);
    `A_no_prints_how_to_do_it_later`; `Report_prints_the_verify_line_for_each_state` (sholto-deps.sh:206-209).
  - `LinuxRuntimeDependenciesTests`: `It_updates_then_installs_exactly_the_four_packages`
    (calls `sudo apt-get update -q`, then `sudo apt-get install -y ffmpeg libpulse0 libfontconfig1 libglib2.0-0`);
    `It_links_libpulse_when_only_the_versioned_library_exists` (temp lib dir with `libpulse.so.0` → `sudo ln -sf libpulse.so.0 <dir>/libpulse.so`);
    `It_leaves_an_existing_libpulse_link_alone`; `Without_apt_it_names_the_packages_and_runs_no_sudo`
    (warn `apt-get not found: install ffmpeg, libpulse0, libfontconfig1 and libglib2.0-0 with your package manager`);
    `Success_means_ffmpeg_is_findable` (`finder.Locate("ffmpeg")` null → false; a path → true and ok line `ffmpeg  (<path>)`).
  - `DesktopEntryFactoryTests`: the exact lines of get-sholto.sh:53-61 for `/home/a/sholto`; `Icon=` only with an icon;
    `A_path_with_a_space_is_quoted_in_Exec` (`Exec="/home/a b/sholto/Sholto"`).
  - `LinuxDesktopEntryTests`: writes `<applicationsDir>/sholto.desktop`; runs `update-desktop-database <dir>` only when the finder finds it; a failing run is ignored.
- [ ] **Step 2: Run; expect FAIL.**
- [ ] **Step 3: Implement.** Extract the limits-file read and `FixCommandFor` out of `LinuxRealtimeAudioProbe` into
  `PipeWireRealtimeGroup` and inject it (the parameterless constructor composes the real one). Prompt text: today's
  sholto-deps.sh:230. A distro without the libpulse dir skips the link step silently.
- [ ] **Step 4: Run** the new test classes and `LinuxRealtimeAudioProbeTests`. Expected: PASS.
- [ ] **Step 5: Full suite once, commit, push, merge.** `feat: Linux steps for sholto-setup (apt, libpulse, real-time group, app menu)`

### Task 5: Windows leaves: ffmpeg, User PATH, Start menu, console (wave 1)

**Files:**
- Create in `src/Sholto.App.Setup/`: `Dependencies/{IFfmpegLocator.cs,WindowsFfmpegLocator.cs,WindowsRuntimeDependencies.cs}`,
  `Paths/{UserPathEntries.cs,IUserPathEditor.cs,WindowsUserPathEditor.cs,ISettingChangeBroadcaster.cs,WindowsSettingChangeBroadcaster.cs,WindowsEnvironmentPath.cs}`,
  `AppMenu/{IShellLinkW.cs,ShellLinkCoClass.cs,WindowsStartMenuShortcut.cs}`, `Output/{IConsoleOwnership.cs,WindowsConsoleOwnership.cs,NullConsoleOwnership.cs}`
- Test: `tests/Sholto.App.Setup.Tests/{Dependencies/WindowsFfmpegLocatorTests.cs,Dependencies/WindowsRuntimeDependenciesTests.cs,Paths/UserPathEntriesTests.cs,Paths/WindowsUserPathEditorTests.cs,AppMenu/WindowsStartMenuShortcutTests.cs,Output/ConsoleOwnershipTests.cs}`

**Interfaces:**
- Consumes: Task 1 contracts; `ExternalToolFinder`/`ExternalToolOptionsFactory` (existing).
- Produces:
  - `IFfmpegLocator.Find(string path) : string?` — the real `ffmpeg.exe` (behind a WinGet `Links` symlink, via
    `ResolveLinkTarget(true)`) on the given PATH, else under `<localAppData>/Microsoft/WinGet/Packages/<wingetId>*/**/ffmpeg.exe`.
    `WindowsFfmpegLocator(string localAppData, SetupOptions options)`.
  - `UserPathEntries`: `string? WithFolder(string raw, string folder)` — the new raw value with `folder` appended, or null
    when an entry already equals it after `%VAR%` expansion, case-insensitive, ignoring a trailing `\`.
  - `IUserPathEditor.Add(string folder) : bool`; `WindowsUserPathEditor(string environmentKey, UserPathEntries entries, ISettingChangeBroadcaster broadcaster)`
    (`HKCU\<environmentKey>` `Path`, read with `DoNotExpandEnvironmentNames`, written as `REG_EXPAND_SZ`).
  - `ISettingChangeBroadcaster.EnvironmentChanged()`: `SendMessageTimeoutW(HWND_BROADCAST, WM_SETTINGCHANGE, 0, "Environment", SMTO_ABORTIFHUNG, 5000, out _)`.
  - `WindowsEnvironmentPath : IEnvironmentPath`: Machine PATH `;` User PATH from the registry, expanded.
  - `WindowsRuntimeDependencies(IProcessRunner runner, IFfmpegLocator ffmpeg, IUserPathEditor userPath, IEnvironmentPath path, ISetupConsole console, SetupOptions options) : IRuntimeDependencies`.
  - `WindowsStartMenuShortcut(string programsDir, SetupOptions options) : IAppMenuEntry` — `Sholto.lnk`: target
    `AppExecutable`, working dir `AppDir`, description `ShortcutDescription`; saved through `IPersistFile`
    (`System.Runtime.InteropServices.ComTypes`). `IShellLinkW`: `[ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(InterfaceIsIUnknown)]`,
    full vtable order. `ShellLinkCoClass`: `[ComImport, Guid("00021401-0000-0000-C000-000000000046")]`.
  - `IConsoleOwnership.OwnsConsole() : bool` — Windows: `GetConsoleProcessList` returns 1 (double-clicked); `NullConsoleOwnership` false.

- [ ] **Step 1: Write the failing tests**
  - `UserPathEntriesTests`: appends to `%USERPROFILE%\bin;C:\x` keeping `%USERPROFILE%` literal; null when present as `c:\FF\bin\`; empty raw → just the folder.
  - `WindowsFfmpegLocatorTests` (run on Linux: temp folders and `File.CreateSymbolicLink`): on PATH; behind a symlink → the target; packages fallback; nothing → null.
  - `WindowsRuntimeDependenciesTests`: `Present_ffmpeg_is_put_on_the_user_path_and_not_reinstalled` (no winget call; editor got its folder; ok `ffmpeg  (<path>)`);
    `Missing_winget_explains_and_fails` (today's text from install-deps.ps1:52-55 with the re-run line `.\sholto-setup.exe deps`; false);
    `It_installs_with_the_pinned_winget_id` (`winget install --id Gyan.FFmpeg -e --accept-source-agreements --accept-package-agreements`, then found on the refreshed PATH → true);
    `Still_missing_after_winget_fails` (install-deps.ps1:66-68 text; false).
  - `[WindowsOnlyFact]`: `WindowsUserPathEditorTests` against `Software\SholtoTests\<guid>` (kind stays `ExpandString`, `%VAR%` kept; key deleted after);
    `WindowsStartMenuShortcutTests` (writes to a temp programs dir; reading back through `IShellLinkW.GetPath` gives the exe);
    `ConsoleOwnershipTests.It_answers_without_throwing`.
- [ ] **Step 2: Run; expect FAIL** (the Windows-only ones skip on Linux).
- [ ] **Step 3: Implement.** Natives in a nested `private static class Native` (`user32!SendMessageTimeoutW`,
  `kernel32!GetConsoleProcessList`). The refreshed PATH for the "found after winget" check comes from `IEnvironmentPath`.
- [ ] **Step 4: Run** the new test classes. Expected: PASS on Linux, Windows-only ones skipped.
- [ ] **Step 5: Full suite once, commit, push, merge.** `feat: Windows steps for sholto-setup (winget ffmpeg, user PATH, Start menu)`

### Task 6: Releases: find, lay out, unpack, guard, launch (wave 1)

**Files:**
- Create in `src/Sholto.App.Setup/Releases/`: `ReleaseAsset.cs`, `IReleaseFinder.cs`, `GitHubReleaseFinder.cs`,
  `IInstallLayoutFactory.cs`, `InstallLayoutFactory.cs`, `IAppFolderInstaller.cs`, `AppFolderInstaller.cs`, `IProcessList.cs`,
  `SystemProcessList.cs`, `IRunningAppGuard.cs`, `RunningAppGuard.cs`, `IAppLauncher.cs`, `AppLauncher.cs`,
  `ISelfRelauncher.cs`, `SelfRelauncher.cs`
- Test: `tests/Sholto.App.Setup.Tests/Releases/{GitHubReleaseFinderTests.cs,InstallLayoutFactoryTests.cs,AppFolderInstallerTests.cs,RunningAppGuardTests.cs,AppLauncherTests.cs,SelfRelauncherTests.cs}`

**Interfaces:**
- Consumes: `IVerifiedDownloader`, `IZipEntryExtractor`, `ITarGzExtractor`, `IEnvironmentPath`, `IProcessRunner`,
  `ISetupConsole`, `InstallLayout`, `SetupOptions` (Task 1).
- Produces:
  - `ReleaseAsset(string Tag, Uri Url)`; `IReleaseFinder.FindAsync(string? tag, CancellationToken ct) : Task<ReleaseAsset?>`;
    `GitHubReleaseFinder(HttpClient http, ISetupConsole console, SetupOptions options, string archiveName)` —
    `GET {ReleasesApi}/latest` or `/tags/{tag}`, headers `User-Agent: sholto-setup`, `Accept: application/vnd.github+json`;
    the asset whose `name` equals `archiveName` exactly.
  - `IInstallLayoutFactory.Create(string? dir) : InstallLayout`; `InstallLayoutFactory(SetupOptions options, bool windows, string userProfile, string localAppData)`.
    Linux: root = dir ?? `<home>/sholto`, app dir = root, `ReplaceWholeAppDir` false, exes `Sholto`, `sholto-setup`.
    Windows: root = dir ?? `<localAppData>/Sholto`, app dir = `root/app`, `ReplaceWholeAppDir` true, exes `Sholto.exe`, `sholto-setup.exe`.
    `VersionFile` = `root/.version` on both.
  - `IAppFolderInstaller.InstallAsync(ReleaseAsset asset, InstallLayout layout, CancellationToken ct) : Task<bool>`;
    `AppFolderInstaller(IVerifiedDownloader downloader, IZipEntryExtractor zip, ITarGzExtractor tar, ISetupConsole console, SetupOptions options)` (zip when the URL ends `.zip`).
  - `IProcessList.PathsOf(string processName) : IReadOnlyList<string>`; `IRunningAppGuard.IsRunningFrom(InstallLayout layout) : bool`; `RunningAppGuard(IProcessList processes)`.
  - `IAppLauncher.Launch(InstallLayout layout)`; `AppLauncher(IEnvironmentPath path)` — starts `AppExecutable` in `AppDir`
    with `PATH` = `path.Current()`, does not wait.
  - `ISelfRelauncher`: `bool ShouldRelaunch(InstallLayout layout, string processPath)` (true only when
    `ReplaceWholeAppDir` and `processPath` is under `AppDir`); `int Relaunch(string processPath, IReadOnlyList<string> args)`
    (copy to `<temp>/sholto-setup-<guid>/`, `RunInteractive` there, return its exit code). `SelfRelauncher(IProcessRunner runner)`.

- [ ] **Step 1: Write the failing tests**
  - `GitHubReleaseFinderTests` (`StubHttpHandler`, canned API JSON with three assets):
    `Latest_picks_the_asset_named_exactly` (tag + URL); `A_tag_asks_for_that_tag` (request path ends `/tags/v1.5.0-rc.1`);
    `No_release_says_so` (404 → null, warn `no release yet - see https://github.com/freedomfirst26/sholto/releases`);
    `Rate_limited_says_try_later` (403 → null, warn contains `rate limit`);
    `A_release_without_the_archive_says_which` (null, warn names tag and archive);
    `No_network_says_so` (handler throws → null, warn starts `could not reach GitHub to find the latest release`).
  - `InstallLayoutFactoryTests`: both OSes, with and without `dir` (exact paths).
  - `AppFolderInstallerTests` (downloader fake writes an archive built in the test):
    `Windows_swaps_the_app_folder_and_keeps_its_neighbours` (old `app/stale.dll` gone; `root/library.db` kept; no `app-new-*` left);
    `Linux_unpacks_over_and_keeps_other_files` (`~/sholto/notes.txt` kept, files replaced by rename);
    `Linux_removes_the_retired_scripts` (an old `install-deps.sh` and `sholto-deps.sh` in the root are gone afterwards, so no
    second installer with old pins stays behind);
    `An_archive_without_Sholto_is_refused` (false, old app untouched, warn `the release archive has no Sholto at its root`);
    `The_version_file_is_removed_before_the_swap` (so an interrupted update re-runs);
    `A_failed_download_touches_nothing`.
  - `RunningAppGuardTests`: a Sholto under the app dir → true; one elsewhere → false; Windows path comparison ignores case.
  - `AppLauncherTests` (`[LinuxOnlyFact]`: a fake `Sholto` shell script writes `$PATH` to a file) → the file holds the fake `IEnvironmentPath` value.
  - `SelfRelauncherTests`: `ShouldRelaunch` truth table (swap layout inside/outside, overlay layout inside).
- [ ] **Step 2: Run; expect FAIL.**
- [ ] **Step 3: Implement.** Stage at `root/app-new-<guid>` (same volume as the app dir, so the final step is a rename),
  download beside it; delete stage and download in `finally`. Linux overlay: move every staged file onto its target with
  `File.Move(…, overwrite: true)` (a rename, safe for a running executable; never copy over), create directories as
  needed, then make `Sholto`, `sholto-stems` and `sholto-setup` executable if the archive lost the bit, then delete each of
  `RetiredLinuxFiles` from the root (Windows needs nothing: the whole `app` folder is replaced).
  `SystemProcessList` reads `MainModule.FileName`, skipping processes that deny access.
- [ ] **Step 4: Run** `--filter "FullyQualifiedName~Releases"`. Expected: PASS.
- [ ] **Step 5: Full suite once, commit, push, merge.** `feat: release lookup and app-folder install for sholto-setup`

### Task 7: The app points at sholto-setup (wave 1)

**Files:**
- Modify: `src/Sholto.App.ExternalTools/ExternalToolOptions.cs` (add `public string SetupCommand { get; init; } = "";`),
  `ExternalToolOptionsFactory.cs` (Linux `"./sholto-setup"`, Windows `".\\sholto-setup.exe"`; `FromEnvironment` carries it;
  its doc comments at lines 30 and 55 stop naming `sholto-deps.sh`: the installer now calls `ExternalToolFinder` itself),
  `ToolSet.cs` (`Check()` gives every catalog tool `InstallCommand = SetupCommand` when non-empty)
- Modify: `src/Sholto.Interface.MainUI/ViewModels/SystemReportCapability.cs`: delete `InstallerCommand` and rewrite the
  comment above it (line 15) to say the command comes from `ToolStatus.InstallCommand`; `fix = preferred.InstallCommand`;
  a missing Stems or Transcode card with a command reads `To fix: run this in the Sholto folder.`; with no command, no fix box
- Test: `ExternalToolOptionsTests.cs` (+ `ToolSetCheckTests.cs` if no ToolSet test file exists), `SystemReportViewModelTests.cs:160-170`
- Re-capture `pictures/system-report.webp` with the MainUI harness (`tools/Sholto.Interface.MainUI.Harness/DocScreenshots/capture.sh`)

**Interfaces:**
- Consumes: `ExternalToolNames.Setup` (Task 1).
- Produces: `ExternalToolOptions.SetupCommand`; `ToolStatus.InstallCommand` set for `sholto-stems` and `ffmpeg`.

- [ ] **Step 1: Write the failing tests**
  - `Linux_setup_command_runs_from_the_sholto_folder` (`"./sholto-setup"`); `Windows_setup_command_is_the_exe` (`".\\sholto-setup.exe"`);
    `Environment_overrides_keep_the_setup_command`.
  - `Check_gives_each_tool_the_setup_command` (stems and ffmpeg presences carry it).
  - `Stem_worker_missing_points_at_sholto_setup_and_says_what_is_lost` (replaces the `./install.sh` test: `FixCommand == "./sholto-setup"`,
    `FixLabel == "To fix: run this in the Sholto folder."`); the beat-model test is unchanged.
- [ ] **Step 2: Run; expect FAIL.** **Step 3: Implement.** **Step 4: Run** the two test classes; PASS.
- [ ] **Step 5: Re-capture the screenshot** and look at it. If the harness cannot run in the cloud session, keep the old
  picture and say so in the commit body (Task 12 lists it as open).
- [ ] **Step 6: Full suite once, commit, push, merge.** `fix: the system report points at sholto-setup, not install.sh`

### Task 8: The GPU pack installer and the pins check (wave 2, after Tasks 2 and 3)

**Files:**
- Create in `src/Sholto.App.Setup/Gpu/`: `IGpuDriverProbe.cs`, `NvidiaSmiDriverProbe.cs`, `GpuPackInstaller.cs`, `GpuPinChecker.cs`
- Test: `tests/Sholto.App.Setup.Tests/Gpu/{NvidiaSmiDriverProbeTests.cs,GpuPackInstallerTests.cs,GpuPinCheckerTests.cs}`

**Interfaces:**
- Consumes: `GpuPackManifest`, `GpuPackPlatform`, `IGpuPackFolder` (Task 2); `IVerifiedDownloader`, `IZipEntryExtractor` (Task 3); Task 1 contracts.
- Produces:
  - `IGpuDriverProbe.MajorVersion() : int?`; `NvidiaSmiDriverProbe(IProcessRunner runner, SetupOptions options)` —
    `nvidia-smi --query-gpu=driver_version --format=csv,noheader`, first line, digits before the first `.`.
  - `GpuPackInstaller(GpuPackManifest manifest, GpuPackPlatform platform, IGpuPackFolder folder, IGpuDriverProbe driver, IVerifiedDownloader downloader, IZipEntryExtractor zip, ISetupConsole console) : IGpuPackInstaller`.
    `Status()` → one line: `GPU pack installed (<id>)` / `GPU pack not installed` / `no NVIDIA GPU driver` / `NVIDIA driver <n> is older than 580`.
  - `GpuPinChecker(GpuPackManifest manifest, IVerifiedDownloader downloader, IZipEntryExtractor zip, ISetupConsole console) : IGpuPinChecker` —
    for every file of `manifest.For(os)`: download to a temp folder, check the hash, then extract what the installer
    would take (the nupkg entries; the wheel pattern) into a scratch folder and count it; one line per file
    (`<name>: ok, <n> libraries`); delete everything; true when every hash matches and every count is above zero
    (the nupkg: all entries). This is how the never-run Windows pins and patterns get checked from Linux.

`InstallAsync` order (today's sholto-deps.sh:105-149, texts from its lines 108, 112, 115, 121, 131, 139, 148):
`skip` → info `GPU pack skipped (--no-gpu)`, Skipped · no driver → Skipped · driver < min → Skipped ·
`folder.InstalledId == manifest.Id` → AlreadyInstalled · otherwise: download and stage under the **parent of**
`folder.Target` (`gpu-download-<guid>`, `gpu-stage-<guid>`: same volume, so the final `Directory.Move` is a rename);
the nupkg must yield every `OnnxRuntimeEntries` file; each wheel must yield at least one file for
`WheelLibraryPattern`; then `PACK-ID` = id + `"\n"`, delete the old target, move the stage in → Installed. Any failure:
warn `GPU pack: <name> failed — stems stay on the CPU` → Failed, old pack untouched. Always delete both temp folders;
cancellation cleans up and rethrows.

- [ ] **Step 1: Write the failing tests** (fake downloader writes zips built in the test; real `ZipEntryExtractor`)
  - `NvidiaSmiDriverProbeTests`: `"580.95.05\n"` → 580; empty → null; exit 9 → null; not startable → null.
  - `GpuPackInstallerTests`: `Skip_says_so_and_downloads_nothing`; `No_driver_stays_on_the_cpu`; `An_old_driver_stays_on_the_cpu` (575);
    `An_old_script_pack_is_already_installed` (marker with CRLF; no download);
    `A_fresh_install_lands_flat_with_the_marker` (every expected file in `Target`, `PACK-ID` == id, no `gpu-stage-*`/`gpu-download-*` left);
    `It_stages_beside_the_target` (every download destination's directory is under `Target`'s parent);
    `A_checksum_failure_mid_pack_leaves_the_old_pack_and_no_staging` (5th file fails: old `Target` content byte-identical, warn names the wheel, Failed);
    `A_wheel_with_no_matching_library_fails_and_writes_no_marker` (wheel holds only `nvidia/cu13/include/x.h`);
    `A_nupkg_missing_an_entry_fails`; `Status_names_each_state`.
  - `GpuPinCheckerTests`: all match → true and one ok line per file with its library count; one mismatch → false and its
    name in a warn line; a wheel with no matching library → false; nothing left in temp.
- [ ] **Step 2: Run; expect FAIL.** **Step 3: Implement.** **Step 4: Run** `--filter "FullyQualifiedName~Gpu"`; PASS.
- [ ] **Step 5: Full suite once, commit, push, merge.** `feat: GPU pack installer and pins check in C#`

### Task 9: The one flow and verify (wave 2, after Tasks 4, 5 and 6)

**Files:**
- Create: `src/Sholto.App.Setup/Flow/{ISetupFlow.cs,SetupFlow.cs}`, `Verification/{SelfTestResult.cs,IStemSelfTest.cs,StemSelfTest.cs}`
- Test: `tests/Sholto.App.Setup.Tests/Flow/SetupFlowTests.cs`, `Verification/StemSelfTestTests.cs`

**Interfaces:**
- Consumes: Task 1 contracts; `IReleaseFinder`, `IInstallLayoutFactory`, `IRunningAppGuard`, `IAppFolderInstaller`, `IAppLauncher` (Task 6).
- Produces:
  - `SelfTestResult(bool Ok, string Detail)`; `IStemSelfTest.Run(string appDir) : SelfTestResult`;
    `StemSelfTest(IProcessRunner runner, ISetupConsole console, SetupOptions options, string stemWorkerFileName)` —
    `<appDir>/<stemWorkerFileName> --self-test` captured with `SelfTestTimeout`; ok when exit 0 and the last non-empty
    line starts `self-test ok`; detail and the info line before it are today's text (sholto-deps.sh:163-170).
  - `ISetupFlow`: `Task<int> InstallAsync(SetupRequest request, CancellationToken ct)`, `Task<int> DepsAsync(SetupRequest request, CancellationToken ct)`,
    `Task<int> VerifyAsync(SetupRequest request, string appDir, CancellationToken ct)`, `Task<int> CheckPinsAsync(GpuPackOs os, CancellationToken ct)`.
  - `SetupFlow(IReleaseFinder finder, IInstallLayoutFactory layouts, IRunningAppGuard guard, IAppFolderInstaller folder, IRuntimeDependencies runtime, IGpuPackInstaller gpu, IRealtimeGroupOffer realtime, IAppMenuEntry menu, IAppLauncher launcher, IStemSelfTest stems, IGpuPinChecker pins, ISetupConsole console) : ISetupFlow`.

The rules (the part of the spec this class exists for):
- **Install:** heading `Sholto — install` · running from the app dir → warn `Sholto is running from <AppDir> - close Sholto
  and run this again.`, exit 1 · find (null → exit 1) · **current** = first line of `VersionFile` == tag and
  `AppExecutable` exists → info `<tag> is already installed in <AppDir>`, skip download and tools · otherwise info
  `downloading <tag> into <AppDir>`, install the folder (false → exit 1), then the tools (as Deps, without its heading)
  · write the menu entry always · if the tools failed: warn `Sholto is installed, but its tools are not ready (see
  above). Fix the problem, then run: <SetupExecutable> deps`, no `.version`, no launch, exit 1 · else write
  `VersionFile` = tag (when not current) · ok `done: <AppExecutable>`, info `Next time, open Sholto from your app menu,
  or run: <AppExecutable>` · launch unless `NoRun` · exit 0.
- **Deps:** heading `Sholto — runtime dependencies` · runtime tools · GPU pack (`skip` = `NoGpu`; any outcome is fine)
  · real-time offer · ok `Done.` · exit 0 when the runtime tools succeeded, else 1.
- **Verify:** heading `Sholto — verify` · stems: ok `stems working  (<detail>) — test separation produced 4 stems`;
  broken with `NoStems` → info `stems not working  (<detail>) — fine with --no-stems, stems are off`; broken → warn
  `stems NOT working  (<detail>) — stems will be missing`, exit 1 · then `realtime.Report()` · then info `gpu.Status()`.
- **CheckPins:** 0 when `pins.CheckAsync` is true, else 1.

- [ ] **Step 1: Write the failing tests** (fakes append to one shared call log; temp root for the version file)
  - `A_fresh_install_runs_every_step_in_order` (log `guard, find, folder, runtime, gpu, realtime, menu, launch`; `.version` == tag).
  - `A_current_install_skips_download_and_tools` (`guard, find, menu, launch`).
  - `Failed_tools_write_the_menu_but_not_the_version_and_do_not_launch` (exit 1; warn ends `sholto-setup deps`).
  - `A_gpu_pack_failure_is_not_fatal` (exit 0; `.version` written).
  - `A_running_sholto_stops_everything` (exit 1; log `guard` only).
  - `No_release_is_a_failure`; `A_failed_download_leaves_no_version_and_runs_no_tools`.
  - `No_run_does_not_launch`; `No_gpu_asks_the_installer_to_skip`.
  - `Deps_runs_tools_then_gpu_then_realtime`; `Deps_fails_only_when_the_tools_fail`.
  - `Verify_passes_when_stems_work`; `Verify_fails_when_stems_are_broken`; `No_stems_turns_the_failure_into_a_note`;
    `Verify_reports_realtime_and_the_gpu_pack`.
  - `StemSelfTestTests` (`RecordingProcessRunner`): ok line → Ok; exit 0 with another last line → not Ok; no worker file →
    detail `sholto-stems not found beside Sholto`, no process run.
- [ ] **Step 2: Run; expect FAIL.** **Step 3: Implement.** **Step 4: Run** `--filter "FullyQualifiedName~Flow|FullyQualifiedName~Verification"`; PASS.
- [ ] **Step 5: Full suite once, commit, push, merge.** `feat: one install flow for Linux and Windows`

### Task 10: The `sholto-setup` command line and composition root (wave 3, after Tasks 8 and 9)

**Files:**
- Replace: `src/Sholto.Setup/Program.cs`
- Create in `src/Sholto.Setup/Cli/`: `SetupUsageException.cs`, `ISetupArgumentsFactory.cs`, `SetupArgumentsFactory.cs`,
  `ISetupFlowFactory.cs`, `SetupFlowFactory.cs`, `ISetupCli.cs`, `SetupCli.cs`, `ISetupCliFactory.cs`, `SetupCliFactory.cs`
- Test: `tests/Sholto.App.Setup.Tests/Cli/{SetupArgumentsFactoryTests.cs,SetupCliTests.cs,SetupCliFactoryTests.cs}`

**Interfaces:**
- Consumes: everything above.
- Produces:
  - `ISetupArgumentsFactory.Create(IReadOnlyList<string> args, bool besideSholto, string? sholtoDir) : SetupRequest`
    (throws `SetupUsageException` with a one-line reason). Verbs `install`, `deps`, `verify`, `check-pins`, `help`/`--help`/`-h`;
    none → `Deps` when beside Sholto, else `Install`. Options as in the spec's command line; `--dir` beats `SHOLTO_DIR`;
    `--os` defaults to this OS.
  - `ISetupFlowFactory.Create(SetupRequest request) : ISetupFlow` — **the only OS switch**: Linux or Windows leaves, a
    console with glyphs `✓ · ✗` (Linux) or `[ok] - [x]` (Windows) and `CanAsk` = not `AssumeYes`, `CI` unset, stdin not
    redirected; one `HttpClient` (`Timeout` infinite: the downloader owns stall detection); the manifest from Task 2.
  - `ISetupCli.RunAsync(string[] args, CancellationToken ct) : Task<int>`; `SetupCli(ISetupArgumentsFactory arguments, ISetupFlowFactory flows, IInstallLayoutFactory layouts, ISelfRelauncher relauncher, IConsoleOwnership ownership, TextWriter output, TextReader input, string appFolder, string processPath, string? sholtoDir)`.
    Usage error → the reason and the usage text, exit 2 · help → usage, exit 0 · install with
    `relauncher.ShouldRelaunch` → `Relaunch` with the original args and return its code · else dispatch to the flow ·
    finally, when `ownership.OwnsConsole()`: `Press Enter to close.` and read one line.
  - `ISetupCliFactory.Create() : ISetupCli`. `Program.Main` (static, forced): UTF-8 console output, Ctrl+C cancels,
    `return await new SetupCliFactory().Create().RunAsync(args, token);`.

- [ ] **Step 1: Write the failing tests**
  - `SetupArgumentsFactoryTests`: `No_verb_beside_Sholto_is_deps`; `No_verb_elsewhere_is_install`; one test per option;
    `Dir_beats_SHOLTO_DIR`; `SHOLTO_DIR_is_the_fallback`; `A_missing_value_is_a_usage_error`; `An_unknown_option_is_a_usage_error`;
    `Os_must_be_linux_or_windows`.
  - `SetupCliTests`: `A_usage_error_exits_2_with_the_usage`; `Help_exits_0`;
    `Install_from_inside_the_swapped_folder_reruns_from_a_copy` (relauncher got the args; flow not called);
    `A_double_clicked_console_waits_for_Enter`; `A_shared_console_does_not_wait`.
  - `SetupCliFactoryTests.It_builds_on_this_OS_without_touching_the_network` (Create + `SetupFlowFactory.Create` for each verb; no HTTP handler call).
- [ ] **Step 2: Run; expect FAIL.** **Step 3: Implement.** **Step 4: Run** `--filter "FullyQualifiedName~Cli"`; PASS.
- [ ] **Step 5: Check the real pins from the cloud** (no hardware): `dotnet run --project src/Sholto.Setup -c Release -- check-pins --os linux`
  and `-- check-pins --os windows` (about 2 GB each). Paste both outputs (one line per file with its library count)
  into the commit body. Any failure: report it back with the output; do not re-pin in this task.
- [ ] **Step 6: Full suite once, commit, push, merge.** `feat: sholto-setup command line`

### Task 11: Release packaging and the two remaining scripts (wave 3)

**Files:**
- Rewrite: `get-sholto.sh` (exact text below), `install.sh`
- Delete: `install-deps.sh`, `sholto-deps.sh`, `get-sholto.ps1`, `install-deps.ps1`, `sholto-deps.ps1`,
  `tests/Sholto.App.ExternalTools.Tests/WindowsInstallerScriptsTests.cs`
- Modify: `.github/workflows/release.yml`
- Test: `tests/Sholto.App.Setup.Tests/Packaging/ReleaseScriptsTests.cs`

`get-sholto.sh`, in full:

```bash
#!/usr/bin/env bash
# Sholto: fetch the installer, sholto-setup, and run it. Everything else is in sholto-setup (the same C# on Windows).
#   curl -fsSL https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.sh | bash
# Options pass through: ... | bash -s -- --no-run. SHOLTO_DIR=/path installs somewhere other than ~/sholto.
set -euo pipefail
url="https://github.com/freedomfirst26/sholto/releases/latest/download/sholto-setup-linux-x64"
dir="${XDG_CACHE_HOME:-$HOME/.cache}/sholto"   # not /tmp: it can be mounted noexec
mkdir -p "$dir"
curl -fL --progress-bar -o "$dir/sholto-setup" "$url"
chmod +x "$dir/sholto-setup"
# Under curl | bash, stdin is this script, so sudo could not read a password: hand over the terminal when there is one.
if (exec </dev/tty) 2>/dev/null; then
  exec "$dir/sholto-setup" install "$@" </dev/tty
else
  exec "$dir/sholto-setup" install --yes "$@"
fi
```

`install.sh` keeps: the `cd` to the repo root, the .NET 10 SDK step (today's lines 53-72, with `dotnet-sdk-10.0` the
only apt package), and the two publishes into `dist/linux-x64`; adds a third publish of `src/Sholto.Setup` (same flags
as the stem worker); ends with `exec "$DIST/sholto-setup" deps "$@"`. `--verify` → `exec "$DIST/sholto-setup" verify`.
No sourcing, no GPU pack, no group step of its own.

release.yml: in the matrix, replace `scripts:` with `setup: sholto-setup` / `sholto-setup.exe` and
`setup_asset: sholto-setup-linux-x64` / `sholto-setup-windows-x64.exe`; add env `SETUP_ASSET`; add a step "Publish the
installer" after the stem worker (`dotnet publish src/Sholto.Setup/Sholto.Setup.csproj -c Release -r ${{ matrix.rid }}
--self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o dist`); in Package, drop
`${{ matrix.scripts }}` and copy `dist/${{ matrix.setup }}` to `$SETUP_ASSET`; attach `${{ env.SETUP_ASSET }}` too.

- [ ] **Step 1: Write the failing tests** (`ReleaseScriptsTests`, reading files from the repo root)
  - `No_powershell_script_is_left` (no `*.ps1` outside `bin`, `obj`, `.git`).
  - `Release_publishes_the_installer_for_both_platforms` (release.yml publishes `src/Sholto.Setup` and names both setup assets).
  - `Setup_downloads_the_archive_names_release_publishes` (for each matrix entry, `sholto-{platform}.{ext}` equals
    `SetupOptions.LinuxArchive` / `WindowsArchive`; replaces the old ps1 filter test).
  - `The_bootstrap_fetches_the_linux_installer` (get-sholto.sh contains `releases/latest/download/sholto-setup-linux-x64`).
  - `The_bootstrap_stays_a_bootstrap` (get-sholto.sh at most 25 lines; no `apt-get`, `sha256`, `tar `, `usermod`, `.desktop`).
  - `Install_sh_hands_over_to_sholto_setup` (contains `sholto-setup" deps`; no `ffmpeg`, `sholto-deps`, `install-deps`).
- [ ] **Step 2: Run; expect FAIL.** **Step 3: Rewrite, delete, edit.** **Step 4: Run** `--filter "FullyQualifiedName~Packaging"`; PASS.
  Run `shellcheck get-sholto.sh install.sh` when available.
- [ ] **Step 5: Prove the workflow commands:** run the publish command for `linux-x64` and `win-x64` locally; record each
  `sholto-setup` size in the commit body (the spec estimates 30-35 MB).
- [ ] **Step 6: Full suite once, commit, push, merge.** `feat: ship sholto-setup in both releases; drop the PowerShell and deps scripts`

### Task 12: Docs, site and the last stale names (wave 3)

**Files:**
- Modify: `README.md` (Linux install: the one-line `curl … get-sholto.sh | bash` stays; any `install-deps.sh`/`.ps1` line goes;
  "re-run the dependencies" becomes `./sholto-setup`); `docs/install.md` (rewrite the Linux section around `sholto-setup`:
  `./sholto-setup` = deps, `./sholto-setup verify`, `--no-gpu`, `--yes`, `SHOLTO_DIR`; add a **Windows (preview)** section with
  the PowerShell one-liner from the spec, `.\sholto-setup.exe`, `.\sholto-setup.exe verify`, the SmartScreen note, and the
  "not yet proven on hardware" line; `What it needs` lists ffmpeg (required) and the GPU pack (optional) once for both OSes)
- Modify: `site/index.html` (the install commands; the FAQ's `bash install-deps.sh --verify` → `./sholto-setup verify`;
  "Does it run on Windows?" stays "Not yet" until Task 13 passes), `docs/features.md` (the one script mention),
  `THIRD-PARTY-NOTICES.md` (the GPU pack is fetched by `sholto-setup`), `TODO.md:8` (the PowerShell installers are gone;
  Windows still waits on Task 13), `CLAUDE.md` (Releases: the archives carry `sholto-setup` instead of the scripts, and
  `sholto-setup-linux-x64` / `sholto-setup-windows-x64.exe` are attached; Keep docs in sync: "add it to `install.sh`" becomes
  "add it to `SetupOptions` and the OS's `IRuntimeDependencies`"; Repository layout: rows for the three new projects;
  tests count), `CHANGELOG.md` (Unreleased › Housekeeping: rewrite the "Windows builds return … with its PowerShell
  installers" line to "one installer, `sholto-setup`, on Linux and Windows"; Improved: "the installer retries a dropped
  download and leaves your old GPU pack alone if one fails"; earlier released sections are history: leave them)
- Modify (source comments and messages only): `src/Sholto.App.Analysis/Stems/StemPaths.cs:10` (drop the
  `sholto-deps.sh` sentence: the self-test is the stem worker's own), `src/Sholto.App.ExternalTools/ExternalToolFinder.cs:16-17`
  (drop the "mirrors this order" sentence: `sholto-setup` calls this class), `src/Sholto.App.Audio/FfmpegDecodeStrategy.cs:12,64`
  (message: `ffmpeg was not found. Run ./sholto-setup in the Sholto folder, or install ffmpeg, and try again.`; keep the
  exception type)
- Test: `tests/Sholto.App.Setup.Tests/Packaging/DocsInstallCommandsTests.cs`

- [ ] **Step 1: Write the failing tests** (`DocsInstallCommandsTests`, reading the repo's text files)
  - `No_doc_names_a_deleted_script`: `README.md`, `docs/install.md`, `docs/features.md`, `site/index.html`,
    `THIRD-PARTY-NOTICES.md`, `CLAUDE.md` and every `src/**/*.cs` contain none of `install-deps`, `sholto-deps`, `.ps1`.
  - `Install_doc_shows_the_windows_one_liner`: `docs/install.md` contains `releases/latest/download/sholto-setup-windows-x64.exe`
    and `sholto-setup.exe install`.
  - `The_linux_one_liner_is_the_same_everywhere`: the `curl -fsSL … get-sholto.sh | bash` line in `README.md`,
    `docs/install.md` and `site/index.html` equals the usage line in `get-sholto.sh`.
- [ ] **Step 2: Run; expect FAIL.** **Step 3: Edit the files above.** **Step 4: Run** `--filter "FullyQualifiedName~DocsInstallCommands"`; PASS.
  `CHANGELOG.md` history and `docs/plans/**` are not scanned.
- [ ] **Step 5: Full suite once, commit, push, merge.** `docs: install with sholto-setup on Linux and Windows`

### Task 13: Prove it on hardware (V, after an RC tag carrying Tasks 1-12)

Needs Sebastian's PCs; nothing here is code. The desktop agent runs it with him and records each result (pass, fail,
what it printed) in the RC's branch doc › Findings. A failure becomes a fix on the release branch (CLAUDE.md › Releases,
step 2).

**Use the RC's own URLs.** The documented one-liners cannot test an RC: `releases/latest` skips prereleases (it would
fetch the last final release, which has no `sholto-setup`), and `get-sholto.sh` is read from `main`. So, with
`<rc>` = the RC tag: Windows `iwr https://github.com/freedomfirst26/sholto/releases/download/<rc>/sholto-setup-windows-x64.exe
-OutFile $env:TEMP\sholto-setup.exe -UseBasicParsing; & $env:TEMP\sholto-setup.exe install --tag <rc>`; Linux the same
with `sholto-setup-linux-x64`, `chmod +x`, then `./sholto-setup-linux-x64 install --tag <rc>`. After the final release, run
each documented one-liner once more (two lines; they must fetch the release just made).

**Windows 11 PC with an NVIDIA GPU (driver 580 or newer):**
- [ ] Fresh install: run the PowerShell one-liner from `docs/install.md` with no Sholto and no ffmpeg present. Note what
  SmartScreen or Defender shows for an unsigned exe started from PowerShell (record it; it is a note, not a blocker).
- [ ] ffmpeg arrives through winget; a **new** terminal finds `ffmpeg`; Sholto launched by the installer finds it too.
- [ ] Start menu has **Sholto**; it opens the app; `%LOCALAPPDATA%\Sholto\.version` holds the RC tag.
- [ ] GPU pack lands in `%LOCALAPPDATA%\sholto\gpu` with `PACK-ID`; `.\sholto-setup.exe verify` ends `stems working … self-test ok (cuda)`.
  If it says `cpu`: record which DLL is missing from the pack (this is where an unproven Windows wheel layout shows up).
- [ ] Run the one-liner again: "already installed", no download. Run it with Sholto open: refuses with the close message.
- [ ] Double-click `sholto-setup.exe` in Explorer: it runs `deps` and waits for Enter before closing.

**Linux desktop (the existing install, pack from the old scripts):**
- [ ] The RC's `install --tag <rc>`: updates `~/sholto` in place, keeps the library, removes the old `install-deps.sh` and
  `sholto-deps.sh`, says the GPU pack is already installed (no 2 GB download).
- [ ] The real-time group prompt appears only when not in the group; the sudo prompt reads from the terminal.
- [ ] The app menu entry still opens Sholto; `./sholto-setup verify` passes with `cuda`.
