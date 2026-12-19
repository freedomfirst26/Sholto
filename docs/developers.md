# For developers

Building, reading or changing the source. If you only want to play, start at
[install.md](install.md) instead.

- **Build from source:** see [install.md](install.md#option-3--build-from-source).
- **Contributing** (licensing of contributions, the DCO, third-party code,
  trademark): [CONTRIBUTING.md](../CONTRIBUTING.md).
- **What changed in each release:** [CHANGELOG.md](../CHANGELOG.md).
- **Third-party licences:** [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).
- **Writing your own theme** (the JSON format): [themes.md](themes.md#writing-your-own).

## How the code is laid out

For the layer map, per-layer pages and the diagram, see [architecture/README.md](architecture/README.md).

Only useful if you're reading or building the source. Sholto is one app split into
eighteen projects under `src/` (plus two development tools under `tools/` and the test projects
under `tests/`), and the split is deliberate: the projects at the bottom of the layer map
know nothing about the ones above them, so you can change the look of the app without
touching how it sounds, and change how it sounds without touching what it knows about
a track. The dependency rules and the layer map are in
[architecture/README.md](architecture/README.md).

| Project | What lives there |
|---|---|
| `src/Sholto.Interface.MainUI` | Everything you see, and the one place everything is wired together. Views and view models, the custom-drawn waveform and minimap, themes, keyboard handling, and the routing that turns a gesture into a deck action. The composition root is `Sholto.Host`, not this project. No audio processing and no analysis maths lives here. |
| `src/Sholto.App.Audio` | Everything you hear. The decks, the mixer, EQ, filter, echo and beat-repeat, loops, tempo and pitch, stem muting, headphone cue routing, and the file decoders that turn mp3/FLAC/WAV/AIFF/M4A into 48 kHz stereo samples. It owns the audio engine and the audio thread, and knows nothing about windows, view models or themes. |
| `src/Sholto.App.Analysis` | What a track *is*: waveform peaks, beatgrid and BPM, musical key, song sections, vocal regions, stem descriptions — plus the interfaces through which those results get cached, stored and computed. Pure computation and plain types. It never plays audio, never draws, and never opens the database itself. |
| `src/Sholto.App.Storage` | The database. SQLite and EF Core: the schema, its migrations, and the tables behind analysed tracks, crates, tags, markers, BPM and grid overrides, and settings. This is the disk — the saved copy of everything — not the music collection. |
| `src/Sholto.App.Library` | The music collection on your filesystem. Walking your music folder, reading the artist and title tags out of each file, and free-text search across the result. It never touches the database; a scan produces tracks, and the App decides what to persist. |
| `src/Sholto.Interface.Controller` | The physical controller. MIDI in and out over ALSA, the DDJ-FLX4 button and knob mapping, the LEDs, and the recognizer that turns a raw press into a named gesture like "hold shift and turn the jog". The rest of the app talks to it in gesture names and never sees a note number. |
| `src/Sholto.Interface.Faceplate` | The controller guide drawn on screen — the picture of the device, the chips, and the JSON that describes what every control does. It describes; it never decides. Pressing something on the real unit is resolved by `Sholto.Interface.Controller`, and the two are joined only by the gesture's name. |
| `src/Sholto.App.Dsp` | Signal-processing primitives shared by analysis and playback: the low/mid/high crossover frequencies, and the constant-power crossfade curve used when mixing between decks. The crossover frequencies live here so the colours on the waveform can never drift away from what the EQ knobs actually cut. |
| `src/Sholto.App.ExternalTools` | The arm's-length boundary to the separate programs — finding the stem worker (shipped beside Sholto) and ffmpeg, starting them, reading their output, following their progress, and reporting what came back. It is the only place in Sholto that starts another process. |
| `src/Sholto.Host` | The exe (assembly `Sholto`) and the composition root: startup, the stack factories that build and wire every other project once, options and crash logging. The only project that knows all the others. |
| `src/Sholto.App` | The headless core: decks, command handlers, mixer, library session, Glance search, cue routing and lifecycle. The source of truth for domain state; it uses no UI toolkit. |
| `src/Sholto.Data` | The bus: Commands, Queries, Events, `DataBus` and the contracts for the app thread, frame clock and logging. Records, enums and interfaces only; it references nothing. |
| `src/Sholto.App.Settings` | The settings store interface and keys. It is implemented in `Sholto.App.Storage`. |
| `src/Sholto.App.BeatTracking` | The in-process beat tracker: a C# implementation of the Beat This! network, using ONNX Runtime on CUDA when the GPU pack loads. |
| `src/Sholto.Interface.Keyboard` | Keyboard input: key gestures and their translation to Commands. |
| `src/Sholto.Interface.Controller.Mappings` | The gesture-to-Command mapping tables for the controller, including the DDJ-FLX4 mapping. |
| `src/Sholto.Interface.Faceplate.Devices` | One folder per supported controller: its guide JSON, its on-screen layout and its faceplate class. |
| `src/Sholto.StemWorker` | The `sholto-stems` executable: htdemucs stem separation through ONNX Runtime, run as its own process. |
| `tools/Sholto.Interface.Bench` | **A development tool, not part of the app you install.** It renders the decks to a WAV file with no sound card and scripts a controller with no window, so things you could previously only judge by ear — audio dropping out, a backspin jolting — become numbers a test can check. |
| `tools/Sholto.Interface.MainUI.Harness` | **A development tool, not part of the app you install.** It drives the real window with no screen (keys, clicks, screenshots), so things you could previously only judge by eye become something a test can check. |

The line between `Sholto.App` and `Sholto.Audio` is the one worth remembering: if it
makes a sound, it belongs in `Sholto.Audio`; if it shows you something, responds to you,
or decides which objects get built and plugged into each other, it belongs in
`Sholto.App`.


## Cloud sessions

Builders can run in Claude Code cloud sessions (`claude --cloud`) instead of on the desktop. The committed `.claude/settings.json` runs `tools/cloud/setup.sh` at session start; outside a cloud session it does nothing. It installs the .NET 10 SDK and ffmpeg from the Ubuntu archive and fetches the beat model from the `models-v1` release, as CI does. Not available there: a GPU, PipeWire (the Linux audio-priority and dropout tests need a real audio server), and any host outside the cloud environment's allowlist. The repo has no `global.json`, so Ubuntu's SDK 10.0.1xx is accepted as is.

## Beat model file

Beat detection runs inside Sholto (`src/Sholto.App.BeatTracking`): an independent C# implementation of the Beat This! network (Foscarin, Schluter and Widmer, ISMIR 2024) that loads Beat This!'s MIT-licensed "final0" weights. The weights are not in git (`*.sbm` is ignored). Sholto looks for `beat-this-final0.sbm` in `<app folder>/models/`, then in `~/.local/share/sholto/models/` (Windows: `%LOCALAPPDATA%\sholto\models`), and downloads it from the `models-v1` release asset on first use if neither has it. Release archives bundle it. `just beat-model` fetches it by hand and checks its SHA-256.

The format (.sbm, little-endian): ASCII `SHBM`, a uint32 version (1), a uint32 header length, a UTF-8 JSON header (`source`, `sourceSha256`, `license`, `hparams`, `tensors: [{name, shape, dtype: "f32", offset}]`), zero padding to the next 64-byte boundary, then raw float32 data; `offset` counts floats from the start of the data. Tensor names are the Beat This! state-dict names without the `model.` prefix; `num_batches_tracked` is skipped.

To regenerate it, run the converter with Beat This!'s own Python (torch and `beat_this` installed) against the upstream checkpoint:

```bash
~/.local/share/uv/tools/beat-this/bin/python tools/beat-model/convert.py ~/.cache/torch/hub/checkpoints/beat_this-final0.ckpt beat-this-final0.sbm
```

Then put the printed SHA-256 into `BeatTrackerOptions.ModelSha256`. Upstream: https://github.com/CPJKU/beat_this, weights https://cloud.cp.jku.at/public.php/dav/files/7ik4RrBKTS273gp/final0.ckpt. Licence: MIT, Copyright (c) 2024 Institute of Computational Perception, JKU Linz; the notice ships with the weights (`tools/beat-model/LICENSE-beat-this.txt`) and in [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md). The golden tests (`tests/Sholto.App.BeatTracking.Tests`) need the file and say "fetch it with `just beat-model`" when it is missing.

## Documentation screenshots

The pictures in the README and these docs are real renders of the app, not mock-ups:
the MainUI harness drives the real window headlessly over a silent demo library, gives
the decks a made-up analysis (the harness runs no analysers), and captures at 2× or 3×.
A scenario can press keys (`key`, with `shifted` and `ctrl`), type text (`type`), let time pass (`wait`), click and capture.
To take them again — after a theme or layout change, say:

```bash
bash tools/Sholto.Interface.MainUI.Harness/DocScreenshots/capture.sh
```

It needs ffmpeg and python3 with Pillow, writes `pictures/*.webp`, and leaves the raw
captures in a temporary folder. Look at every image before committing it.

## Checking the phrase markers against your own labels

The song-section markers on the minimap come from `PhraseSectionAnalyzer`. To measure how often they land where a DJ would put them, label some tracks by hand and let the Bench tool score the analyser against your labels. It reads the library file read-only, so the app can stay open.

Labelling (about five minutes a track):

1. Make a crate called `phrase-truth` and put the tracks in it: roughly 30, mixed (drum and bass, house and techno, a few vocal or radio edits, and any track whose markers look wrong).
2. Load a track on a deck, let it analyse, and press **M** on the downbeat of each section change (every point where you would say "the drop starts here", "the breakdown starts here"). **M** saves a Memory marker; hot cues and the CUE point are ignored. Fix a grid that is off first, because the label is rounded to the nearest downbeat of the saved grid.
3. Leave the first bar of the track unlabelled: only changes are labels.

Scoring, from the repo root (needs the .NET SDK; the Bench tool is dev-only):

```bash
dotnet run --project tools/Sholto.Interface.Bench -- phrases [--crate phrase-truth] [--db ~/.local/share/sholto/library.db]
```

It rebuilds each track's grid the way a deck does (cached analysis plus any saved grid nudge or BPM edit), runs the real analyser, and prints a row per label (label bar, nearest detected bar, signed bar error where **+** means the app is late, how far snapping moved the boundary, its novelty), then the detections with no label within 3 s, then the metrics:

- hit rate within 0.5 s and within 3 s, as precision, recall and F;
- the share of labels on exactly the same bar and within one bar;
- a signed bar-error histogram from -8 to +8 (a spike at +4 is the "four bars late" fault) and a phase-error histogram modulo 8 bars;
- the warning metric: the share of visible boundaries that sit 3 or more bars from the change they came from. It needs no labels.

Tracks without markers or without a cached analysis are listed as skipped. The yardsticks (tolerances, the warning distance) are in `PhraseMetricsOptions`. The analyser itself is untouched: the command only watches it through `IPhraseSectionObserver`, which the app never sets.

## The website (`site/`)

The static site GitHub Pages serves at https://freedomfirst26.github.io/sholto/ (published by the Pages workflow when a release goes out). `index.html` is the home page; each guide page aimed at a search (`stem-separation-on-linux/`, `ddj-flx4-on-linux/`, `rekordbox-on-linux/`, `sholto-and-mixxx/`) is a folder with its own `index.html` that reuses `style.css`, `main.js` and the files in `assets/` through `../` links. Every page carries Open Graph and Twitter card tags pointing at `assets/social-preview.jpg`; rebuild that card from `pictures/sholto-hero.webp` with `bash tools/site/make-social-preview.sh`. The same image is the one to upload as the GitHub repo's social preview (repo Settings, by hand). A new page goes into `sitemap.xml` too.

Run `python3 site/check.py` before pushing a site change: it checks every page's links, anchors and weight budgets, the link-preview tags, and that the sitemap lists every page.

## Running tests

- `just test-project <name>` runs one test project by folder name, e.g. `just test-project Sholto.App.Audio.Tests`.
- `just test-fast` runs every test project except the slow Golden and BeatTracking ones, and leaves out tests tagged `[Trait("Category", "Timing")]` (they assert wall-clock time, so CI runs them alone in their own step).

## Audio priority and timing (Linux and Windows)

Glitches under CPU load come from who gets the CPU, not from how much mixing there is. Sholto ranks its threads:

- The audio callback thread is named `sholto-audio` and asked of RealtimeKit (rtkit) for real-time priority (SCHED_RR 20), falling back to nice -15. One log line (`[AudioPriority]`) says which it got. Check it with `ps -L -o tid,cls,rtprio,ni,comm -p <pid>`.
- Analysis runs last: the stem worker and the batch ffmpeg decode start inside `systemd-run --user --scope` (minimal CPU and IO weight) with `chrt --idle 0` and `ionice -c 3`, with `OMP_NUM_THREADS` capped; the in-process peaks, key and decode work runs on three idle-priority threads (`sholto-bg-N`).
- While any deck plays, "Analyse library" starts no new track and its running tools are stopped (SIGSTOP) until every deck stops. The track just loaded onto a deck is still analysed, at idle priority.
- On Windows the same ranking comes from other OS services: the audio thread joins the MMCSS "Pro Audio" task (`[AudioPriority]` says whether it did); each analysis tool goes into its own job object at idle priority with a minimal CPU weight, and while a deck plays the job's CPU is capped to a trickle instead of SIGSTOP. `PlatformServicesFactory` (`src/Sholto.Host/Platform/`) is the one place these per-OS services are chosen.
- Debug builds run the audio path about six times slower than Release: use `dotnet run -c Release` for a real set.

Switches (environment variables, read once at startup): `SHOLTO_AUDIO_PRIORITY=0` and `SHOLTO_BACKGROUND_PRIORITY=0` turn the two rankings off (for A/B tests); `SHOLTO_AUDIO_PERIOD_MS=<5-200>` sets the device period (default 20). On PipeWire the server runs its graph at about a quarter of the period: 20 ms gives a 128-frame (2.7 ms) cycle, 22 to 42 ms gives 256, 43 ms or more gives 512, at the cost of that much more output latency. Another app already on the graph at a smaller quantum keeps the cycle small.

Callback timing is on by default (`SHOLTO_AUDIO_TIMING=0` turns it off). Each callback is timed with `Stopwatch.GetTimestamp` into pre-allocated 0.25 ms buckets (up to 50 ms, then an overflow bucket), against its deadline, the buffer period (about 20 ms); the gap between one callback's start and the next goes into a second histogram (up to 100 ms). Once a minute an `[AudioTiming]` line logs the callback count, the callbacks over the deadline, the callback time and the wake-up gap as p50 / p99 / p99.9 / max, the late wake-ups (a start more than three buffers after the previous one: likely audible dropouts), and the garbage collector's pause time and collection counts. The system report (click the status dot) shows the same numbers, read when it opens, through the `GetAudioTiming` query. Percentiles are to the nearest bucket edge (0.25 ms).
