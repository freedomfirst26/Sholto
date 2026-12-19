using Avalonia.Input;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>The system report's own view model: capability cards and headline from the boot-time probe, and the
/// <see cref="IModalContent"/> shape the modal shell reads.</summary>
public class SystemReportViewModelTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly SystemReportViewModel _vm;

    public SystemReportViewModelTests() => _vm = new SystemReportViewModel(_bus, _bus);

    [Fact]
    public void Gpu_row_is_hidden_until_a_reading_arrives_then_shows_the_figures()
    {
        Assert.False(_vm.HasGpu);
        _bus.Publish(new GpuChanged("NVIDIA GeForce RTX 3070", 42, 1229, 8192, true));
        Assert.True(_vm.HasGpu);
        Assert.Equal("NVIDIA GeForce RTX 3070", _vm.GpuName);
        Assert.Equal("42%", _vm.GpuUsageText);
        Assert.Equal("1.2 / 8.0 GB", _vm.GpuMemoryText);
        Assert.Equal("Stems run on the GPU", _vm.StemDeviceText);
    }

    [Fact]
    public void Cpu_and_memory_come_from_the_resources_event()
    {
        _bus.Publish(new ResourcesChanged(ResourceLevel.Ok, 34, 61));
        Assert.True(_vm.HasResources);
        Assert.Equal("34%", _vm.CpuText);
        Assert.Equal("61%", _vm.MemoryText);
    }

    [Fact]
    public void Audio_timing_is_hidden_until_the_report_opens_and_the_app_has_a_reading()
    {
        Assert.False(_vm.HasAudioTiming);
        _vm.Open();
        Assert.False(_vm.HasAudioTiming);
        Assert.Equal("", _vm.AudioTimingCallbackText);
    }

    [Fact]
    public void Opening_reads_the_audio_timing_and_a_clean_run_shows_the_tick()
    {
        _bus.Register<GetAudioTiming, AudioTimingReading>(new Answer(new AudioTimingReading(true, 123456, 20.0, 0, 1.25, 3.5, 6.0, 12.0, 0, 21.0, 24.5)));
        _vm.Open();

        Assert.True(_vm.HasAudioTiming);
        Assert.True(_vm.AudioTimingClean);
        Assert.False(_vm.AudioTimingHasMisses);
        Assert.Equal("None of 123,456 callbacks went over the 20 ms deadline", _vm.AudioTimingMissText);
        Assert.Equal("Callback time  p50 1.25 · p99 3.50 · p99.9 6.00 · max 12.00 ms", _vm.AudioTimingCallbackText);
        Assert.Equal("Wake-up gap  p99 21.0 · max 24.5 ms · 0 late", _vm.AudioTimingGapText);
    }

    [Fact]
    public void A_callback_over_the_deadline_shows_the_warning_and_the_count()
    {
        _bus.Register<GetAudioTiming, AudioTimingReading>(new Answer(new AudioTimingReading(true, 1000, 20.0, 3, 1.0, 2.0, 25.0, 31.0, 0, 20.0, 20.5)));
        _vm.Open();

        Assert.True(_vm.AudioTimingHasMisses);
        Assert.False(_vm.AudioTimingClean);
        Assert.Equal("3 of 1,000 callbacks went over the 20 ms deadline", _vm.AudioTimingMissText);
    }

    [Fact]
    public void A_late_wake_up_alone_shows_the_warning()
    {
        _bus.Register<GetAudioTiming, AudioTimingReading>(new Answer(new AudioTimingReading(true, 1000, 20.0, 0, 1.0, 2.0, 3.0, 4.0, 2, 20.0, 80.0)));
        _vm.Open();

        Assert.True(_vm.AudioTimingHasMisses);
    }

    private sealed class Answer(AudioTimingReading reading) : IQueryHandler<GetAudioTiming, AudioTimingReading>
    {
        private readonly AudioTimingReading _reading = reading;

        public AudioTimingReading Handle(in GetAudioTiming query) => _reading;
    }

    private static ToolStatus Tool(string name, bool required, bool present) =>
        new(name, "cap-" + name, required, present ? "/bin/" + name : null, null);

    private static SystemCheckReported Check(SystemHealth health, params ToolStatus[] tools) => new(tools, health);

    private ToolStatus BeatModel(bool present) =>
        new("beat-model", ToolCapabilities.Beats, true, present ? "/models/beat-this-final0.sbm" : null, "just beat-model");

    private ToolStatus StemTool(bool present) =>
        new(ExternalToolNames.StemWorker, ToolCapabilities.Stems, false, present ? "/bin/sholto-stems" : null, "./sholto-setup");

    private ToolStatus Ffmpeg(bool present) =>
        new(ExternalToolNames.Ffmpeg, ToolCapabilities.Transcode, false, present ? "/bin/ffmpeg" : null, "./sholto-setup");

    [Fact]
    public void Starts_closed_and_empty_with_the_healthy_headline()
    {
        Assert.False(_vm.IsOpen);
        Assert.Empty(_vm.Capabilities);
        Assert.Equal("Everything Sholto needs is installed.", _vm.Headline);
    }

    [Fact]
    public void Open_and_close_raise_IsOpen()
    {
        var changes = new List<string?>();
        _vm.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        _vm.Open();
        Assert.True(_vm.IsOpen);
        _vm.Close();
        Assert.False(_vm.IsOpen);
        Assert.Equal([nameof(ISystemReportViewModel.IsOpen), nameof(ISystemReportViewModel.IsOpen)], changes);
    }

    [Fact]
    public void Report_groups_tools_into_one_card_per_capability_and_notifies()
    {
        var changes = new List<string?>();
        _vm.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        _vm.Report(Check(SystemHealth.Degraded, BeatModel(true), StemTool(false), Ffmpeg(true)));

        Assert.Equal(3, _vm.Capabilities.Count);
        Assert.Equal(SystemReportCapabilityState.Ready, _vm.Capabilities[0].State);
        Assert.Equal(SystemReportCapabilityState.Missing, _vm.Capabilities[1].State);
        Assert.Equal(SystemReportCapabilityState.Ready, _vm.Capabilities[2].State);
        foreach (var name in new[]
                 {
                     nameof(ISystemReportViewModel.Capabilities), nameof(ISystemReportViewModel.Headline),
                     nameof(ISystemReportViewModel.VerdictTitle), nameof(ISystemReportViewModel.ReadyCount),
                     nameof(ISystemReportViewModel.IsHealthy), nameof(ISystemReportViewModel.NeedsAttention),
                     nameof(IModalContent.KeyHint), nameof(ISystemReportViewModel.ReadyNumber),
                     nameof(ISystemReportViewModel.MissingNumber), nameof(ISystemReportViewModel.HasMissing),
                     nameof(ISystemReportViewModel.RestartNote),
                 })
            Assert.Contains(name, changes);
    }

    [Fact]
    public void The_beat_model_missing_is_missing_with_the_cost_and_its_install_command()
    {
        _vm.Report(Check(SystemHealth.Offline, BeatModel(false)));

        var beats = _vm.Capabilities.Single();
        Assert.Equal(SystemReportCapabilityState.Missing, beats.State);
        Assert.Equal("Not available", beats.StatusText);
        Assert.Equal("No BPM, beatgrid, waveform or key for any track.", beats.Detail);
        Assert.Equal("beat-model · not found", beats.ToolLine);
        Assert.Equal("To fix:", beats.FixLabel);
        Assert.Equal("just beat-model", beats.FixCommand);
    }

    [Fact]
    public void Stem_worker_missing_points_at_sholto_setup_and_says_what_is_lost()
    {
        _vm.Report(Check(SystemHealth.Degraded, StemTool(false), Ffmpeg(false)));

        var stems = _vm.Capabilities[0];
        Assert.Equal(SystemReportCapabilityState.Missing, stems.State);
        Assert.Equal("Stem separation", stems.Name);
        Assert.Equal("No stem separation — no stem EQ, stem mutes or vocal regions.", stems.Detail);
        Assert.Equal("./sholto-setup", stems.FixCommand);
        Assert.Equal("To fix: run this in the Sholto folder.", stems.FixLabel);
        Assert.Equal("No M4A/AAC playback (MP3, FLAC and WAV still work).", _vm.Capabilities[1].Detail);
        Assert.Equal("./sholto-setup", _vm.Capabilities[1].FixCommand);
        Assert.Equal("To fix: run this in the Sholto folder.", _vm.Capabilities[1].FixLabel);
    }

    [Fact]
    public void A_missing_tool_with_no_install_command_has_no_fix_box()
    {
        _vm.Report(Check(SystemHealth.Degraded,
            new ToolStatus(ExternalToolNames.StemWorker, ToolCapabilities.Stems, false, null, null)));

        var stems = _vm.Capabilities.Single();
        Assert.Equal(SystemReportCapabilityState.Missing, stems.State);
        Assert.Equal("", stems.FixCommand);
        Assert.Equal("", stems.FixLabel);
        Assert.False(stems.HasFix);
    }

    [Fact]
    public void A_ready_card_names_what_it_gives_shows_its_path_and_has_no_fix()
    {
        _vm.Report(Check(SystemHealth.Healthy, BeatModel(true), StemTool(true), Ffmpeg(true)));

        var beats = _vm.Capabilities[0];
        Assert.Equal("Beats, BPM & key", beats.Name);
        Assert.Equal("Beatgrid, BPM, waveform and key for every track.", beats.Detail);
        Assert.Equal("beat-model · /models/beat-this-final0.sbm", beats.ToolLine);
        Assert.Equal("", beats.FixCommand);
        Assert.Equal("", beats.FixLabel);
        Assert.False(beats.HasFix);
        Assert.False(beats.IsFallback);
        Assert.Equal("M4A / AAC playback", _vm.Capabilities[2].Name);
    }

    [Fact]
    public void An_unknown_capability_shows_its_raw_name()
    {
        _vm.Report(Check(SystemHealth.Healthy, Tool("x", false, true)));

        Assert.Equal("cap-x", _vm.Capabilities.Single().Name);
        Assert.Equal("Available.", _vm.Capabilities.Single().Detail);
    }

    [Fact]
    public void Verdict_headline_and_ready_count_follow_the_health()
    {
        _vm.Report(Check(SystemHealth.Offline, BeatModel(false), StemTool(true), Ffmpeg(true)));
        Assert.Equal("Beat detection is off", _vm.VerdictTitle);
        Assert.Equal("Beat detection is unavailable, so tracks get no BPM, beatgrid, waveform or key.", _vm.Headline);
        Assert.Equal("2 of 3 ready", _vm.ReadyCount);
        Assert.True(_vm.NeedsAttention);
        Assert.False(_vm.IsHealthy);

        _vm.Report(Check(SystemHealth.Degraded, BeatModel(false), StemTool(false), Ffmpeg(true)));
        Assert.Equal("Running with gaps", _vm.VerdictTitle);
        Assert.Equal("Sholto is running, but some optional analysis features are unavailable.", _vm.Headline);
        Assert.Equal("1 of 3 ready", _vm.ReadyCount);   // only ffmpeg is present here
        Assert.True(_vm.NeedsAttention);

        _vm.Report(Check(SystemHealth.Healthy, BeatModel(true), StemTool(true), Ffmpeg(true)));
        Assert.Equal("All set", _vm.VerdictTitle);
        Assert.Equal("Everything Sholto needs is installed.", _vm.Headline);
        Assert.Equal("3 of 3 ready", _vm.ReadyCount);
        Assert.True(_vm.IsHealthy);
        Assert.False(_vm.NeedsAttention);
    }

    [Fact]
    public void Describes_itself_as_an_accent_toned_close_only_modal_whose_title_is_the_banner()
    {
        Assert.Equal("SYSTEM REPORT", _vm.Eyebrow);
        Assert.Equal(ModalTone.Accent, _vm.Tone);
        Assert.Equal("", _vm.Title);
        Assert.Null(_vm.Subtitle);
        Assert.Equal(ModalWidth.Regular, _vm.Width);
        Assert.Equal(new ModalButtons("Close", null, null), _vm.Buttons);
        Assert.Equal(ModalScrimClick.Dismisses, _vm.ScrimClick);
        Assert.False(_vm.CapturesText);
        Assert.False(_vm.CanGoBack);
        Assert.False(_vm.CanConfirm);
    }

    [Fact]
    public void The_hint_asks_for_a_restart_only_when_something_needs_attention()
    {
        _vm.Report(Check(SystemHealth.Degraded, StemTool(false)));
        Assert.Equal("Install, then restart Sholto. Tools are checked once at startup.", _vm.RestartNote);
        Assert.Equal("", _vm.KeyHint);

        _vm.Report(Check(SystemHealth.Healthy, StemTool(true)));
        Assert.Equal("Tools are checked once at startup.", _vm.RestartNote);
        Assert.Equal("", _vm.KeyHint);
    }

    [Fact]
    public void Dismiss_closes_and_no_key_is_its_own()
    {
        _vm.Open();
        _vm.Confirm();
        _vm.Back();
        Assert.True(_vm.IsOpen);
        Assert.False(_vm.HandleKey(Key.Escape, KeyModifiers.None));
        Assert.False(_vm.HandleKey(Key.Enter, KeyModifiers.None));
        _vm.Dismiss();
        Assert.False(_vm.IsOpen);
    }
}
