# Windows Parity (C1-C8, B5) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (\`- [ ]\`) syntax for tracking.

**Goal:** Give Sholto on Windows the audio-quality behaviour it has on Linux: cue/master separation on the FLX4, a
real-time audio thread, background analysis at low priority that pauses while a deck plays, the CPU/memory dot, the
reduce-motion setting, and a verified GPU pack installer.

**Architecture:** Every OS choice is already made in the Host composition root, and most items already have a seam
(\`IAudioThreadPromoter\`, \`IThreadScheduling\`, \`IProcessTreeSignaller\`, \`IResourceSampler\`, \`IDesktopAnimationSetting\`).
Each Windows item is a new class behind that seam, with its P/Invoke behind a thin interface so the logic is tested on
Linux. One new seam (\`IProcessConfiner\`) confines a child process after it starts. Task 10 then moves all OS selection
into one \`PlatformServicesFactory\`. C1 starts by measuring the endpoint; only a measured leak triggers its own WASAPI
output (Task 14).

**Tech Stack:** .NET 10, SoundFlow 1.4.1 (miniaudio), NAudio 2.3.0 (NAudio.Wasapi via the existing metapackage),
xUnit, Win32 (kernel32, avrt, user32) through \`[DllImport]\`.

**Spec:** [docs/plans/windows-parity/README.md](README.md). Read it first: it holds the reasons and the API facts each
task relies on.

## Global Constraints

- **Prerequisite:** \`claude/windows-comeback-restore-d4zyek\` (38fa4281, the B restore) is merged into \`develop\`
  before any task starts. Cut every work branch from \`develop\` after that.
- **No new NuGet packages.** NAudio.Wasapi 2.3.0 is already in \`Sholto.App.Audio\` through the NAudio metapackage.
- **P/Invoke shape.** Use \`[DllImport]\` externs only, in a nested \`private static class Native\` carrying the comment
  \`// FORCED STATIC: P/Invoke externs\` (precedent: \`LinuxThreadScheduling\`).
  - Never use \`[LibraryImport]\`: its generated stubs are non-extern statics, and \`NoStaticsTests\` fails them.
  - Win32 structs are nested private structs in the class that uses them.
- **Constructors of Windows classes make no native call.** \`PlatformServicesFactoryTests\` and \`HintCountQueryTests\`
  construct them on Linux.
- **A native failure never throws out of a Windows class.** It returns \`false\` or \`null\` instead. A method that can run
  off Windows catches \`DllNotFoundException\` and \`EntryPointNotFoundException\`.
- **CLAUDE.md code conventions:**
  - no statics, beyond the forced ones above;
  - primary constructors;
  - one type per file;
  - namespace = project + folder (\`NamespaceMatchesFolderTests\`);
  - injected collaborators are interfaces;
  - \`XFactory : IXFactory\` with \`Create\`;
  - no Parser, Mapper, Converter, Maker, Creator, Provider or Json suffix.
- **Tunables go in options.** Each default is the value written in this plan, pinned by that options class's defaults
  test, and \`.Value\` is read once in the constructor.
- **Windows-only tests** use \`[WindowsOnlyFact("reason")]\` (Task 1). Logic sits behind fakes so Linux CI runs it. A test
  project without \`Sholto.TestSupport.Platform\` gets
  \`<ProjectReference Include="..\Sholto.TestSupport.Platform\Sholto.TestSupport.Platform.csproj" />\`.
- **Test runs.**
  - Each task runs only its own new tests: \`dotnet test <test project> --filter "FullyQualifiedName~<TestClass>"\`.
  - The full suite (\`dotnet test Sholto.slnx\`) runs once, before the final push of a wave. Never midstream.
  - After wave 2, one manual Windows CI run: \`gh workflow run ci.yml --ref <branch>\`.
  - CI does not run on \`develop\` PRs, and Windows-only tests run only in the Windows leg.
- **Git:** CLAUDE.md > Git conventions. Subjects \`feat\` / \`fix\` / \`refactor\` / \`docs\`; no Claude co-author trailer.
- **Shared docs:** \`CHANGELOG.md\` and \`docs/*.md\` are edited only by Task 10, and by Tasks 14 and 16 if they are built.
  This keeps parallel tasks from colliding there.
- **Environment variables, exact:**
  - \`SHOLTO_AUDIO_SHARE_MODE\` = \`shared\` | \`exclusive\` (read on Windows only);
  - \`SHOLTO_CONTROLLER_OUTPUT\` = \`auto\` | \`miniaudio\` | \`wasapi\` (Task 14).

## Review Focus

1. **Exclusive mode refused** (device busy, "Allow applications to take exclusive control" unticked, format rejected).
   Sholto falls back to shared mode with a log line and never goes silent. Pinned by Task 8 Step 6 and Task 12 row H1.9.
   \`AudioEngine\` owns a concrete \`MiniAudioEngine\`, so this one is checked on hardware.
2. **A pause requested while a tool is starting.** The runner must confine the process *before* the pauser tracks it,
   otherwise \`Stop(pid)\` finds no job and the tool runs flat out during play. Pinned by Task 6 Step 1.
3. **The process exits, or access is denied, before job assignment.** No exception, a harmless confinement, and one log
   line. Pinned by Task 7 Step 1.
4. **Two CPU samples with no elapsed time, or counters that go backwards.** No reading, not NaN or a divide-by-zero.
   Pinned by Task 2 Step 1.
5. **SoundFlow's device name does not match any WASAPI endpoint.** Verdict Unknown, the log line says so, nothing
   throws. Pinned by Task 8 Steps 1 and 3.

## Waves and file ownership

| Wave | Tasks | Runs | Hardware |
|---|---|---|---|
| 0 | 1 | Alone, first | No |
| 1 | 2, 3, 4, 5, 6, 7, 8, 9 | In parallel | No |
| 2 | 10, 11 | In parallel; then full suite + Windows CI | No |
| Gate | 12, 13 | Sebastian; 13's first step is cloud | Yes |
| 3 | 14, 15, 16 | Each only if its condition holds | Re-check |

Files that more than one task edits. Waves keep each pair apart:

| File | Tasks | Kept apart by |
|---|---|---|
| \`src/Sholto.Host/AppStackFactory.cs\` | 8, 10, 14 | Waves 1, 2, 3 |
| \`src/Sholto.App.Audio/AudioEngine.cs\` | 8, 11, 14, 16 | Waves 1, 2, 3; 14 before 16 |
| \`src/Sholto.App/AudioEngineFactory.cs\` | 8, 14 | Waves 1, 3 |
| \`AudioOutputOptions.cs\` and its factory | 8, 14 | Waves 1, 3 |
| \`src/Sholto.Host/SholtoOptions.cs\` | 8, 15 | Waves 1, 3 |
| \`CHANGELOG.md\`, \`docs/*.md\` | 10, 14, 16 | Waves 2, 3 |

Every other file in a task's **Files** block belongs to that task alone.

---

### Task 1: Windows test attributes and the process-confiner seam

**Files:**
- Create: \`tests/Sholto.TestSupport.Platform/WindowsOnlyFactAttribute.cs\`
- Create: \`tests/Sholto.TestSupport.Platform/WindowsOnlyTheoryAttribute.cs\`
- Create: \`src/Sholto.App.Analysis/Scheduling/IProcessConfiner.cs\`
- Create: \`src/Sholto.App.Analysis/Scheduling/NoProcessConfiner.cs\`
- Test: \`tests/Sholto.App.Analysis.Tests/Scheduling/NoProcessConfinerTests.cs\`

**Interfaces:**
- Produces:
  - \`WindowsOnlyFactAttribute(string reason)\` and \`WindowsOnlyTheoryAttribute(string reason)\`: set \`Skip = reason\`
    when \`!OperatingSystem.IsWindows()\`; otherwise the same as \`LinuxOnlyFactAttribute\`.
  - \`public interface IProcessConfiner { IDisposable Confine(Process process); }\`: called right after \`Process.Start\`,
    disposed once the caller is finished with the process.
  - \`public sealed class NoProcessConfiner : IProcessConfiner\`: returns a disposable that does nothing.

- [ ] **Step 1: Write the failing test**

\`\`\`csharp
[Fact]
public void Confine_leaves_the_process_alone()
{
    using var self = Process.GetCurrentProcess();
    var before = self.PriorityClass;
    using (new NoProcessConfiner().Confine(self)) { }
    Assert.Equal(before, self.PriorityClass);
}
\`\`\`

- [ ] **Step 2: Run it.** \`dotnet test tests/Sholto.App.Analysis.Tests --filter "FullyQualifiedName~NoProcessConfinerTests"\`.
  Expected: FAIL, \`NoProcessConfiner\` is not defined.
- [ ] **Step 3: Implement the four files.** The doc comment on \`IProcessConfiner\` says: "Windows has no exec wrapper,
  so a background process is lowered after it starts; Linux's wrappers already did it, so Linux composes
  \`NoProcessConfiner\`."
- [ ] **Step 4: Run it.** Expected: PASS.
- [ ] **Step 5: Commit.** \`feat: add WindowsOnlyFact and the process-confiner seam\`

### Task 2: C7, the CPU and memory sampler for Windows

**Files:**
- Create in \`src/Sholto.App/SystemResources/\`: \`CpuTimes.cs\`, \`PhysicalMemory.cs\`, \`IWindowsSystemCounters.cs\`,
  \`Kernel32SystemCounters.cs\`, \`WindowsResourceSampler.cs\`
- Test: \`tests/Sholto.App.Tests/SystemResources/WindowsResourceSamplerTests.cs\` and \`FakeWindowsSystemCounters.cs\`
- Modify: \`tests/Sholto.App.Tests/Sholto.App.Tests.csproj\` (add the TestSupport.Platform reference)

**Interfaces:**
- Consumes: \`IResourceSampler.Sample() : ResourceSample?\` and \`ResourceSample(double CpuPercent, double MemoryUsedPercent)\`.
- Produces:
  - \`public readonly record struct CpuTimes(ulong Idle, ulong Kernel, ulong User)\`: 100 ns units; Kernel includes Idle.
  - \`public readonly record struct PhysicalMemory(ulong Total, ulong Available)\`: bytes.
  - \`public interface IWindowsSystemCounters { CpuTimes? ReadCpuTimes(); PhysicalMemory? ReadPhysicalMemory(); }\`
  - \`public sealed class Kernel32SystemCounters : IWindowsSystemCounters\`: \`GetSystemTimes\` and \`GlobalMemoryStatusEx\`
    (\`MEMORYSTATUSEX.dwLength = 64\`).
  - \`public sealed class WindowsResourceSampler(IWindowsSystemCounters counters) : IResourceSampler\`

- [ ] **Step 1: Write the failing tests.** \`FakeWindowsSystemCounters\` returns queued readings, and \`null\` when its
  queue is set to fail.

\`\`\`csharp
[Fact] public void First_sample_only_primes()            // Cpu(100,200,100), Mem(16 GiB, 4 GiB) -> Assert.Null
[Fact] public void Cpu_is_busy_over_total_with_kernel_counting_idle()
    // Cpu(100,200,100) then Cpu(150,300,200), Mem(16 GiB, 4 GiB) -> second Sample() == new ResourceSample(75.0, 75.0)
[Fact] public void No_elapsed_time_is_no_reading()        // same Cpu twice after priming -> Assert.Null
[Fact] public void Counters_going_backwards_is_no_reading_and_reprimes()
    // (150,300,200) then (100,200,100) -> Null; then (150,300,200) -> CpuPercent 75.0
[Fact] public void A_failed_read_is_no_reading()          // ReadCpuTimes null -> Null; Mem null or Total 0 -> Null
[WindowsOnlyFact("reads kernel32")] public void Real_counters_give_percentages()
    // new WindowsResourceSampler(new Kernel32SystemCounters()); Sample(); Thread.Sleep(250);
    // var s = Sample(); Assert.NotNull(s); both values in [0, 100]
\`\`\`

- [ ] **Step 2: Run it.** \`dotnet test tests/Sholto.App.Tests --filter "FullyQualifiedName~WindowsResourceSamplerTests"\`.
  Expected: FAIL (types missing).
- [ ] **Step 3: Implement.**
  - CPU: \`100 * (1 - dIdle / (dKernel + dUser))\`, clamped to [0, 100].
  - Memory: \`100 * (1 - Available / Total)\`.
  - Priming, null-on-failure and the doc comment mirror \`ProcResourceSampler\`.
  - A non-positive \`dKernel + dUser\` is no reading, and the new reading becomes the baseline.
- [ ] **Step 4: Run it.** Expected: PASS. The WindowsOnly test is skipped on Linux.
- [ ] **Step 5: Commit.** \`feat: sample CPU and memory on Windows\`

### Task 3: C8, the Windows animation setting

**Files:**
- Create: \`src/Sholto.Interface.MainUI/Controls/CollapseToIcon/WindowsAnimationSetting.cs\`
- Modify: \`src/Sholto.Host/LiveEntities.cs:117\`
- Test: \`tests/Sholto.Interface.MainUI.Tests/CollapseToIcon/WindowsAnimationSettingTests.cs\`
- Modify: \`tests/Sholto.Interface.MainUI.Tests/Sholto.Interface.MainUI.Tests.csproj\` (TestSupport.Platform reference)

**Interfaces:**
- Consumes: \`IDesktopAnimationSetting.Read() : string?\`, which returns "true", "false" or null.
- Produces: \`public sealed class WindowsAnimationSetting : IDesktopAnimationSetting\`.
  - It calls \`SystemParametersInfoW(0x1042 /* SPI_GETCLIENTAREAANIMATION */, 0, out int enabled, 0)\` in user32.
  - Non-zero return: "true" when \`enabled != 0\`, else "false".
  - Zero return, or the DLL is missing: null.

- [ ] **Step 1: Write the failing tests.**

\`\`\`csharp
[WindowsOnlyFact("reads user32")] public void Reads_the_animation_effects_switch()
    => Assert.Contains(new WindowsAnimationSetting().Read(), new[] { "true", "false" });
[LinuxOnlyFact("user32 is absent")] public void Off_Windows_it_reads_nothing()
    => Assert.Null(new WindowsAnimationSetting().Read());
\`\`\`

- [ ] **Step 2: Run it.** \`dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~WindowsAnimationSettingTests"\`.
  Expected: FAIL (type missing).
- [ ] **Step 3: Implement it, then compose it in \`LiveEntities.cs:117\`:**
  \`IDesktopAnimationSetting animation = OperatingSystem.IsWindows() ? new WindowsAnimationSetting() : new GsettingsAnimationSetting();\`
  Pass \`animation\` to \`DesktopMotionPreference\`. Leave \`tools/Sholto.Interface.MainUI.Harness/Ui/BenchAppFactory.cs:63\`
  as it is.
- [ ] **Step 4: Run it.** Expected: PASS on Linux; the Linux-only test runs.
- [ ] **Step 5: Commit.** \`feat: follow the Windows animation-effects switch\`

### Task 4: C3, MMCSS for the audio thread

**Files:**
- Create in \`src/Sholto.App.Audio/Scheduling/\`: \`MmcssJoin.cs\`, \`IMmcss.cs\`, \`AvrtMmcss.cs\`,
  \`MmcssAudioThreadPromoter.cs\`
- Modify: \`src/Sholto.App.Audio/Scheduling/AudioPriorityOptions.cs\` (add \`MmcssTask\`) and its defaults test
  \`tests/Sholto.App.Audio.Tests/Scheduling/AudioPriorityOptionsTests.cs\`
- Modify: \`src/Sholto.App.Audio/Scheduling/IAudioThreadPromoter.cs\` (doc comment only)
- Test: \`tests/Sholto.App.Audio.Tests/Scheduling/MmcssAudioThreadPromoterTests.cs\` and \`FakeMmcss.cs\`

**Interfaces:**
- Consumes: \`IThreadScheduling.NameCurrentThread(string)\` and \`AudioPriorityOptions.Enabled\`.
- Produces:
  - \`public readonly record struct MmcssJoin(bool Joined, uint TaskIndex, int Error)\`
  - \`public interface IMmcss { MmcssJoin Join(string taskName); }\`: joins the *calling* thread.
  - \`public sealed class AvrtMmcss : IMmcss\`: \`AvSetMmThreadCharacteristicsW\` in avrt.dll (\`CharSet.Unicode\`,
    \`SetLastError = true\`). A missing DLL gives \`MmcssJoin(false, 0, -1)\`. The handle is never reverted, because the
    thread ends with its device.
  - \`AudioPriorityOptions.MmcssTask\` = \`"Pro Audio"\`
  - \`public sealed class MmcssAudioThreadPromoter(IThreadScheduling scheduling, IMmcss mmcss, IOptions<AudioPriorityOptions> options, ILog log) : IAudioThreadPromoter\`

- [ ] **Step 1: Write the failing tests.**
  - \`FakeMmcss\` records the task name, its call count and \`Environment.CurrentManagedThreadId\`, and returns a set result.
  - The log fake records each line with the thread id that wrote it.
  - Logged lines are awaited by polling for up to 2 s.

\`\`\`csharp
[Fact] public void Announce_joins_Pro_Audio_on_the_calling_thread()
    // Assert.Equal("Pro Audio", mmcss.Task); Assert.Equal(Environment.CurrentManagedThreadId, mmcss.ThreadId)
[Fact] public void Announce_names_the_thread_sholto_audio()     // scheduling.Name == "sholto-audio"
[Fact] public void Disabled_priority_does_not_join()            // Enabled = false -> mmcss.Calls == 0
[Fact] public void A_join_is_logged_off_the_audio_thread()
    // Join -> (true, 7, 0); line == "audio thread joined MMCSS 'Pro Audio' (task index 7)"; line's thread != caller's
[Fact] public void A_failed_join_is_logged_with_its_error()
    // Join -> (false, 0, 1552); line == "audio thread could not join MMCSS 'Pro Audio' (error 1552); it stays at normal priority"
\`\`\`

- [ ] **Step 2: Run it.** \`dotnet test tests/Sholto.App.Audio.Tests --filter "FullyQualifiedName~MmcssAudioThreadPromoterTests"\`.
  Expected: FAIL.
- [ ] **Step 3: Implement \`Announce()\`.**
  - If \`!Enabled\`, return.
  - Otherwise call \`NameCurrentThread("sholto-audio")\`, then \`_mmcss.Join(_task)\`, both on the calling thread.
  - Queue the log line with \`ThreadPool.UnsafeQueueUserWorkItem\`.
  - Add to \`IAudioThreadPromoter\`'s doc: "MMCSS (Windows) can only promote the calling thread, so its promoter joins
    inside Announce; only the log line leaves the audio thread."
- [ ] **Step 4: Run it, plus \`AudioPriorityOptionsTests\`.** Expected: PASS.
- [ ] **Step 5: Commit.** \`feat: join MMCSS Pro Audio from the audio thread on Windows\`

### Task 5: C4, Windows thread scheduling

**Files:**
- Create: \`src/Sholto.App.Analysis/Scheduling/WindowsThreadScheduling.cs\`
- Test: \`tests/Sholto.App.Analysis.Tests/Scheduling/WindowsThreadSchedulingTests.cs\`
- Modify: \`tests/Sholto.App.Analysis.Tests/Sholto.App.Analysis.Tests.csproj\` (TestSupport.Platform reference)

**Interfaces:**
- Produces: \`public sealed class WindowsThreadScheduling : IThreadScheduling\`, all in kernel32:
  - \`CurrentThreadId()\` = \`(int)GetCurrentThreadId()\`;
  - \`NameCurrentThread(name)\` = \`SetThreadDescription(GetCurrentThread(), name)\`;
  - \`SetCurrentThreadIdle()\` = \`SetThreadPriority(GetCurrentThread(), 0x00010000 /* THREAD_MODE_BACKGROUND_BEGIN */)\`,
    which also counts as true when the last error is 402 (\`ERROR_THREAD_MODE_ALREADY_BACKGROUND\`);
  - \`SetRtTimeLimit(_)\` = \`false\`, with no native call.

- [ ] **Step 1: Write the failing tests.**

\`\`\`csharp
[Fact] public void Rt_time_limit_is_not_a_Windows_concept()
    => Assert.False(new WindowsThreadScheduling().SetRtTimeLimit(200_000));
[WindowsOnlyFact("kernel32")] public void Thread_ids_are_native_and_per_thread()
    // id > 0; same id twice on one thread; a new Thread sees a different id
[WindowsOnlyFact("kernel32")] public void A_thread_goes_idle_and_stays_idle_when_asked_again()
    // on a new Thread: SetCurrentThreadIdle() true, then true again
[WindowsOnlyFact("kernel32")] public void Naming_the_thread_does_not_throw()
\`\`\`

- [ ] **Step 2: Run it.** \`dotnet test tests/Sholto.App.Analysis.Tests --filter "FullyQualifiedName~WindowsThreadSchedulingTests"\`.
  Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run it.** Expected: PASS.
- [ ] **Step 5: Commit.** \`feat: background-mode analysis threads on Windows\`

### Task 6: C4, confine every background process after it starts

**Files:**
- Modify: \`src/Sholto.App.ExternalTools/ExternalToolRunner.cs\` (constructor; confine at line 106, before \`_pauser?.Track\`)
- Modify: \`src/Sholto.App.ExternalTools/WorkerProbingStemDevice.cs\` (constructor; confine after \`Process.Start\`, line 42)
- Modify: \`src/Sholto.App.Audio/FfmpegDecodeStrategy.cs\` (constructor; confine after line 58, only when the background
  command was used)
- Test: \`tests/Sholto.App.ExternalTools.Tests/ExternalToolRunnerTests.cs\`,
  \`WorkerProbingStemDeviceConfineTests.cs\`, \`RecordingProcessConfiner.cs\` and \`RecordingBatchPauser.cs\` (all in
  \`tests/Sholto.App.ExternalTools.Tests/\`)
- Test: \`tests/Sholto.App.Audio.Tests/FfmpegDecodeStrategyTests.cs\` and \`RecordingProcessConfiner.cs\` (one copy per test
  project)

**Interfaces:**
- Consumes: \`IProcessConfiner\` (Task 1) and \`IBatchProcessPauser.Track(int pid) : IDisposable\`.
- Produces (the new parameter is last and optional, like the existing ones):
  - \`ExternalToolRunner(IToolOutcomeFactory outcomes, IBackgroundCommandFactory? background = null, IBatchProcessPauser? pauser = null, IProcessConfiner? confiner = null)\`
  - \`WorkerProbingStemDevice(string workerBinaryPath, TimeSpan timeout, ILogFactory logs, IBackgroundCommandFactory? commands = null, IProcessConfiner? confiner = null)\`
  - \`FfmpegDecodeStrategy(string ffmpegPath, IBackgroundCommandFactory? background = null, IBatchRunContext? batch = null, IProcessConfiner? confiner = null)\`

- [ ] **Step 1: Write the failing tests.** Both recording fakes append to one shared \`List<string>\`.

\`\`\`csharp
// ExternalToolRunnerTests, sh-based like its neighbours (returns early when sh is absent)
[Fact] public async Task Confines_the_tool_before_tracking_it_and_releases_it_last()
    // events == ["confine", "track", "release-track", "release-confine"]
// FfmpegDecodeStrategyTests (needs ffmpeg like its neighbours)
[Fact] public void Ffmpeg_is_confined_only_inside_a_batch()
    // decode once inside BatchRunContext.Enter(): confiner.Count == 1; once outside: still 1
// WorkerProbingStemDeviceConfineTests, built the way ProbeRig builds the device
[Fact] public async Task The_probe_process_is_confined()   // confiner.Count == 1
\`\`\`

- [ ] **Step 2: Run them with filters on the three test classes.** Expected: FAIL (constructor arity).
- [ ] **Step 3: Implement.**
  - The confinement is a \`using\` declared *before* \`tracking\`, so it is disposed after it.
  - \`FfmpegDecodeStrategy\` confines only when \`batch.InBatch\` chose the background command.
- [ ] **Step 4: Run them.** Expected: PASS.
- [ ] **Step 5: Commit.** \`feat: confine background tools right after they start\`

### Task 7: C4 and C5, the Windows job-object process group

**Files:**
- Create in \`src/Sholto.App.ExternalTools/Confinement/\`: \`IJobObjectApi.cs\`, \`Kernel32JobObjectApi.cs\`,
  \`JobObjectProcessGroup.cs\`
- Modify: \`src/Sholto.App.Analysis/Scheduling/BackgroundWorkOptions.cs\` and
  \`tests/Sholto.App.Analysis.Tests/Scheduling/BackgroundWorkOptionsTests.cs\`
- Test: \`tests/Sholto.App.ExternalTools.Tests/Confinement/JobObjectProcessGroupTests.cs\` and \`FakeJobObjectApi.cs\`

**Interfaces:**
- Consumes: \`IProcessConfiner\` (Task 1), \`IProcessTreeSignaller { void Stop(int rootPid); void Continue(int rootPid); }\`.
- Produces:
  - \`BackgroundWorkOptions.JobCpuWeight\` = \`1\` (Windows range 1-9) and \`BackgroundWorkOptions.PausedJobCpuRate\` = \`1\`
    (cycles per 10,000).
  - \`IJobObjectApi\`, where \`Create\` returns 0 on failure:

    \`\`\`csharp
    public interface IJobObjectApi
    {
        nint Create();
        bool LimitToIdlePriority(nint job);      // PRIORITY_CLASS (0x20) | KILL_ON_JOB_CLOSE (0x2000), IDLE_PRIORITY_CLASS (0x40)
        bool SetCpuWeight(nint job, int weight); // CPU rate control ENABLE (0x1) | WEIGHT_BASED (0x2)
        bool SetCpuHardCap(nint job, int rate);  // ENABLE (0x1) | HARD_CAP (0x4), CpuRate = rate
        bool Assign(nint job, Process process);
        void Close(nint job);
    }
    \`\`\`
  - \`Kernel32JobObjectApi : IJobObjectApi\`: \`CreateJobObjectW\`; \`SetInformationJobObject\` with class 9
    (\`JOBOBJECT_EXTENDED_LIMIT_INFORMATION\`) and class 15 (\`JOBOBJECT_CPU_RATE_CONTROL_INFORMATION\`);
    \`AssignProcessToJobObject(job, process.Handle)\`; \`CloseHandle\`.
  - \`public sealed class JobObjectProcessGroup(IJobObjectApi api, IOptions<BackgroundWorkOptions> options, ILog log) : IProcessConfiner, IProcessTreeSignaller\`
    keeps a pid-to-job map.

- [ ] **Step 1: Write the failing tests.** The fake returns job handle 42, records calls as strings, and can be told
  to fail \`Create\` or \`Assign\`. Every test uses \`Process.GetCurrentProcess()\`; the fake never touches it.

\`\`\`csharp
[Fact] public void Confine_puts_the_process_in_an_idle_weight_1_job()
    // calls == ["create", "idle:42", "weight:42:1", $"assign:42:{pid}"]
[Fact] public void Stop_caps_the_job_and_Continue_restores_the_weight()
    // after Confine: Stop(pid) adds "cap:42:1"; Continue(pid) adds "weight:42:1"
[Fact] public void Stop_and_Continue_ignore_an_unknown_pid()     // no calls
[Fact] public void Releasing_the_confinement_closes_the_job_and_forgets_the_pid()
    // Dispose adds "close:42"; a later Stop(pid) adds nothing
[Fact] public void A_failed_assign_closes_the_job_and_logs_once()
    // Assign false on two Confines: each ends "close:42"; exactly one log line containing "could not"; no throw
[Fact] public void A_failed_create_returns_a_harmless_confinement()  // only "create"; Dispose does not throw
[WindowsOnlyFact("job objects")] public void A_confined_child_runs_at_idle_priority_and_dies_with_its_job()
    // start cmd.exe /c ping -n 30 127.0.0.1 >nul; Confine with Kernel32JobObjectApi;
    // Assert.Equal(ProcessPriorityClass.Idle, p.PriorityClass); Dispose; Assert.True(p.WaitForExit(5000))
\`\`\`

- [ ] **Step 2: Run it.** \`dotnet test tests/Sholto.App.ExternalTools.Tests --filter "FullyQualifiedName~JobObjectProcessGroupTests"\`.
  Expected: FAIL.
- [ ] **Step 3: Implement.**
  - One private lock guards the map and every API call that uses a job handle, so a handle is never used after
    \`Close\`.
  - Log the first failure of each kind (create, limit, assign) and drop the repeats:
    \`"could not <kind> a job object for <process name> (error <n>); it runs at normal priority"\`.
  - The nested Win32 structs follow the Windows SDK layout, including \`IO_COUNTERS\` inside the extended limit
    information.
- [ ] **Step 4: Run it, plus \`BackgroundWorkOptionsTests\`.** Expected: PASS.
- [ ] **Step 5: Commit.** \`feat: idle-priority job objects that pause during play on Windows\`

### Task 8: C1 stage 1, read the controller endpoint and add exclusive mode

**Files:**
- Create in \`src/Sholto.App.Audio/Output/\`: \`EndpointFormat.cs\`, \`IEndpointFormatProbe.cs\`, \`NoEndpointFormatProbe.cs\`,
  \`WasapiEndpointFormatProbe.cs\`, \`IChannelMaskReader.cs\`, \`ChannelMaskReader.cs\`, \`ChannelLayoutVerdict.cs\`,
  \`ChannelLayoutReading.cs\`, \`IChannelLayoutCheck.cs\`, \`ChannelLayoutCheck.cs\`
- Modify:
  - \`src/Sholto.App.Audio/AudioEngine.cs\`: constructor, plus \`Start\` at lines 135-150;
  - \`src/Sholto.App.Audio/AudioOutputOptions.cs\`;
  - \`src/Sholto.App/AudioEngineFactory.cs\`;
  - \`src/Sholto.Host/AudioOutputOptionsFactory.cs\`;
  - \`src/Sholto.Host/SholtoOptions.cs:127\`;
  - \`src/Sholto.Host/AppStackFactory.cs:137\`.
- Test:
  - \`tests/Sholto.App.Audio.Tests/Output/ChannelLayoutCheckTests.cs\`, \`ChannelMaskReaderTests.cs\` and
    \`WasapiEndpointFormatProbeTests.cs\`;
  - \`tests/Sholto.Host.Tests/PriorityOptionsFactoryTests.cs\`;
  - \`tests/Sholto.App.Audio.Tests/AudioOutputOptionsTests.cs\`.

**Interfaces:**
- Produces:

\`\`\`csharp
public sealed record EndpointFormat(int Channels, int SampleRate, uint ChannelMask);
public interface IEndpointFormatProbe { EndpointFormat? Probe(string deviceName); }
public interface IChannelMaskReader { uint Read(NAudio.Wave.WaveFormat format); }
public enum ChannelLayoutVerdict { Unknown, Passthrough, CueLeaksIntoMaster, NoCueChannels }
public sealed record ChannelLayoutReading(EndpointFormat? Endpoint, ChannelLayoutVerdict Verdict) { public string Describe(); }
public interface IChannelLayoutCheck { ChannelLayoutReading Check(string deviceName, int openedChannels); }
public sealed class ChannelLayoutCheck(IEndpointFormatProbe probe) : IChannelLayoutCheck
public sealed class WasapiEndpointFormatProbe(IChannelMaskReader masks) : IEndpointFormatProbe
\`\`\`

- More produced members:
  - \`AudioOutputOptions.ShareMode\` (\`SoundFlow.Backends.MiniAudio.Enums.ShareMode\`) = \`Shared\`.
  - \`AudioOutputOptionsFactory(Func<string, string?> env, bool windows)\`.
  - \`AudioEngine\` and \`AudioEngineFactory\` each take \`IChannelLayoutCheck layoutCheck\`, placed straight after
    \`IAudioTimingReporter timingReporter\`.
- The verdict rules, first match wins:
  1. \`openedChannels < 4\` gives NoCueChannels.
  2. A null endpoint gives Unknown.
  3. \`Channels != 4\` or mask 0 gives Unknown.
  4. Mask \`0x107\` gives Passthrough.
  5. Anything else gives CueLeaksIntoMaster.

- [ ] **Step 1: Write the failing tests.**

\`\`\`csharp
// ChannelLayoutCheckTests (fake probe)
[Theory]
[InlineData(4, 0x107u, 4, ChannelLayoutVerdict.Passthrough)]
[InlineData(4, 0x33u,  4, ChannelLayoutVerdict.CueLeaksIntoMaster)]
[InlineData(4, 0x603u, 4, ChannelLayoutVerdict.CueLeaksIntoMaster)]
[InlineData(4, 0x0u,   4, ChannelLayoutVerdict.Unknown)]
[InlineData(6, 0x3Fu,  4, ChannelLayoutVerdict.Unknown)]
[InlineData(2, 0x3u,   2, ChannelLayoutVerdict.NoCueChannels)]
public void Verdict_follows_the_endpoint_mask(int ch, uint mask, int opened, ChannelLayoutVerdict expected)
[Fact] public void An_endpoint_that_is_not_found_is_unknown()
    // probe returns null -> Verdict Unknown; Describe() == "controller endpoint format unknown"
[Fact] public void A_leak_says_what_to_try()
    // (4, 48000, 0x33) -> Describe() ==
    // "controller endpoint is 4ch mask 0x33: Windows mixes cue into master; try SHOLTO_AUDIO_SHARE_MODE=exclusive"
// Describe() for the others:
//   Passthrough   "controller endpoint is 4ch mask 0x107: master and cue map 1:1"
//   Unknown+known "controller endpoint is {ch}ch mask 0x{mask:X}: channel layout unknown, run Bench channel-test"
//   NoCueChannels "controller opened with fewer than 4 channels: no cue output"
// ChannelMaskReaderTests (NAudio.Core runs on Linux)
[Fact] public void Reads_the_extensible_mask()      // new WaveFormatExtensible(48000, 32, 4, 0x33) -> 0x33u
[Fact] public void A_plain_format_has_no_mask()     // WaveFormat.CreateIeeeFloatWaveFormat(48000, 2) -> 0u
[Fact] public void NAudio_fills_a_zero_mask_with_FL_FR_FC_LFE()   // new WaveFormatExtensible(48000, 32, 4, 0) -> 0xFu
// WasapiEndpointFormatProbeTests
[WindowsOnlyFact("WASAPI")] public void An_unknown_device_name_is_null()
    // new WasapiEndpointFormatProbe(new ChannelMaskReader()).Probe("no such device 7f3a") is null
// PriorityOptionsFactoryTests
[Theory]
[InlineData(true, "exclusive", ShareMode.Exclusive)]
[InlineData(true, "EXCLUSIVE", ShareMode.Exclusive)]
[InlineData(true, "shared", ShareMode.Shared)]
[InlineData(true, null, ShareMode.Shared)]
[InlineData(false, "exclusive", ShareMode.Shared)]
public void Exclusive_share_mode_is_read_on_Windows_only(bool windows, string? value, ShareMode expected)
// AudioOutputOptionsTests: the defaults test also pins ShareMode == ShareMode.Shared
\`\`\`

- [ ] **Step 2: Run them with filters on the five test classes.** Expected: FAIL.
- [ ] **Step 3: Implement the \`Output/\` types.**
  - \`ChannelMaskReader\`: when \`Encoding == WaveFormatEncoding.Extensible\`, serialize the format with a \`BinaryWriter\`
    and read the little-endian \`uint\` at byte offset 24 (a 4-byte size prefix, the 18-byte WAVEFORMATEX, then the
    2-byte \`wValidBitsPerSample\`). Otherwise return 0.
  - \`WasapiEndpointFormatProbe\`: open \`MMDeviceEnumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)\`,
    take the first whose \`FriendlyName\` equals the device name (\`OrdinalIgnoreCase\`), and read
    \`device.AudioClient.MixFormat\`. Any exception gives null. Dispose what is opened.
- [ ] **Step 4: Thread the check and the share mode through.**
  - \`AudioOutputOptionsFactory\` reads \`SHOLTO_AUDIO_SHARE_MODE\` only when \`windows\` is true.
  - \`SholtoOptions.cs:127\` passes \`OperatingSystem.IsWindows()\`.
  - \`AppStackFactory.cs:137\` passes \`new ChannelLayoutCheck(OperatingSystem.IsWindows() ? new WasapiEndpointFormatProbe(new ChannelMaskReader()) : new NoEndpointFormatProbe())\`.
    Task 10 replaces this line.
- [ ] **Step 5: In \`AudioEngine.Start\`, set the share mode and log the reading.**
  - Set \`cfg.Playback.ShareMode = _output.ShareMode\` before the device opens.
  - After the \`DeviceStarted\` log, when \`haveController\`:
    \`var reading = _layoutCheck.Check(target.Name, channels); if (reading.Endpoint is not null) _log.Info(reading.Describe());\`
- [ ] **Step 6: Fall back from a refused exclusive open.**
  - Wrap \`InitializePlaybackDevice\` with \`catch (Exception ex) when (cfg.Playback.ShareMode == ShareMode.Exclusive)\`.
  - In the catch: \`_log.Warn($"exclusive mode refused by '{target.Name}' ({ex.Message}); using shared mode")\`, set
    \`Shared\`, and open again.
  - There is no unit test, because \`MiniAudioEngine\` is concrete. Task 12 row H1.9 checks it.
- [ ] **Step 7: Run the Step 1 tests.** Expected: PASS.
- [ ] **Step 8: Commit.** \`feat: log the controller endpoint's channel layout and allow exclusive mode on Windows\`

### Task 9: C1 stage 1, the Bench \`channel-test\` verb

**Files:**
- Create in \`tools/Sholto.Interface.Bench/Channels/\`: \`IChannelTestCommand.cs\`, \`ChannelTestCommand.cs\`,
  \`ToneFrameWriter.cs\`, \`SingleChannelTone.cs\`, \`ISingleChannelToneFactory.cs\`, \`SingleChannelToneFactory.cs\`
- Modify: \`tools/Sholto.Interface.Bench/BenchCli.cs\` (constructor; switch arm \`"channel-test" => channelTest.Run(args[1..])\`;
  usage line), \`tools/Sholto.Interface.Bench/Program.cs\` (compose), \`tools/Sholto.Interface.Bench/README.md\` (one line)
- Test: \`tests/Sholto.Interface.Bench.Tests/Channels/ToneFrameWriterTests.cs\`

**Interfaces:**
- Produces:
  - \`IChannelTestCommand.Run(string[] args) : int\`.
  - Arguments: \`channel-test --channel <1-4> [--device "<name>"] [--seconds 3] [--exclusive]\`.
    - The default device is the first playback device reporting at least 4 channels.
    - It exits 2 on no such device or a channel outside 1-4.
  - It opens the device at 4 channels, F32, 48000 Hz, 20 ms x 3 periods, and plays 440 Hz at amplitude 0.25 on that
    channel only.
  - It prints \`{"device": "...", "channel": n, "openedChannels": 4, "shareMode": "Shared"}\` and exits 0.
  - \`ToneFrameWriter(int channelIndex, double frequencyHz, int sampleRate, float amplitude)\` with
    \`void Write(Span<float> interleaved, int channels)\`; the phase carries across calls.
  - \`ISingleChannelToneFactory.Create(SfEngine engine, AudioFormat format, int channelIndex) : SoundComponent\`.

- [ ] **Step 1: Write the failing tests.**

\`\`\`csharp
[Fact] public void Only_the_chosen_channel_carries_the_tone()
    // new ToneFrameWriter(2, 440, 48000, 0.25f); Write(new float[4800 * 4], 4)
    // every sample with i % 4 != 2 is 0; max |x| over i % 4 == 2 is 0.25 within 1e-3
[Fact] public void Phase_carries_across_calls()
    // writing 480 frames twice equals writing 960 frames once (exact)
\`\`\`

- [ ] **Step 2: Run it.** \`dotnet test tests/Sholto.Interface.Bench.Tests --filter "FullyQualifiedName~ToneFrameWriterTests"\`.
  Expected: FAIL.
- [ ] **Step 3: Implement.** \`SingleChannelTone.GenerateAudio\` delegates to its \`ToneFrameWriter\`. \`ChannelTestCommand\`
  uses its own \`MiniAudioEngine\` and \`MiniAudioDeviceConfig\` (Playback.ShareMode from \`--exclusive\`).
- [ ] **Step 4: Run it.** Expected: PASS.
- [ ] **Step 5: Commit.** \`feat: Bench channel-test plays a tone on one output channel\`

### Task 10: Compose the Windows services in one place

**Files:**
- Create in \`src/Sholto.Host/Platform/\`: \`PlatformKind.cs\`, \`PlatformServices.cs\`, \`IPlatformServicesFactory.cs\`,
  \`PlatformServicesFactory.cs\`
- Modify:
  - \`src/Sholto.Host/AppStackFactory.cs\`: lines 51-61, 104-106, and the probe argument at 137;
  - \`src/Sholto.Host/ExternalToolStackFactory.cs\`: constructor, line 99, and the \`ExternalToolRunner\` construction;
  - \`src/Sholto.Host/SholtoStackFactory.cs\`: constructor and line 85;
  - \`CHANGELOG.md\`, plus any \`docs/*.md\` line that says these behaviours are Linux-only.
- Test: \`tests/Sholto.Host.Tests/Platform/PlatformServicesFactoryTests.cs\`

**Interfaces:**
- Consumes: Tasks 1-8: \`WindowsThreadScheduling\`, \`JobObjectProcessGroup\`, \`Kernel32JobObjectApi\`,
  \`MmcssAudioThreadPromoter\`, \`AvrtMmcss\`, \`WindowsResourceSampler\`, \`Kernel32SystemCounters\`, \`NoProcessConfiner\`,
  \`WasapiEndpointFormatProbe\`, \`ChannelMaskReader\`, \`NoEndpointFormatProbe\`, \`ChannelLayoutCheck\`.
- Produces:

\`\`\`csharp
public enum PlatformKind { Linux, Windows, Other }
public sealed record PlatformServices(
    IThreadScheduling ThreadScheduling, IBackgroundToolProbe ToolProbe, IProcessTreeSignaller TreeSignaller,
    IProcessConfiner Confiner, IAudioThreadPromoter AudioPromoter, IResourceSampler ResourceSampler,
    IEndpointFormatProbe EndpointProbe);
public interface IPlatformServicesFactory { PlatformServices Create(PlatformKind kind); }
public sealed class PlatformServicesFactory(IOptions<AudioPriorityOptions> audioPriority,
    IOptions<BackgroundWorkOptions> backgroundWork, Func<string, string?> env, ILogFactory logs) : IPlatformServicesFactory
\`\`\`

- What \`Create\` returns for each platform:
  - **Linux** (today's choices, moved): \`LinuxThreadScheduling\`, \`LinuxBackgroundToolProbe(env)\`,
    \`LinuxProcessTreeSignaller\`, \`NoProcessConfiner\`, \`AudioThreadPromoter(scheduling, new RtkitRealtimeKit(), ...)\`,
    \`ProcResourceSampler("/proc/stat", "/proc/meminfo")\`, \`NoEndpointFormatProbe\`.
  - **Windows:** \`WindowsThreadScheduling\`, \`NoBackgroundToolProbe\`, and one
    \`JobObjectProcessGroup(new Kernel32JobObjectApi(), backgroundWork, logs.Create("Batch"))\` as both \`TreeSignaller\` and
    \`Confiner\`. Then \`MmcssAudioThreadPromoter(scheduling, new AvrtMmcss(), audioPriority, logs.Create("AudioPriority"))\`,
    \`WindowsResourceSampler(new Kernel32SystemCounters())\`, \`WasapiEndpointFormatProbe(new ChannelMaskReader())\`.
  - **Other:** the Null and No classes, with \`AudioThreadPromoter(new NullThreadScheduling(), new NullRealtimeKit(), ...)\`.
- \`ExternalToolStackFactory\` and \`SholtoStackFactory\` each take \`IProcessConfiner confiner\`, last, and pass it into
  \`ExternalToolRunner\`, \`WorkerProbingStemDevice\` and \`FfmpegDecodeStrategy\`.

- [ ] **Step 1: Write the failing tests.** Each runs on Linux; no constructor makes a native call.

\`\`\`csharp
[Fact] public void Windows_promotes_the_audio_thread_with_MMCSS_not_rtkit()
    // Assert.IsType<MmcssAudioThreadPromoter>(Create(PlatformKind.Windows).AudioPromoter)
[Fact] public void Windows_confines_and_pauses_through_one_job_group()
    // Assert.IsType<JobObjectProcessGroup>(s.Confiner); Assert.Same(s.Confiner, s.TreeSignaller)
[Fact] public void Windows_reads_its_own_scheduling_counters_and_endpoints()
    // IsType<WindowsThreadScheduling>, IsType<WindowsResourceSampler>, IsType<WasapiEndpointFormatProbe>
[Fact] public void Linux_keeps_todays_services()
    // IsType<LinuxThreadScheduling>, <AudioThreadPromoter>, <LinuxProcessTreeSignaller>, <NoProcessConfiner>,
    // <ProcResourceSampler>, <NoEndpointFormatProbe>
[Fact] public void Other_platforms_get_the_null_services()
    // IsType<NullThreadScheduling>, <NullProcessTreeSignaller>, <NoProcessConfiner>, <NullResourceSampler>
\`\`\`

- [ ] **Step 2: Run it.** \`dotnet test tests/Sholto.Host.Tests --filter "FullyQualifiedName~PlatformServicesFactoryTests"\`.
  Expected: FAIL.
- [ ] **Step 3: Implement the factory, then rewire \`AppStackFactory\`.**
  - Work out \`kind\` once from \`OperatingSystem.IsLinux()\` / \`IsWindows()\`.
  - Replace the ternaries at 51-61 and 104-106 with \`platform.*\`.
  - Line 137 becomes \`new ChannelLayoutCheck(platform.EndpointProbe)\`.
  - Pass \`platform.Confiner\` to both stack factories.
  - Leave \`NvmlGpuSource\` and the xrun monitor as they are.
- [ ] **Step 4: Update \`CHANGELOG.md\`** under \`## Unreleased\` > \`### Improved\`, these four lines exactly:
  - "On Windows, the audio thread now gets the system's pro-audio priority, so the decks hold up better when the PC is busy."
  - "On Windows, track analysis runs at low priority and pauses while a deck plays, as it already did on Linux."
  - "On Windows, the CPU and memory dot in the top bar now shows."
  - "On Windows, Sholto now follows the system's Animation effects switch."
- [ ] **Step 5: Run the Step 1 tests and \`HintCountQueryTests\`.** \`HintCountQueryTests\` composes the whole app.
  Expected: PASS.
- [ ] **Step 6: Commit.** \`refactor: choose every platform service in one PlatformServicesFactory\`

### Task 11: C2, say why master stays on the controller

**Files:**
- Modify: \`src/Sholto.App.Audio/IPipeWireRouter.cs\`, \`src/Sholto.App.Audio/PipeWireRouter.cs\`,
  \`src/Sholto.App.Audio/AudioEngine.cs:186\`
- Test: \`tests/Sholto.App.Audio.Tests/PipeWireRouterUnavailableReasonTests.cs\`

**Interfaces:**
- Produces: \`IPipeWireRouter.UnavailableReason : string\`.
  - Linux: \`"pw-link not available (not on PipeWire?)"\` (today's text).
  - Elsewhere: \`"a separate master speaker needs PipeWire, which is Linux only"\`.
  - \`ApplyPipeWireMasterRoute\` uses it in place of the literal.

- [ ] **Step 1: Write the failing test.**

\`\`\`csharp
[Theory]
[InlineData(true, "pw-link not available (not on PipeWire?)")]
[InlineData(false, "a separate master speaker needs PipeWire, which is Linux only")]
public void The_reason_names_what_is_missing(bool isLinux, string expected)
    // new PipeWireRouter(new PipeWireOwnPorts(), 1, isLinux, new LibcProcessEnvironment(isLinux), logs).UnavailableReason
\`\`\`

- [ ] **Step 2: Run it.** \`--filter "FullyQualifiedName~PipeWireRouterUnavailableReasonTests"\`. Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run it.** Expected: PASS.
- [ ] **Step 5: Commit.** \`fix: explain on Windows why master stays on the controller\`

**After wave 2:** run \`dotnet test Sholto.slnx\` once, fix any failures, then run
\`gh workflow run ci.yml --ref <branch>\` once and check that the Windows leg passes.

### Task 12: H1, the hardware session (Sebastian, Windows PC with the FLX4)

**Needs:** waves 0-2 merged; a win-x64 build (\`dotnet publish src/Sholto.Host -c Release -r win-x64 --self-contained\`);
the FLX4 connected; headphones and master speakers plugged into the FLX4. Note each result in the branch doc.

| Row | Do | Pass |
|---|---|---|
| H1.1 | Start Sholto; read the "controller endpoint" log line | Line present; note the mask |
| H1.2 | Bench \`channel-test --channel 1\`, then 2, 3 and 4 | 1 master L, 2 master R, 3 phones L, 4 phones R |
| H1.3 | If H1.2 fails: repeat with \`--exclusive\` | Same mapping |
| H1.4 | If both fail: set the speaker setup to Surround, if offered | Shared mapping passes |
| H1.5 | Log after start | "joined MMCSS 'Pro Audio'" |
| H1.6 | Library analysis running; Task Manager > Details | Stems and ffmpeg at Low |
| H1.7 | Play a deck during analysis | Stems CPU near 0 within 1 s |
| H1.8 | Device open, idle for 10 minutes | 0 dropouts in the log |
| H1.9 | Untick "Allow exclusive control"; set exclusive | "exclusive mode refused" logged; audio plays |
| H1.10 | Top bar; animation switch off, then restart | Dot shows; collapse animations instant |

Decisions:
- H1.2, H1.3 or H1.4 passes: C1 is done. If only H1.3 passed, add \`SHOLTO_AUDIO_SHARE_MODE=exclusive\` to the Windows
  install notes. If only H1.4 passed, add the speaker-setup step to them. Skip Task 14.
- All three fail: build Task 14.
- H1.8 shows dropouts at idle: build Task 15 with the smallest multiple, 4.0 or 5.0, that gives 0 in a repeat run.
- H1.6 or H1.7 fails: put it in the branch doc's Findings, with Task Manager figures, before any change.

### Task 13: B5, verify the Windows GPU pack pins

**Files:** \`sholto-deps.ps1\`, only if a pin fails.

- [ ] **Step 1 (cloud, Linux): check every Windows-only pin.** That is the \`Microsoft.ML.OnnxRuntime.Gpu.Windows\` nupkg
  and the six \`win_amd64\` wheels. \`curl -fL\` each URL from \`sholto-deps.ps1\` into the scratch folder and run
  \`sha256sum\`. Expected: every hash equals its pin.
- [ ] **Step 2: Re-pin only on a mismatch.** On a mismatch or a 404, replace that URL and SHA-256 with the same
  version's current artifact. If the version itself is gone, stop and report: changing the version changes
  \`SHOLTO_GPU_PACK_ID\` in both scripts and the parity test.
- [ ] **Step 3 (hardware: Windows with an NVIDIA GPU, driver 580 or later).** Run
  \`powershell -ExecutionPolicy Bypass -File install-deps.ps1\`, then the same with \`-Verify\`. Expected: the stems check
  prints \`self-test ok (cuda)\`.
- [ ] **Step 4: Commit, only if Step 2 changed a pin.** \`fix: re-pin <artifact> for the Windows GPU pack\`

### Task 14 (only if H1.2-H1.4 all fail): C1 stage 3, Sholto's own WASAPI output for the controller

**Files:**
- Create in \`src/Sholto.App.Audio/Output/\`:
  - \`IRenderSource.cs\`, \`SoundComponentRenderSource.cs\`, \`RouterSampleProvider.cs\`;
  - \`IPlaybackOutput.cs\`, \`SoundFlowPlaybackOutput.cs\`, \`WasapiPlaybackOutput.cs\`;
  - \`IWasapiPlaybackOutputFactory.cs\`, \`WasapiPlaybackOutputFactory.cs\`;
  - \`ControllerOutputBackend.cs\`, \`IControllerOutputChooser.cs\`, \`ControllerOutputChooser.cs\`.
- Modify:
  - \`AudioEngine.cs\`: hold an \`IPlaybackOutput\`, not an \`AudioPlaybackDevice\`; check the layout *before* opening.
  - \`AudioOutputOptions.cs\` and its factory: \`ControllerOutput\`, read from \`SHOLTO_CONTROLLER_OUTPUT\`.
  - \`AudioEngineFactory.cs\` and \`AppStackFactory.cs\`: inject the factory and the chooser.
  - \`CHANGELOG.md\` > \`### Fixed\`: "On Windows, the headphone cue no longer leaks into the master output on the DDJ-FLX4."
- Test: \`tests/Sholto.App.Audio.Tests/Output/ControllerOutputChooserTests.cs\`, \`RouterSampleProviderTests.cs\`

**Interfaces:**
- Consumes: \`EndpointFormat\`, \`ChannelLayoutReading\` and \`ChannelMaskReader\` (Task 8).
- Produces:
  - \`IRenderSource { void Render(Span<float> interleaved, int channels); }\`: \`SoundComponentRenderSource\` clears the
    span, then calls \`SoundComponent.Process(span, channels)\`.
  - \`RouterSampleProvider(IRenderSource source, EndpointFormat format) : NAudio.Wave.ISampleProvider\`. Its \`WaveFormat\` is
    \`new WaveFormatExtensible(format.SampleRate, 32, format.Channels, (int)format.ChannelMask)\`, always with the endpoint
    mask.
  - \`IPlaybackOutput : IDisposable { void Start(); void Stop(); }\`
  - \`IWasapiPlaybackOutputFactory.Create(string deviceName, EndpointFormat format, IRenderSource source) : IPlaybackOutput?\`
    uses \`new WasapiOut(device, AudioClientShareMode.Shared, true, PeriodMs * Periods)\`.
  - \`enum ControllerOutputBackend { Auto, MiniAudio, Wasapi }\`, with \`AudioOutputOptions.ControllerOutput\` = \`Auto\`.
  - \`IControllerOutputChooser.Choose(ChannelLayoutReading reading, ControllerOutputBackend requested, int engineSampleRate) : ControllerOutputBackend\`.
- The chooser rules, first match wins:
  1. \`requested == MiniAudio\` gives MiniAudio.
  2. A null endpoint gives MiniAudio.
  3. Sample rate other than \`engineSampleRate\`, or channels other than 4, gives MiniAudio.
  4. \`requested == Wasapi\` gives Wasapi.
  5. Auto with a CueLeaksIntoMaster verdict gives Wasapi.
  6. Anything else gives MiniAudio.

- [ ] **Step 1: Write the failing tests.** One \`[InlineData]\` per chooser rule. Plus:
  - \`Read_hands_the_source_exactly_the_requested_samples\`: \`Read(buf, 8, 3840)\` gives the source 3840 floats and 4
    channels, and returns 3840.
  - \`WaveFormat_carries_the_endpoint_mask\`: \`(4, 48000, 0x33)\` reads back mask \`0x33u\`, 4 channels, 48000 Hz, 32 bits.
- [ ] **Step 2: Run them.** Expected: FAIL.
- [ ] **Step 3: Implement.** When the rate differs, log
  \`"set the controller to {engineSampleRate} Hz in Windows sound settings to use Sholto's own output"\`.
- [ ] **Step 4: Run them.** Expected: PASS.
- [ ] **Step 5: Full suite once, then re-run H1.2 in the app.** Play deck A to master and cue deck B only. Expected: B
  is heard in the headphones only.
- [ ] **Step 6: Commit.** \`fix: own WASAPI output keeps cue out of master on Windows\`

### Task 15 (only if H1.8 shows idle dropouts): C6, the Windows late-callback threshold

**Files:** \`src/Sholto.App.Audio/AudioTimingOptions.cs\` (add \`WindowsLateGapBufferMultiple\`, default = the H1 value),
\`src/Sholto.Host/AudioTimingOptionsFactory.cs\` (\`+ bool windows\`), \`src/Sholto.Host/SholtoOptions.cs\`,
\`tests/Sholto.Host.Tests/AudioTimingOptionsFactoryTests.cs\`.

- [ ] **Step 1: Write the failing test.** \`Windows_uses_its_own_late_gap_multiple\`: with \`windows: true\`, \`Create().LateGapBufferMultiple\`
  equals the H1 value; with \`false\` it is \`3.0\`.
- [ ] **Step 2: Run it.** Expected: FAIL.
- [ ] **Step 3: Implement it.** Also pin the new default in the options defaults test.
- [ ] **Step 4: Run it.** Expected: PASS.
- [ ] **Step 5: Commit.** \`fix: raise the late-callback threshold on Windows\`

### Task 16 (only on request): C2, master on a second device with drift correction

**Files:**
- Create in \`src/Sholto.App.Audio/MasterSpeaker/\`:
  - \`MasterSpeakerOptions.cs\`;
  - \`IRingFillController.cs\`, \`RingFillController.cs\`;
  - \`IAdaptiveResampler.cs\`, \`CubicResampler.cs\`;
  - \`MasterSpeakerSource.cs\`, \`RingMasterTap.cs\`, \`CompositeMasterTap.cs\`.
- Modify: \`CueOutputRouter.cs\` and \`CueOutputRouterFactory.cs\` (add \`bool masterOffController\`), \`AudioEngine.cs\`
  (\`ApplyPipeWireMasterRoute\`'s unavailable branch), \`SholtoOptions.cs\`, \`CHANGELOG.md\`
- Test: \`tests/Sholto.App.Audio.Tests/MasterSpeaker/DriftSimulationTests.cs\`, \`CubicResamplerTests.cs\`, and
  \`tests/Sholto.App.Tests/CueRoutingTests.cs\` (one new test)

**Interfaces:**
- Produces:
  - \`MasterSpeakerOptions\`:
    - \`Enabled\` = false, \`RingMilliseconds\` = 200, \`TargetFillMilliseconds\` = 40, \`FillAverageCallbacks\` = 50;
    - \`ProportionalGain\` = 0.004, \`IntegralGain\` = 2e-6 (per callback), \`MaxRatioDeviation\` = 0.001.
  - \`IRingFillController.NextRatio(int availableFrames) : double\`. PI on the averaged relative fill error
    \`(fill - target) / target\`, clamped to \`1 +- MaxRatioDeviation\`.
  - \`IAdaptiveResampler.Read(IStereoSampleRing source, Span<float> stereoOut, double ratio) : int\`. 4-point cubic
    Hermite; it keeps 3 frames of history and returns the frames written.
  - \`MasterSpeakerSource : SoundComponent\` (2 channels; zero-fills on underrun and counts it).
  - \`RingMasterTap(IStereoSampleRing ring) : IMasterTap\` and \`CompositeMasterTap(IReadOnlyList<IMasterTap> taps) : IMasterTap\`.
  - With \`masterOffController\`, the router writes the taps first, then zeroes channels 1-2.
- When this route runs: only when \`!_pipeWireRouter.IsAvailable()\`, a distinct master speaker is chosen, and
  \`MasterSpeakerOptions.Enabled\` is on. The route reason is \`"routed to speakers: Sholto's drift-corrected output"\`.

- [ ] **Step 1: Write the failing tests.**

\`\`\`csharp
[Theory] [InlineData(1e-4)] [InlineData(-1e-4)]
public void Holds_the_ring_near_target_under_drift_for_ten_minutes(double drift)
    // producer: 960 frames per 20 ms; consumer: 960 frames per callback at 48000 * (1 + drift) Hz; 10 simulated minutes
    // no underrun after the first second; over the last 5 minutes |fill - 1920| < 480 frames
[Fact] public void Ratio_one_passes_a_ramp_through_unchanged()       // after the 2-frame start, within 1e-6
[Fact] public void A_1kHz_sine_keeps_its_level_at_ratio_1_0005()     // RMS within 0.1 dB of the input
[Fact] public void Master_off_controller_leaves_channels_1_2_silent_and_still_taps_master()
\`\`\`

- [ ] **Step 2: Run them.** Expected: FAIL.
- [ ] **Step 3: Implement.** If the drift test fails with these gains, tune them. Record the final values in the branch
  doc's Findings and pin them in the options defaults test.
- [ ] **Step 4: Run them.** Expected: PASS.
- [ ] **Step 5: Hardware check.** Play for 60 minutes with the FLX4 plus a second output device. Expected: no clicks, no
  audible pitch wobble, and Sebastian accepts the lag between the headphone cue and the master speaker.
- [ ] **Step 6: Commit.** \`feat: master on a separate speaker on Windows, drift-corrected\`
