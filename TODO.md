# Sholto — TODO

## Todo

- [ ] **Fix THIRD-PARTY-NOTICES.md: ffmpeg is not "fallback only".** It is the only M4A/AAC
      decoder and the first choice for MP3 (`SholtoStackFactory.cs` ~84-92); NLayer is the MP3 backup.

- [ ] **Decide whether the library scan should include .aac/.mp4.** `TrackScanner.cs:10` omits
      them although the decoder handles them.

- [ ] **Third-party audit of the analysis code.** Read `src/Sholto.App.Analysis`, BeatTracking and
      StemWorker for ported algorithms/models (htdemucs, Beat This!) and check licences and notices.

- [ ] **CI follow-ups.** Cache the beat model by sha and key the NuGet cache on packages (cache at
      6.3/10 GB); smoke-run the published binary on rc tags; harden wall-clock-risk tests
      (`RankTracksScopeTests`, `RankTracksHandlerTests`, `MinimapControlTests`, `EffectResetTests`).
      Test parallelism plan: `~/.claude/plans/sholto-test-parallelism.md`.

- [ ] **Phrase markers can land 4 bars late (seen 2026-12-18).** Audit and verification plan in
      `~/.claude/plans/sholto-phrasing-audit.md`.

- [ ] **`docs/developers.md` project list is stale** ("ten projects").

- [ ] **DBus AppMenu logs a false "crash" on every start.**

- [ ] **Move the remaining overlays onto `ModalShell`.** Still on their own backdrop, Esc and
      frame: `TrackActionsOverlay`, `OutputPickerOverlay` and `TagEditorView`
      (`src/Sholto.Interface.MainUI/Views/`). Users get one consistent way out of every overlay
      and the duplicated backdrop and key handling goes. Shell: `Controls/Modal/ModalShell.axaml`.

## Waiting on you

## Parked

- [ ] **First-run tutorial.** Walk a new user through the library, decks, waveforms, search,
      crates and tags, ending with the Faceplate at full size as the controller chapter. Nothing
      else teaches keyboard shortcuts or on-screen moves (BPM click, double-click re-analyse,
      M for a marker) now the README how-tos are going. Backlog, not Faceplate work.

- [ ] **A Faceplate for the keyboard.** A keyboard picture with every bound key explained and
      lit on press. Device contract: `src/Sholto.Faceplate/Devices/README.md` (layout `.axaml` +
      `.json`, no C#). Real work: keyboard shortcuts live in `MainWindow.axaml.cs`'s key handler
      and never become gestures; they need a keyboard gesture source feeding `GestureBus`.

- [ ] **Eyes, hands and ears: make Sholto drivable by an agent.** An agent cannot click, type or
      hear, so interaction and audio bugs stay human-only. Build in order: (1) a live `state`
      JSON dump (Bench has one offline: `tools/Sholto.Interface.Bench/BenchCli.cs:62`,
      `State/BenchState.cs`); (2) a dev-only control socket (`SHOLTO_CONTROL_SOCKET`) plus
      `Avalonia.Headless` UI tests; (3) audio capture via `parec -d <sink>.monitor` with RMS and
      silence assertions. Do before the next audio-path change.

- [ ] **Audit class cohesion and propose a folder structure (run LAST, after the refactor).**
      `src/Sholto.Audio/` (~25 root files) and `src/Sholto.App/` (~35) are flat; Bench's
      purpose-named folders are the model. Group by cohesion, name for purpose, list what is
      already well-placed, flag any cross-project move as an onion question, and respect
      port/adapter boundaries (licensing arm's length). Deliverable is a proposal in
      `~/.claude/plans/sholto.md`, not a mass move.

- [ ] **Real-time audio performance: measure first, then change GC settings.** Step 0: a
      pre-allocated callback-time histogram in `CueOutputRouter.GenerateAudio`
      (`CueOutputRouter.cs:45`); change nothing before it exists. Then try
      `PublishReadyToRun=true` and `GCSettings.LatencyMode = SustainedLowLatency`. Biggest
      exposure: SoundFlow rents `ArrayPool<float>.Shared` per `Process` (`CueOutputRouter.cs:62`).
      Full analysis, including the "do not do" list (NoGCRegion, TieredCompilation off, TieredPGO off,
      PublishTrimmed, Native AOT): `~/.claude/plans/sholto.md`, "Analysis — .NET runtime &
      packaging for real-time audio".
