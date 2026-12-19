# Installers in C#: drop the PowerShell scripts (design)

**Decision (Sebastian, 2026-12-19):** drop the PowerShell installer scripts, so the Windows and Linux installers can no
longer drift. This document reads every installer script and everything that calls it, says what moves into C#, what
script (if any) must stay and why, and how the result is tested. The task-by-task plan is [plan.md](plan.md).

Base: `origin/develop` at 28aa55db (after #18, the Windows comeback). Context: the "Internalize into C#" table and
B5 in `docs/plans/windows-parity/README.md` (branch `docs/windows-parity-plan`), and B5/B10 in
`~/.claude/plans/sholto-windows-third-party.md`.

## Summary

- **One C# installer, `sholto-setup`**, a console program shipped beside `Sholto` and `sholto-stems` in both release
  archives and also as a standalone release asset. It does everything the six scripts do today: find and download a
  release, replace the app folder, install the runtime tools, install the GPU pack, offer the PipeWire real-time group,
  write the app-menu entry, run the self-test, launch.
- **One flow, per-OS leaves.** The sequence (and its rules: when `.version` is written, when to refuse, what is fatal)
  is one class used on both OSes. Only the leaf steps differ (apt vs winget, `.desktop` vs Start-menu `.lnk`), each
  behind an interface, chosen once in the setup's composition root.
- **One pins file**, `src/Sholto.App.GpuPack/gpu-pack.json`, embedded in a tiny shared library that the installer, the
  stem worker and the beat tracker all read. The two hand-copied GPU pack locators become one class.
- **No `.ps1` remains.** The Windows one-liner downloads `sholto-setup-windows-x64.exe` and runs it; there is no script
  file to keep in step. Nothing working breaks: `main` has had no `.ps1` since d455aea6, so the one-liner in the
  v1.4.2 notes already 404s.
- **Two thin Linux scripts stay**, neither with a Windows twin: `get-sholto.sh` (about 15 lines: fetch
  `sholto-setup`, hand it the terminal) because the `curl | bash` URL is published and `sudo` needs `/dev/tty`; and
  `install.sh` (build from source) because it must install the .NET SDK before any C# can run.

## What the scripts do today

Line numbers are at 28aa55db.

| Step | Linux | Windows |
|---|---|---|
| Find the release | GitHub API + sed (get-sholto.sh:21-24) | GitHub API, 404 = "no release" (get-sholto.ps1:39-51) |
| Skip when current | `.version` == tag (sh:26) | `.version` == tag and Sholto.exe exists (ps1:56) |
| Refuse while Sholto runs | no | yes (ps1:34-36) |
| Download, unpack | tar over `~/sholto` (sh:29-35) | stage, Unblock-File, replace `app\` (ps1:60-81) |
| Write `.version` | before the tools step (sh:36) | only if the tools step exits 0 (ps1:99-104) |
| Runtime tools | sudo apt ffmpeg unzip libpulse0 libfontconfig1 libglib2.0-0 curl wget (install-deps.sh:52-53) | winget Gyan.FFmpeg, real path, User PATH (install-deps.ps1:49-75) |
| libpulse.so link | sudo ln -sf (install-deps.sh:58-60) | n/a |
| GPU pack | curl, sha256sum, unzip (sholto-deps.sh:105-149) | Invoke-WebRequest, .NET zip (sholto-deps.ps1:195-226) |
| Real-time group | offer usermod (sholto-deps.sh:216-241) | n/a (parity doc C10) |
| Menu entry | `~/.local/share/applications/sholto.desktop` (sh:49-65) | Start-menu `Sholto.lnk` via WScript.Shell (ps1:89-97) |
| Launch | `exec ./Sholto` (sh:69-73) | refresh PATH, Start-Process (ps1:109-115) |
| Verify | stems self-test + real-time line (sholto-deps.sh:248-257) | stems self-test, `-NoStems` (sholto-deps.ps1:254-262) |
| From source | install.sh: .NET SDK, the steps above, publish | none |

**Callers.** README.md (Linux install), docs/install.md, site/index.html (install panel, FAQ), CLAUDE.md (release
packaging; "new dependency: add it to install.sh"), TODO.md:8, THIRD-PARTY-NOTICES.md, docs/features.md (alt text of
`pictures/system-report.webp`), CHANGELOG.md (released history, not edited), release.yml (matrix `scripts:` copied
into each archive), tests (`WindowsInstallerScriptsTests`, `SystemReportViewModelTests:168`), app code
(`SystemReportCapability.InstallerCommand = "./install.sh"`, the `FfmpegDecodeStrategy` error message, comments in
`ExternalToolFinder`, `ExternalToolOptionsFactory`, `StemPaths`, `IGpuPackLocator`, `IBeatGpuPack`, two csproj files).
ci.yml does not call them; its Windows job runs the suite, which includes the PowerShell parse test.

## The drift is already there

Found by reading, at 28aa55db.

1. **`.version` timing.** Linux writes it before the tools step (get-sholto.sh:36), Windows only after it succeeds.
   On Linux a failed apt run is never retried by re-running the one-liner: it says "already installed" until the next
   release (workaround: `bash install-deps.sh`).
2. **Running app.** Only Windows refuses to overwrite a running Sholto.
3. **Old files.** Linux unpacks over the previous release, so removed files linger; Windows replaces `app\`.
4. **Verify.** `-NoStems` exists only on Windows; the real-time line only on Linux; the stem worker is searched
   beside the script, in `dist/linux-x64` and on PATH on Linux (sholto-deps.sh:71-77), beside the script only on Windows.
5. **Pins.** The parity test compares only two values (min driver, pack id). The seven per-OS downloads (nupkg + six
   wheels, URL + hash each) are independent hand-copied pins, and the ONNX Runtime 1.32.0 package references in
   StemWorker/BeatTracking are tied to the pack only by a comment (Sholto.App.BeatTracking.csproj:14).
6. **Two env vars for one folder.** The installer and the beat tracker read `SHOLTO_GPU_DIR` (sholto-deps.sh:34,
   BeatAnalyzerFactory.cs:30); the stem worker reads `SHOLTO_GPU_PACK` (StemWorkerOptions.cs:47). Setting
   `SHOLTO_GPU_DIR` moves the pack for beats but not for stems. Low: an override nobody sets in shipped code.
7. **Two locators.** `GpuPackLocator` (StemWorker) and `BeatGpuPack` (BeatTracking) are line-for-line copies;
   `IBeatGpuPack` says why: "the worker is an exe so the code is not shared".
8. **Wrong fix command in the app.** The system report tells users to run `./install.sh` (SystemReportCapability.cs:20),
   which no release archive contains, and which is a bash line on Windows.
9. **Unproven Windows extraction.** The ps1 takes wheel DLLs with `^nvidia/[^/]+/bin/[^/]+\.dll$`, never run on
   Windows. If a CUDA 13 wheel nests deeper, the pack installs with no CUDA libraries, writes PACK-ID anyway, and the
   worker stays on the CPU for good, because the marker says "installed". Unverified; the C# installer fails such a
   wheel instead of writing the marker.
10. **The published Windows one-liner is dead.** The v1.4.2 notes (CHANGELOG.md:106) give
    `irm …/main/get-sholto.ps1 | iex`; `origin/main` (2799b95f) has no `.ps1`. docs/install.md has no Windows section,
    though the same note links `docs/install.md#windows`.

## Design

### Projects

| Project | Kind | Holds | References |
|---|---|---|---|
| `src/Sholto.App.GpuPack` | library | `gpu-pack.json` (embedded), its records and factory, `GpuPackFolder` | nothing |
| `src/Sholto.App.Setup` | library | every installer step, the one `SetupFlow`, `SetupOptions` | App.GpuPack, App.ExternalTools |
| `src/Sholto.Setup` | exe `sholto-setup` | `Program`, CLI parsing, the composition root (the only OS switch) | App.Setup |

Why three: the stem worker is a single-file exe and must not drag in the installer (HTTP, registry, ExternalTools,
Analysis), so the pack layout it shares with the installer sits in a library with no references. The installer logic
is a library, not just the exe, so `Sholto.Host` can reuse it later (an in-app "Install GPU pack" button) without
referencing an exe, and so the architecture tests discover it as a `Sholto.App.*` project. Tests:
`tests/Sholto.App.GpuPack.Tests` and `tests/Sholto.App.Setup.Tests` (which also covers the exe's CLI).

Why a separate exe rather than `Sholto --setup`: `Sholto.exe` is a `WinExe`; started from PowerShell it returns at
once and its console output is lost.

### The pins file

`src/Sholto.App.GpuPack/gpu-pack.json`, an embedded resource, read on both OSes by the installer, the stem worker and
the beat tracker. Versions appear once (in `components`); each OS lists its download URL and SHA-256 per component.
The files the readers load (core, provider, load order) are in it too, so writer and readers cannot disagree. Tests
pin that the id is built from the versions, that both OSes list the same components, that every URL names its
version, that every hash is 64 lowercase hex, and that the ONNX Runtime package references in both csproj files equal
`onnxRuntimeVersion`. The id stays `ort-1.32.0+cuda-13.5.76+cudnn-9.29.0.40`, so packs installed by the old scripts
are recognised (no 2 GB re-download).

The installer's other facts (GitHub repo, asset names, apt package list, winget id, folder names, retries) are one
`SetupOptions` class with a defaults test. They are per-OS by nature and cannot drift between OSes; a test checks the
asset names against release.yml.

### What moves into C#

Everything in the table above. Per OS, only these leaves differ:

| Concern | Linux | Windows |
|---|---|---|
| Runtime tools | `sudo apt-get install -y ffmpeg libpulse0 libfontconfig1 libglib2.0-0`, libpulse.so link | `winget install --id Gyan.FFmpeg`, its bin folder on the User PATH |
| Real-time | offer `sudo usermod -aG <group>` | nothing (null step) |
| Menu entry | `.desktop` file | Start-menu `.lnk` through `[ComImport] IShellLinkW` |
| Install folder | `~/sholto`, unpacked over (the folder may hold user files) | `%LOCALAPPDATA%\Sholto\app`, staged and swapped |
| Console | ✓ · ✗ glyphs | `[ok]` `-` `[x]`; "Press Enter to close" when double-clicked |

`unzip`, `curl` and `wget` leave the apt list: C# does HTTP, hashing and zip itself. The success rule for the tools
step is the same on both OSes: ffmpeg is findable the way the app finds it (`ExternalToolFinder`, reused, so the
installer's search can no longer drift from the app's).

**Rules made the same on both OSes:** refuse to replace a running Sholto; write `.version` only after the tools step
succeeds (fixes drift 1); `--no-stems` on both; verify adds a GPU pack state line on both; a GPU pack failure is never
fatal; a wheel or nupkg that yields no library is a failure (fixes drift 9); `install` run from inside the folder it
replaces re-runs itself from a temp copy (Windows cannot replace a running exe).

### The command line

```
sholto-setup [install | deps | verify | check-pins] [options]
  install     download the latest release (or --tag) into the install folder, then deps,
              the app-menu entry and launch. Re-run to update.
  deps        install the runtime tools and the GPU pack for the Sholto beside this program.
  verify      run the checks; exit 1 if stem separation is broken.
  check-pins  download every GPU pack file for --os and check its SHA-256; installs nothing.
  (none)      deps when Sholto is beside this program, else install.
Options: --dir PATH (or SHOLTO_DIR) · --tag TAG · --yes/-y · --no-gpu · --no-stems · --no-run · --os linux|windows · --help
Exit: 0 ok · 1 a required step failed · 2 usage.
```

`--yes` (or `CI` set, or no terminal) never prompts and never runs sudo for the group change, as today. `--tag` lets
Sebastian install an RC (prereleases are not `latest`).

### What stays as a script

| Script | Fate | Why |
|---|---|---|
| `get-sholto.sh` | ~15 lines | Published `curl \| bash` URL; hands `/dev/tty` to sudo; downloads to `~/.cache` (`/tmp` can be noexec) |
| `install.sh` | thin | Installs the .NET SDK, publishes the three exes, then `exec dist/linux-x64/sholto-setup deps` |
| `install-deps.sh`, `sholto-deps.sh` | deleted | `./sholto-setup` and `./sholto-setup verify` |
| `get-sholto.ps1`, `install-deps.ps1`, `sholto-deps.ps1` | deleted | The one-liner below; `sholto-setup.exe` in the zip |

Windows install, one line in PowerShell (no `iex`, no script file):

```powershell
$ProgressPreference='SilentlyContinue'; iwr https://github.com/freedomfirst26/sholto/releases/latest/download/sholto-setup-windows-x64.exe -OutFile $env:TEMP\sholto-setup.exe -UseBasicParsing; & $env:TEMP\sholto-setup.exe install
```

`$ProgressPreference` is kept from the old script: Windows PowerShell 5.1's progress bar slows `iwr` badly. TLS 1.2
is not forced: the old one-liner already needed it to fetch the script. By hand: unzip, double-click
`sholto-setup.exe`. A file saved by `iwr` or by `HttpClient` carries no download mark, so SmartScreen should not
prompt and `Unblock-File` is no longer needed; a browser download of `sholto-setup.exe` will prompt (unsigned).

### Packaging and app changes

- release.yml publishes `src/Sholto.Setup` single-file, self-contained, `EnableCompressionInSingleFile`, into each
  archive, and attaches it as `sholto-setup-linux-x64` / `sholto-setup-windows-x64.exe`. The archives no longer carry
  scripts. No trimming and no NativeAOT: NativeAOT cannot cross-compile win-x64 on the ubuntu runner (it would need a
  Windows runner, and CI minutes are short), and built-in COM needs an untrimmed app. Cost: each archive grows by the
  setup exe (estimated 30-35 MB; T11 records the real size).
- `sholto-stems` and the beat tracker read the pack through `GpuPackFolder` and one variable, `SHOLTO_GPU_DIR`
  (fixes drifts 5-7).
- The system report's fix command becomes `./sholto-setup` on Linux and `.\sholto-setup.exe` on Windows, carried in
  `ToolStatus.InstallCommand` from `ExternalToolOptions` (fixes drift 8).
- CI: no new jobs. Windows-only tests (`[WindowsOnlyFact]`) run in ci.yml's existing Windows job on release branches.

### How it is tested

Every step is a class behind an interface with its machine facts (roots, PATH, process runner, HTTP handler)
injected, so the logic runs on Linux in the normal suite: fake HTTP for downloads and GitHub, zips and tarballs built
in the test, temp folders for `/etc/group`, limits files, WinGet folders and `.desktop` output, a recording process
runner for apt, sudo and winget. `SetupFlow` is tested with fakes for order and rules. The thin Windows natives (the
`.lnk`, the registry PATH, console ownership) get `[WindowsOnlyFact]` tests. What only hardware proves is task T13.

## Compatibility

- Existing GPU packs: same folder, same `PACK-ID` file and id; LF or CRLF endings both read as installed.
- Existing installs: same folders (`~/sholto`; `%LOCALAPPDATA%\Sholto\app`), same `.version` file. On Linux the update
  deletes the old `install-deps.sh`, `sholto-deps.sh` and `get-sholto.sh` from `~/sholto`, so no copy with old pins stays
  behind (Windows replaces the whole `app` folder).
- An RC cannot be tested with the documented one-liners (`releases/latest` skips prereleases; `get-sholto.sh` is read
  from `main`): the hardware check downloads the RC's own `sholto-setup` asset and runs `install --tag <rc>`.
- Old URLs: `main/get-sholto.sh` keeps working (rewritten); `main/get-sholto.ps1` already 404s.
- Between the promote merge and the release workflow finishing (about 10 minutes), `main`'s new get-sholto.sh points
  at an asset `latest` does not have yet. Accepted.

## Found, not fixed here

- The beat model's fix command in the system report is a bash line (`mkdir -p … && curl …`,
  ExternalToolStackFactory.cs:111), wrong in PowerShell. The model ships in both archives, so it only shows when the
  file is deleted and the first-use download fails.
- The release archives carry no checksum file, and the GitHub API is unauthenticated (60 requests an hour), as today.
- An in-app "Install GPU pack" action: a follow-up on `IGpuPackInstaller`, not needed to drop the scripts.

## Rejected

- **`Sholto --setup`**: WinExe, see above.
- **Trimmed or NativeAOT `sholto-setup`** (about 10 MB): needs a Windows runner for win-x64 and `[GeneratedComInterface]`.
  Revisit if the archive size matters.
- **In-app setup only**: apt and usermod need a terminal (or polkit), and the app needs its libraries before it can
  start. The library keeps this open.
- **winget package or MSI**: an external review process or WiX plus signing, and neither removes the Linux script.
- **A 3-line get-sholto.ps1 forwarder**: nothing to keep alive; `main` has no `.ps1` today.
