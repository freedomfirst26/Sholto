using System.ComponentModel;
using System.Globalization;
using Avalonia.Input;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.ViewModels;

/// <inheritdoc />
public sealed class SystemReportViewModel : ISystemReportViewModel, IEventHandler<ResourcesChanged>, IEventHandler<GpuChanged>
{
    private ResourcesChanged? _resources;
    private GpuChanged? _gpu;
    private SystemCheckReported? _report;
    private IReadOnlyList<SystemReportCapability> _capabilities = [];
    private readonly IQueryAsker _asker;
    private AudioTimingReading _audio;
    private bool _isOpen;

    public SystemReportViewModel(IEventSubscriber subscriber, IQueryAsker asker)
    {
        _asker = asker;
        subscriber.Subscribe<ResourcesChanged>(this);
        subscriber.Subscribe<GpuChanged>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool HasResources => _resources is not null;

    public string CpuText => _resources is { } r ? $"{r.CpuPercent}%" : "";

    public string MemoryText => _resources is { } r ? $"{r.MemoryUsedPercent}%" : "";

    public bool HasGpu => _gpu is not null;

    public string GpuName => _gpu?.Name ?? "";

    public string GpuUsageText => _gpu is { } g ? $"{g.UtilizationPercent}%" : "";

    public string GpuMemoryText => _gpu is { } g
        ? $"{(g.VramUsedMb / 1024.0).ToString("0.0", CultureInfo.InvariantCulture)} / {(g.VramTotalMb / 1024.0).ToString("0.0", CultureInfo.InvariantCulture)} GB"
        : "";

    public string StemDeviceText => _gpu is { StemsOnGpu: true } ? "Stems run on the GPU" : "Stems run on the CPU";

    void IEventHandler<ResourcesChanged>.Handle(in ResourcesChanged e)
    {
        _resources = e;
        Notify(nameof(HasResources));
        Notify(nameof(CpuText));
        Notify(nameof(MemoryText));
    }

    void IEventHandler<GpuChanged>.Handle(in GpuChanged e)
    {
        _gpu = e;
        Notify(nameof(HasGpu));
        Notify(nameof(GpuName));
        Notify(nameof(GpuUsageText));
        Notify(nameof(GpuMemoryText));
        Notify(nameof(StemDeviceText));
    }

    public bool IsOpen
    {
        get => _isOpen;
        private set
        {
            if (_isOpen == value) return;
            _isOpen = value;
            Notify(nameof(IsOpen));
        }
    }

    public void Open()
    {
        ReadAudioTiming();
        IsOpen = true;
    }

    /// <summary>Asks the App for the audio callback's timing so far; close and reopen the report to refresh it.</summary>
    private void ReadAudioTiming()
    {
        var reading = _asker.Ask<GetAudioTiming, AudioTimingReading>(new GetAudioTiming());
        if (reading == _audio) return;
        _audio = reading;
        Notify(nameof(HasAudioTiming));
        Notify(nameof(AudioTimingHasMisses));
        Notify(nameof(AudioTimingClean));
        Notify(nameof(AudioTimingMissText));
        Notify(nameof(AudioTimingCallbackText));
        Notify(nameof(AudioTimingGapText));
    }

    public bool HasAudioTiming => _audio.Available;

    public bool AudioTimingHasMisses => _audio.Available && (_audio.OverDeadline > 0 || _audio.LateWakeups > 0);

    public bool AudioTimingClean => _audio.Available && !AudioTimingHasMisses;

    public string AudioTimingMissText => !_audio.Available ? "" : _audio.OverDeadline == 0
        ? string.Create(CultureInfo.InvariantCulture, $"None of {_audio.Callbacks:N0} callbacks went over the {_audio.DeadlineMs:0.#} ms deadline")
        : string.Create(CultureInfo.InvariantCulture, $"{_audio.OverDeadline:N0} of {_audio.Callbacks:N0} callbacks went over the {_audio.DeadlineMs:0.#} ms deadline");

    public string AudioTimingCallbackText => !_audio.Available ? "" : string.Create(CultureInfo.InvariantCulture,
        $"Callback time  p50 {_audio.P50Ms:0.00} · p99 {_audio.P99Ms:0.00} · p99.9 {_audio.P999Ms:0.00} · max {_audio.MaxMs:0.00} ms");

    public string AudioTimingGapText => !_audio.Available ? "" : string.Create(CultureInfo.InvariantCulture,
        $"Wake-up gap  p99 {_audio.GapP99Ms:0.0} · max {_audio.GapMaxMs:0.0} ms · {_audio.LateWakeups:N0} late");

    public void Close() => IsOpen = false;

    public void Report(SystemCheckReported report)
    {
        _report = report;
        _capabilities = [.. report.Tools.GroupBy(t => t.Capability).Select(g => new SystemReportCapability([.. g]))];
        Notify(nameof(Capabilities));
        Notify(nameof(Headline));
        Notify(nameof(VerdictTitle));
        Notify(nameof(ReadyCount));
        Notify(nameof(IsHealthy));
        Notify(nameof(NeedsAttention));
        Notify(nameof(ReadyNumber));
        Notify(nameof(MissingNumber));
        Notify(nameof(HasMissing));
        Notify(nameof(RestartNote));
        Notify(nameof(KeyHint));
    }

    public IReadOnlyList<SystemReportCapability> Capabilities => _capabilities;

    public string VerdictTitle => _report?.Health switch
    {
        SystemHealth.Offline => "Beat detection is off",
        SystemHealth.Degraded => "Running with gaps",
        _ => "All set",
    };

    public string ReadyCount => $"{_capabilities.Count(c => c.IsReady)} of {_capabilities.Count} ready";

    public int ReadyNumber => _capabilities.Count(c => c.IsReady);

    public int MissingNumber => _capabilities.Count(c => c.IsMissing);

    public bool HasMissing => MissingNumber > 0;

    public bool IsHealthy => !NeedsAttention;

    public bool NeedsAttention => _report?.Health is SystemHealth.Degraded or SystemHealth.Offline;

    public string Headline => _report?.Health switch
    {
        SystemHealth.Offline =>
            "Beat detection is unavailable, so tracks get no BPM, beatgrid, waveform or key.",
        SystemHealth.Degraded =>
            "Sholto is running, but some optional analysis features are unavailable.",
        _ => "Everything Sholto needs is installed.",
    };

    public string Eyebrow => "SYSTEM REPORT";

    public ModalTone Tone => ModalTone.Accent;

    public string Title => "";

    public string? Subtitle => null;

    public string RestartNote => NeedsAttention
        ? "Install, then restart Sholto. Tools are checked once at startup."
        : "Tools are checked once at startup.";

    public string KeyHint => "";

    public ModalWidth Width => ModalWidth.Regular;

    public ModalButtons Buttons { get; } = new("Close", null, null);

    public ModalScrimClick ScrimClick => ModalScrimClick.Dismisses;

    public bool CapturesText => false;

    public bool CanGoBack => false;

    public bool CanConfirm => false;

    public void Dismiss() => Close();

    public void Back() { }

    public void Confirm() { }

    /// <summary>The report has no keys of its own; Esc is the router's.</summary>
    public bool HandleKey(Key key, KeyModifiers modifiers) => false;

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
