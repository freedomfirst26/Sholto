# Windows parity: assessment (C1-C8, B5)

The audit in \`~/.claude/plans/sholto-windows-third-party.md\` (section C plus B5) lists what Sholto does on
Linux that it does not do on Windows. This document reads the code behind each item and says how Windows
could do the same thing: the exact Windows APIs, the risks, what only a Windows PC with the FLX4 can prove,
and the effort. It also says, tool by tool, whether moving work into C# would remove a cross-platform problem.

The implementation plan is [plan.md](plan.md). It assumes the B items (the hand-revert of d455aea, branch
\`claude/windows-comeback-restore-d4zyek\`, commit 38fa4281) are on \`develop\` first.

## Summary

| Item | Windows fix | Effort | Windows hardware? |
|---|---|---|---|
| C1 cue/master split | Measure the endpoint, then exclusive mode or own WASAPI output | M (L with ASIO) | Yes, FLX4 |
| C2 master on other speaker | Accept the fallback; optional drift resampler | L if built | Yes, FLX4 + 2nd device |
| C3 real-time audio thread | MMCSS "Pro Audio" from the audio thread | S | To verify only |
| C4 analysis at low priority | Background-mode threads; idle-priority job object | M (with C5) | To verify only |
| C5 pause analysis while playing | Job CPU hard cap while a deck plays | in C4 | To verify only |
| C6 dropout monitor | Already works (late callbacks); check idle | S | Yes, a 10-min idle check |
| C7 CPU/memory dot | GetSystemTimes + GlobalMemoryStatusEx | S | No |
| C8 reduce motion | SystemParametersInfo(SPI_GETCLIENTAREAANIMATION) | S | No |
| B5 GPU pack installer | No re-pin needed; run it once on Windows | S | Yes, NVIDIA GPU |

## Recommendation

1. Merge the B restore first. Every composition change below lands in \`src/Sholto.Host/AppStackFactory.cs\`,
   which the restore also edits.
2. Build tasks 1-11 of the plan in one go. None of them needs Windows hardware to write. The pure logic is
   tested on Linux CI, and a small set of \`[WindowsOnlyFact]\` tests runs in one manual Windows CI run at the end.
3. Run one hardware session on Sebastian's Windows PC with the FLX4 (plan Task 12). It settles C1 and checks
   C3-C8 in about an hour.
4. Build C1's own WASAPI output (Task 14) only if the FLX4 leaks cue into master in both shared and
   exclusive mode. Try the Windows speaker setup first: if it offers "Surround" (4.0), that alone may fix it.
5. C2: keep the fallback (master stays on the controller) and say why on Windows. Build the drift resampler
   (Task 16) only on request.
6. B5: run the Windows-only pins once. Separately, replace the two installer scripts' GPU-pack code with one
   C# installer (see [Internalize into C#](#internalize-into-c)). That gets its own plan.

## What the code showed

- **Before the strip there was no Windows audio code to restore.** d455aea6 touched MIDI, tool lookup,
  paths, installers and CI (63 files). C1-C8 are new work.
- **Every OS switch is in one place.** \`AppStackFactory.cs:51-61\` (scheduling, tool wrappers, pause signaller,
  audio promoter), \`:104\` (resource sampler), \`:117\` (xrun monitor), \`SholtoStackFactory.cs:144\` (PipeWire
  router), \`ExternalToolStackFactory.cs:64\` (realtime probe), \`LiveEntities.cs:117\` (motion). Each picks a
  Linux class or a Null class. Windows gets the Null class today, so nothing crashes; it just does less.
- **The seams already exist** for C3-C8: \`IAudioThreadPromoter\`, \`IThreadScheduling\`, \`IProcessTreeSignaller\`,
  \`IResourceSampler\`, \`IDesktopAnimationSetting\`. Most Windows work is one new class behind an existing
  interface. C4 needs one new seam (\`IProcessConfiner\`), because a Windows process can only be
  deprioritised after it has started, not wrapped beforehand.
- **P/Invoke must use \`[DllImport]\`.** \`NoStaticsTests\` exempts only \`extern\` methods
  (\`MethodAttributes.PinvokeImpl\`). A \`[LibraryImport]\` stub is generated as a non-extern static and would fail
  the test. Precedent: the nested \`private static class Native\` in \`LinuxThreadScheduling\`, commented
  "FORCED STATIC".

## C1: cue and master on the FLX4's four channels

**Linux today.** \`AudioEngine.Start\` opens the controller with 4 channels when the device reports 4 or more.
\`CueOutputRouter\` writes master to channels 1-2 and the PFL cue to channels 3-4. miniaudio labels a 4-channel
stream FL FR FC BC. Two PipeWire steps make those reach the right sockets:
\`PrepareDirectChannelStream\` sets \`PULSE_PROP=stream.dont-remix=true\` before the engine exists, and
\`MapStreamChannels\` pw-links the stream's FC/RC ports to the card's RL/RR.

**Windows today.** \`PipeWireRouter.IsAvailable()\` is false, so neither step runs. In WASAPI shared mode,
miniaudio converts its FL FR FC BC stream into the endpoint's mix format with its own channel converter.
What happens depends on the endpoint's channel mask, which nobody has read yet:

| Endpoint mask | Layout | Expected result |
|---|---|---|
| 0x107 | FL FR FC BC (4.0 surround) | 1:1, no leak |
| 0x33 | FL FR BL BR (quad) | FC spread over FL+FR: cue in master |
| 0x3, 2 channels | stereo | Sholto opens 2 channels: no cue at all |
| 0 | no positions | Unknown; probably 1:1 |

The quad row is the likely default for a 4-channel USB device. It is an inference from miniaudio's converter
and needs the FLX4 to confirm.

**The seam, and why upgrading SoundFlow does not help.** \`AudioEngine.Start\` calls
\`_engine.InitializePlaybackDevice(target, format, MiniAudioDeviceConfig)\`. SoundFlow 1.4.1 marshals only
\`{Format, Channels, pDeviceID, ShareMode}\` per direction (decompiled \`MiniAudioDevice\`). Upstream
\`Native/miniaudio-backend/library.c\` \`sf_allocate_device_config\` copies exactly those four fields and never
sets \`pChannelMap\` or \`channelMixMode\`. 1.4.2 (latest on NuGet) and master are the same. No version lets
Sholto pass a channel map.

**Windows fix, staged.**
1. *Measure, no hardware needed to build.* Read the endpoint's mix format through NAudio.CoreAudioApi
   (\`MMDeviceEnumerator\` -> \`MMDevice.AudioClient.MixFormat\`; NAudio.Wasapi 2.3.0 is already referenced).
   Judge it against FL FR FC BC and log the verdict when the controller opens. Add
   \`SHOLTO_AUDIO_SHARE_MODE=exclusive\`, which sets SoundFlow's \`MiniAudioDeviceConfig.Playback.ShareMode\`. In
   exclusive mode miniaudio offers the driver its own FL FR FC BC mask, and if the driver accepts it nothing
   remixes. Add a Bench \`channel-test\` verb that plays a tone on one channel at a time.
2. *Hardware gate.* On the FLX4: which socket each channel reaches, in shared and in exclusive mode, and
   with the Windows speaker setup on "Surround" if it is offered.
3. *Only if both modes leak:* Sholto's own WASAPI output for the controller. NAudio \`WasapiOut\` runs in shared
   mode with a \`WaveFormatExtensible\` equal to the endpoint mix format, mask included, so Windows does no
   remix and the router's four channels land in device order. Note that NAudio fills in mask 0xF
   (FL FR FC LFE) when it is given 0, so the endpoint mask must always be passed. The router is pulled through
   \`SoundComponent.Process(span, 4)\`, which SoundFlow makes public.

**Alternatives.** ASIO through NAudio.Asio needs AlphaTheta's driver, gives Sholto the device to itself and
is L effort. A SoundFlow fork, or an upstream PR adding \`pChannelMap\` and \`channelMixMode\`, is about 15 lines
of C plus struct fields, but means building miniaudio natives for every RID. Propose it upstream rather than
fork.

**Risks.** Exclusive mode locks other apps out of the FLX4. The driver may refuse exclusive mode or the
format; Sholto must then fall back to shared mode with a log line, never go silent. It is also unknown
whether the FLX4 shows up as one 4-channel endpoint without AlphaTheta's driver.
**Only hardware proves:** the endpoint mask, and which socket each channel reaches in each mode.
**Effort:** M (stage 1 is S; stage 3 is M if needed).

## C2: master on a separate speaker

**Linux today.** \`ApplyPipeWireMasterRoute\` re-links the stream's FL/FR from the controller to another sink.
PipeWire resamples across the two device clocks itself.

**Windows today.** \`IsAvailable()\` is false, so master stays on the controller with the reason
"pw-link not available (not on PipeWire?)". That works, but the wording is wrong for Windows.

**Windows fix.** Two WASAPI endpoints run on two clocks and there is nothing to re-link, so Sholto would
have to do the clock matching itself:
- the router writes master into a \`StereoSampleRing\` (the existing lock-free ring) and zeroes channels 1-2
  on the controller;
- a second SoundFlow playback device on the speaker reads the ring through an adaptive-rate resampler;
- a PI controller on the ring's fill level steers the rate ratio, clamped to +-1000 ppm.

This works on Linux too and could later replace the pw-link master relink.

**Risks.** Two-device support in SoundFlow 1.4.1 is unproven. Master on the speaker lags the cue in the
headphones by the ring target plus the speaker's own latency; that is a beatmatching problem the listening
test must judge. Controller gains set too high cause audible pitch wobble.
**Only hardware proves:** a 60-minute listen with the FLX4 plus a second device: no clicks, no drift, an
acceptable lag.
**Effort:** L. **Recommendation:** accept the fallback and reword the reason (plan Task 11). Build Task 16
only if asked.

## C3: real-time audio thread

**Linux today.** On its first callback the router calls \`AudioThreadPromoter.Announce()\`. That names the
thread "sholto-audio", reads its kernel thread id, and queues the promotion on the thread pool: an
\`RLIMIT_RTTIME\` limit, then rtkit's \`MakeThreadRealtime\` over busctl, else \`MakeThreadHighPriority\`.

**Windows today.** \`NullThreadScheduling.CurrentThreadId()\` returns 0, so \`Announce\` returns at once. The
audio thread runs at normal priority.

**Windows fix.** MMCSS: \`AvSetMmThreadCharacteristicsW("Pro Audio", ref taskIndex)\` in avrt.dll. Unlike rtkit,
it only promotes the calling thread; there is no API that takes a thread id. So a new
\`MmcssAudioThreadPromoter\` calls it synchronously inside \`Announce()\` and queues only the log line. This is a
documented exception to \`IAudioThreadPromoter\`'s "hand the work to another thread" contract. The call is one
system call, and the first callback after a device opens is normally silent.

SoundFlow's \`WasapiSettings.Usage = WasapiUsage.ProAudio\` reaches miniaudio's own MMCSS code (the win-x64
\`miniaudio.dll\` contains "Pro Audio" and \`AvSetMmThreadCharacteristicsA\`). It could not be confirmed from here
which thread miniaudio registers, so the plan does not rely on it.

**Risks.** Composing \`AudioThreadPromoter\` with a real Windows \`IThreadScheduling\` would log
"rtkit is not available" on every start, so Windows must get the MMCSS promoter instead (pinned by a
composition test). If the MMCSS service is off, the join fails: log it once and carry on.
**Only hardware proves:** fewer late callbacks under load, with the promoter on versus off.
**Effort:** S.

## C4: background analysis at low priority

**Linux today.**
- *Tools.* \`BackgroundCommandFactory\` prefixes each tool with \`systemd-run --user --scope -p CPUWeight=1
  -p IOWeight=1\`, \`chrt --idle 0\` and \`ionice -c 3\`. Each wrapper execs the next, so the process the caller
  starts is the tool itself. It also sets \`OMP_NUM_THREADS\`.
- *In-process work.* Analysis threads call \`IThreadScheduling.SetCurrentThreadIdle()\` (SCHED_IDLE).

**Windows today.** The tool probe finds no wrappers (\`OMP_NUM_THREADS\` is still set), and
\`SetCurrentThreadIdle\` returns false. Analysis competes with the decks at normal priority.

**Windows fix.**
- *Threads.* \`WindowsThreadScheduling\` calls \`SetThreadPriority(GetCurrentThread(), THREAD_MODE_BACKGROUND_BEGIN
  = 0x00010000)\`, which lowers the thread's CPU, I/O and memory priority. It also uses \`GetCurrentThreadId\` and
  \`SetThreadDescription\`. \`SetRtTimeLimit\` returns false.
- *Child processes.* .NET cannot start a process suspended, so the process is confined straight after
  \`Process.Start\`. A new \`IProcessConfiner.Confine(Process)\` seam puts it in its own Job Object:
  - \`JOBOBJECT_EXTENDED_LIMIT_INFORMATION\` with \`JOB_OBJECT_LIMIT_PRIORITY_CLASS | JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE\`
    and \`IDLE_PRIORITY_CLASS\` (0x40);
  - \`JOBOBJECT_CPU_RATE_CONTROL_INFORMATION\` with \`ENABLE | WEIGHT_BASED\`, Weight 1 (range 1-9, default 5).

  Children of the child, such as the stem worker's own ffmpeg (\`FfmpegAudioInputReader.cs:15\`), join the job
  automatically. Linux composes a no-op confiner, because its exec wrappers already did the work.

**Limits and risks.**
- The tool runs at normal priority for the few milliseconds before it is assigned to the job. Accepted.
- Windows cannot lower another process's I/O priority: \`PROCESS_MODE_BACKGROUND_BEGIN\` only works on the calling
  process. Tool disk I/O therefore stays at normal priority. sholto-stems could lower its own I/O priority
  later if that turns out to matter.
- If Sholto itself runs inside a job (some launchers do this), nested jobs work on Windows 8 and later.

**Only hardware proves:** sholto-stems and ffmpeg at "Low" in Task Manager, and clean decks while a library
analysis runs.
**Effort:** M together with C5.

## C5: pause analysis while a deck plays

**Linux today.** \`BatchProcessPauser\` tracks batch tool pids. When a deck plays,
\`LinuxProcessTreeSignaller\` walks \`/proc\` for the descendants and sends SIGSTOP, then SIGCONT when playing stops.

**Windows today.** \`NullProcessTreeSignaller\`: analysis keeps running during play.

**Windows fix.** Use the same job as C4. \`Stop(pid)\` switches the job's CPU rate control to \`HARD_CAP\` with
\`CpuRate = 1\` (1 cycle in 10,000), and \`Continue(pid)\` switches it back to \`WEIGHT_BASED\` with Weight 1.
This is a documented API and covers the whole tree. One class, \`JobObjectProcessGroup\`, implements both
\`IProcessConfiner\` and \`IProcessTreeSignaller\` over a pid-to-job map. The fallback, if a 0.01% cap is not
quiet enough, is \`NtSuspendProcess\` on each pid in the job; it is undocumented, so it is not the default.

**Risk.** The pauser must find the job when it starts tracking, so the runner has to confine the process
*before* tracking it (pinned by a test).
**Effort:** included in C4.

## C6: dropout monitor

**Linux today.** There are two sources. The first is Sholto's own late callbacks: \`CallbackTimingRecorder\`
counts a gap longer than frames x \`LateGapBufferMultiple\` (3.0), and \`DropoutWatchingTimingReporter\` polls it
every 250 ms. The second is PipeWire xruns read from \`pw-top -b\`.

**Windows today.** Late-callback detection is composed on every OS and already runs. The xrun monitor is the
no-op. WASAPI has no xrun counter for shared-mode clients; Windows reports glitches only through ETW, which
needs an admin trace session and is out of scope.

**Windows fix.** Accept it. Check for false positives: WASAPI's 10 ms engine period under miniaudio's 20 ms
fixed-size callbacks should jitter by 10 ms at most, far below the 60 ms threshold. If an idle device still
reports dropouts, raise the multiple on Windows only (plan Task 15).
**Only hardware proves:** 10 minutes idle with the device open gives 0 dropouts. **Effort:** S.

## C7: CPU and memory dot

**Linux today.** \`ProcResourceSampler\` reads busy over total time from \`/proc/stat\`, and \`MemAvailable\`
over \`MemTotal\` from \`/proc/meminfo\`. The first call primes it and returns nothing.

**Windows today.** \`NullResourceSampler\`: the dot is hidden.

**Windows fix.** \`WindowsResourceSampler\`:
- CPU from \`GetSystemTimes(idle, kernel, user)\`, where kernel time includes idle:
  cpu% = 100 x (1 - Δidle / (Δkernel + Δuser)).
- Memory from \`GlobalMemoryStatusEx\`: used% = 100 x (1 - ullAvailPhys / ullTotalPhys).
- The P/Invoke sits behind \`IWindowsSystemCounters\`, so the arithmetic is tested on Linux.

**Hardware:** none; any Windows machine, compared with Task Manager. **Effort:** S.

## C8: reduce-motion setting

**Linux today.** \`GsettingsAnimationSetting\` runs \`gsettings get org.gnome.desktop.interface enable-animations\`
(1 s timeout). \`DesktopMotionPreference\` checks \`SHOLTO_REDUCED_MOTION\` first, then reduces motion when the
setting reads "false".

**Windows today.** gsettings is missing, so the read is null and motion stays on: a safe default, but it
ignores the Windows switch.

**Windows fix.** \`WindowsAnimationSetting\`: \`SystemParametersInfoW(SPI_GETCLIENTAREAANIMATION = 0x1042, 0,
out BOOL, 0)\`. That is the "Animation effects" switch under Settings > Accessibility > Visual effects. It
returns "true" or "false", and null on failure. It is composed by OS at \`LiveEntities.cs:117\`; the UI harness
keeps gsettings.
**Hardware:** none. **Effort:** S.

## B5: Windows GPU pack installer

**What the audit expected:** a re-pin. **What the code shows:** no re-pin is needed.
- \`sholto-deps.sh\` last changed in 01bf7de1 (v1.4.0).
- The restore branch's \`sholto-deps.ps1\` is byte-identical to \`d455aea6^\`.
- The shared pins agree: \`SHOLTO_GPU_MIN_DRIVER=580\` and \`SHOLTO_GPU_PACK_ID=ort-1.32.0+cuda-13.5.76+cudnn-9.29.0.40\`.

The Windows-only pins (the \`Microsoft.ML.OnnxRuntime.Gpu.Windows\` nupkg and six \`win_amd64\` wheels) have
never run on Windows; the script itself says "NOT TESTED ON WINDOWS".

**Fix.** Download each Windows-only URL on Linux and check its SHA-256; no hardware is needed for that. Then
run \`install-deps.ps1\` and \`install-deps.ps1 -Verify\` once on a Windows PC with an NVIDIA GPU. The pass is the
stem worker's \`self-test ok (cuda)\`. Re-pin only what fails.
**Effort:** S. **Hardware:** Windows with an NVIDIA GPU, driver 580 or later.

## Internalize into C#

The question for each tool: would doing its job in C# remove a cross-platform problem?

| Tool | Used by | Internalize? | Why |
|---|---|---|---|
| pw-link, pactl | C1, C2 routing | No | Linux mechanism; Windows needs a different one |
| pw-top, pw-dump | C6 xruns | No | Diagnostics only; no Windows counterpart |
| busctl (rtkit) | C3 on Linux | Yes, low priority | Tmds.DBus.Protocol already in the graph |
| systemd-run, chrt, ionice | C4 on Linux | No | Exec wrappers already cover the whole tree |
| /proc walk + kill | C5 on Linux | Already C# | Windows uses a job object |
| /proc/stat, /proc/meminfo | C7 | Already C# | Windows uses kernel32 |
| gsettings | C8 | No | One soft read; Windows uses user32 |
| ffmpeg | decode, stems input | No | Codec breadth; installed on both OSes |
| sholto-stems process | stems | Keep a process | Isolation; enables priority and pause |
| miniaudio channel remix | C1 | Yes, if H1 leaks | Own WASAPI output via NAudio.Wasapi |
| GPU pack installer (sh, ps1) | B5 | Yes | One C# installer ends sh/ps1 drift |
| onnxruntime natives | stems, beats | No | Native by nature |

Notes:
- **busctl to Tmds.DBus.** \`Tmds.DBus.Protocol\` 0.21.3 is already in Host's graph through
  \`Avalonia.FreeDesktop\` 11.3.15. Calling rtkit directly would drop two process spawns per device start and
  the busctl dependency. Linux-only gain; not in this plan.
- **The GPU pack installer.** The pins live twice (\`sholto-deps.sh\` and \`sholto-deps.ps1\`), kept equal by a
  parity test. A C# installer (HttpClient + SHA-256 + ZipArchive, NVML for the driver version), reading one
  pin manifest, would run on both OSes. The scripts would then only find the binary and call it. Effort M;
  plan it separately once Windows works.
- **onnxruntime packaging.** The RID split (\`Gpu.Windows\` / \`Gpu.Linux\`) exists only to get a native core.
  The core is replaced by the GPU pack's at runtime anyway, so the plain \`Microsoft.ML.OnnxRuntime\` CPU
  package may be enough. That is a packaging simplification, not internalizing, and not in this plan.
