using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The system report overlay (the amber status dot): one card per capability, a verdict banner on
/// how much of Sholto works. Read-only; a single Close button. Whether the dot is amber, and so whether
/// <see cref="Open"/> is called at all, is <c>MainViewModel</c>'s call.</summary>
public interface ISystemReportViewModel : IModalContent
{
    /// <summary>Hand over the boot-time tool probe's result. Re-probes nothing.</summary>
    void Report(SystemCheckReported report);

    /// <summary>Show the report.</summary>
    void Open();

    /// <summary>Hide the report.</summary>
    void Close();

    /// <summary>One card per capability, in first-seen order; empty until <see cref="Report"/> runs.</summary>
    IReadOnlyList<SystemReportCapability> Capabilities { get; }

    /// <summary>The banner's sentence: the one place the offline / degraded distinction is spelled out.</summary>
    string Headline { get; }

    /// <summary>The banner's bold verdict word(s).</summary>
    string VerdictTitle { get; }

    /// <summary>"N of M ready" over the capabilities.</summary>
    string ReadyCount { get; }

    /// <summary>Capabilities that are ready (including on a fallback), for the headline's count chip.</summary>
    int ReadyNumber { get; }

    /// <summary>Capabilities that are not available, for the headline's count chip.</summary>
    int MissingNumber { get; }

    /// <summary>True when at least one capability is not available.</summary>
    bool HasMissing { get; }

    /// <summary>The restart reminder under the headline; the shell's key hint stays empty.</summary>
    string RestartNote { get; }

    /// <summary>True when the banner is green.</summary>
    bool IsHealthy { get; }

    /// <summary>True when the banner is amber (degraded or offline).</summary>
    bool NeedsAttention { get; }

    /// <summary>A CPU and memory reading has arrived (never on a platform with no sampler).</summary>
    bool HasResources { get; }

    /// <summary>CPU use, e.g. "34%".</summary>
    string CpuText { get; }

    /// <summary>Memory in use, e.g. "61%".</summary>
    string MemoryText { get; }

    /// <summary>An NVIDIA GPU was read; false (row hidden) when there is no NVIDIA driver.</summary>
    bool HasGpu { get; }

    /// <summary>The card's name.</summary>
    string GpuName { get; }

    /// <summary>GPU busy, e.g. "42%".</summary>
    string GpuUsageText { get; }

    /// <summary>Video memory, e.g. "1.2 / 8.0 GB".</summary>
    string GpuMemoryText { get; }

    /// <summary>The audio callback's timing was read when the report opened (false with no output device open or timing off).</summary>
    bool HasAudioTiming { get; }

    /// <summary>True when a callback went over its deadline or woke late.</summary>
    bool AudioTimingHasMisses { get; }

    /// <summary>True when timing was read and nothing went over or woke late.</summary>
    bool AudioTimingClean { get; }

    /// <summary>"None of 123,456 callbacks went over the 20 ms deadline", or how many did.</summary>
    string AudioTimingMissText { get; }

    /// <summary>Callback time: p50, p99, p99.9 and max, in milliseconds.</summary>
    string AudioTimingCallbackText { get; }

    /// <summary>Gap between callback starts: p99, max and how many woke late.</summary>
    string AudioTimingGapText { get; }

    /// <summary>Whether the stem worker's device probe found CUDA: "Stems run on the GPU" or "... the CPU".</summary>
    string StemDeviceText { get; }
}
