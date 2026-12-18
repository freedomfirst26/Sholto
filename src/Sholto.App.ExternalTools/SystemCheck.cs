using Sholto.Data;

namespace Sholto.App.ExternalTools;

/// <summary>
/// Named, reportable form of the boot-time tool probe <see cref="ToolSet"/> already
/// runs once in its constructor. Built purely from <see cref="ToolSet"/>'s resolved
/// paths (see <see cref="ToolSet.Check"/>) — this type does no resolution of its own.
///
/// Severity is judged per capability, not per tool: a capability is covered when any
/// tool backing it is present. Beat detection is built in; its model file is added to the check as a
/// "beat-model" entry by the composition root.
/// </summary>
public sealed record SystemCheck(IReadOnlyList<ToolPresence> Tools, RealtimeAudioReport? Realtime = null)
{
    /// <summary>Name the real-time audio entry carries in the report.</summary>
    public const string RealtimeToolName = "pipewire";

    private bool RealtimeWarns => Realtime?.State == RealtimeAudioState.NotRealtime;

    /// <summary>True when a required tool is missing and no present tool backs its capability.</summary>
    public bool AnyRequiredMissing => Tools.Any(t => t.Required && !IsCovered(t.Capability));

    /// <summary>Severity of this check — required-missing outranks optional-missing.
    /// Read by the UI's status dot and its system report; derived here rather than in
    /// a view model so both the console line and the dot agree by construction.</summary>
    public SystemStatus Status =>
        AnyRequiredMissing ? SystemStatus.Offline
        : Tools.Any(t => !IsCovered(t.Capability)) || RealtimeWarns ? SystemStatus.Degraded
        : SystemStatus.Healthy;

    /// <summary>One line per tool, e.g. "beats/beat-model OK (/path);
    /// stems/stem worker MISSING; transcode/ffmpeg OK (/path)".</summary>
    public string Summary => string.Join("; ", Tools.Select(t =>
        t.IsPresent
            ? $"{t.Capability}/{t.ToolName} OK ({t.BinaryPath})"
            : $"{t.Capability}/{t.ToolName} MISSING"));

    /// <summary>This check as the event the interfaces are told: every tool, its install command where one is
    /// known (the beat model's download command), and <see cref="Status"/> as a <see cref="SystemHealth"/>.</summary>
    public SystemCheckReported ToReported() =>
        new(Tools.Select(t => new ToolStatus(
                t.ToolName, t.Capability, t.Required, t.BinaryPath, t.InstallCommand))
                .Concat(RealtimeStatuses()).ToList(),
            Status switch
            {
                SystemStatus.Offline => SystemHealth.Offline,
                SystemStatus.Degraded => SystemHealth.Degraded,
                _ => SystemHealth.Healthy,
            });

    /// <summary>The real-time audio line, or nothing when there is no PipeWire to judge. Present = its data-loop
    /// threads are real-time; missing carries the exact fix command, when one applies.</summary>
    private IEnumerable<ToolStatus> RealtimeStatuses() => Realtime switch
    {
        { State: RealtimeAudioState.Realtime } =>
            [new ToolStatus(RealtimeToolName, ToolCapabilities.RealtimeAudio, false, "real-time (SCHED_FIFO/RR)", null)],
        { State: RealtimeAudioState.NotRealtime } r =>
            [new ToolStatus(RealtimeToolName, ToolCapabilities.RealtimeAudio, false, null, r.FixCommand)],
        _ => [],
    };

    private bool IsCovered(string capability) => Tools.Any(t => t.Capability == capability && t.IsPresent);

}
