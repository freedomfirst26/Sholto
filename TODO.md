# Sholto — TODO

## Todo

- [ ] **Windows comeback: prove cue-on-master on real hardware.** The revert of `d455aea` is done
      (WinMM MIDI + NAudio.Midi, `.exe` tool lookup, `Microsoft.ML.OnnxRuntime.Gpu.Windows` in
      `Sholto.StemWorker.csproj` for win-* RIDs, `%LOCALAPPDATA%` library path, WinExe/manifest/icon,
      the win-x64 release leg, and a `windows` CI job that runs only on PRs
      into `main`, pushes to `release/**` and by hand). Built on Linux with `-r win-x64` only; never run
      on Windows. Left unproven: cue-on-master routing (headphone cue ch3-4 leaking onto master ch1-2
      on WASAPI, where `PipeWireRouter` is a no-op). It stays as code; Sebastian tests it on his
      Windows PC with the FLX4 before the next release, and the docs keep saying "Windows is on the way"
      until he has. The PowerShell installers are gone: one C# installer, `sholto-setup`, installs on
      both OSes (docs/plans/csharp-installer); on Windows it is unproven until that plan's Task 13 passes
      on his PC, and docs/install.md calls Windows a preview until then. The audit behind this is the "Sholto: which third-party pieces would not work on
      Windows today" plan (items B1-B12, C1-C8, findings at its end).

- [ ] **Decide whether the library scan should include .aac/.mp4.** `TrackScanner.cs:10` omits
      them although the decoder handles them.

- [ ] **Third-party audit of the analysis code.** Read `src/Sholto.App.Analysis`, BeatTracking and
      StemWorker for ported algorithms/models (htdemucs, Beat This!) and check licences and notices.

- [ ] **CI follow-ups.** Cache the beat model by sha and key the NuGet cache on packages (cache at
      6.3/10 GB); smoke-run the published binary on rc tags; harden wall-clock-risk tests
      (`RankTracksScopeTests`, `RankTracksHandlerTests`, `MinimapControlTests`, `EffectResetTests`).
      Test parallelism plan: `~/.claude/plans/sholto-test-parallelism.md`.

- [ ] **Phrase markers can land 4 bars late (seen 2026-12-18).** F1 done (snap moves a boundary at
      most 2 bars; half-phrase lines for strong changes). Remaining F0 and F2-F6, with the verification
      plan, in `~/.claude/plans/sholto-phrasing-audit.md`.

- [ ] **DBus AppMenu logs a false "crash" on every start.**

## Waiting on you

## Parked

- [ ] **First-run tutorial.** Walk a new user through the library, decks, waveforms, search,
      crates and tags, ending with the Faceplate at full size as the controller chapter. Nothing
      else teaches keyboard shortcuts or on-screen moves (BPM click, double-click re-analyse,
      M for a marker) now the README how-tos are going. Backlog, not Faceplate work.

- [ ] **Ears for the Harness: record and measure what Sholto plays.** Eyes and hands exist:
      `tools/Sholto.Interface.MainUI.Harness` takes screenshots of the real window and its
      scenarios drive it through the real gesture stack (no screen); Bench's `state` subcommand
      gives a numeric state dump. What is missing is ears: record the PipeWire `.monitor` output
      during a Harness scenario and measure it (RMS per channel, silence, spectrum). Desktop only,
      CI has no sound card; in CI the same measurements run on Bench's offline render.

- [ ] **Audit class cohesion and propose a folder structure (run LAST, after the refactor).**
      `src/Sholto.Audio/` (~25 root files) and `src/Sholto.App/` (~35) are flat; Bench's
      purpose-named folders are the model. Group by cohesion, name for purpose, list what is
      already well-placed, flag any cross-project move as an onion question, and respect
      port/adapter boundaries (licensing arm's length). Deliverable is a proposal in
      `~/.claude/plans/sholto.md`, not a mass move.

- [ ] **Real-time audio performance: measure, then change GC settings.** Step 0 is DONE: the
      callback histogram is in (2026-12-19). Click the status dot (System report) after a set: the
      "Audio timing" card shows p50 / p99 / p99.9 / max callback time against the ~20 ms deadline,
      callbacks over it (must stay 0) and late wake-ups. It is read when the report opens; the
      `[AudioTiming]` log line says the same once a minute and at exit. Next, as 20-minute A/Bs on the
      same set (compare over-deadline, p99.9, max): `PublishReadyToRun=true`, then
      `GCSettings.LatencyMode = SustainedLowLatency`. Biggest exposure: SoundFlow rents
      `ArrayPool<float>.Shared` per `Process` (one per deck per buffer in `CueOutputRouter`). Full analysis,
      including the "do not do" list (NoGCRegion, TieredCompilation off, TieredPGO off,
      PublishTrimmed, Native AOT): `~/.claude/plans/sholto.md`, "Analysis — .NET runtime &
      packaging for real-time audio".
