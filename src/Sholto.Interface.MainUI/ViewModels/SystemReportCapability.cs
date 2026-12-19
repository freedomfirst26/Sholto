using System.Diagnostics.CodeAnalysis;
using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>
/// One card of the system report overlay: a capability (beats, stems, transcode), whether the boot-time probe
/// found a tool that backs it, and — when it did not — what is lost and how to get it back.
///
/// Built from the <see cref="ToolStatus"/>es that share the capability, in report order; the first is the
/// preferred tool, any later one a fallback. It re-probes nothing. The DJ label, the "what it gives" line and the
/// cost text are looked up by capability in the constructor, which is the ONLY place in the UI that knows those
/// strings. The install line is the preferred status's own <see cref="ToolStatus.InstallCommand"/>, which the App
/// fills in (the installer, <c>sholto-setup</c>, for the stem worker and ffmpeg); the UI writes no command of its
/// own, so it cannot drift from the App's. A tool with no command gets no fix box.
/// </summary>
public sealed class SystemReportCapability
{
    public required string Name { get; init; }
    public required SystemReportCapabilityState State { get; init; }
    public required string StatusText { get; init; }
    public required string Detail { get; init; }
    public required string ToolLine { get; init; }

    /// <summary>The sentence above the code box; empty when nothing needs fixing.</summary>
    public required string FixLabel { get; init; }

    /// <summary>Pasteable text for the code box; empty when nothing needs fixing.</summary>
    public required string FixCommand { get; init; }

    public bool IsReady => State != SystemReportCapabilityState.Missing;
    public bool IsMissing => State == SystemReportCapabilityState.Missing;
    public bool IsPlainReady => State == SystemReportCapabilityState.Ready;
    public bool IsFallback => State == SystemReportCapabilityState.ReadyWithFallback;
    public bool HasFix => FixCommand.Length > 0;

    [SetsRequiredMembers]
    public SystemReportCapability(IReadOnlyList<ToolStatus> tools)
    {
        var preferred = tools[0];
        var present = tools.FirstOrDefault(t => t.IsPresent);
        var capability = preferred.Capability;
        var fix = preferred.InstallCommand ?? "";

        Name = NameOf(capability);
        if (present is null)
        {
            State = SystemReportCapabilityState.Missing;
            StatusText = "Not available";
            Detail = CostOf(capability);
            var realtime = capability == ToolCapabilities.RealtimeAudio;
            ToolLine = realtime ? $"{preferred.ToolName} · audio threads are not real-time" : $"{preferred.ToolName} · not found";
            if (realtime)
            {
                // No command means the user is already in the group: only a fresh log-in is missing.
                FixLabel = preferred.InstallCommand is null
                    ? "To fix: log out and back in, then restart Sholto."
                    : "To fix: run this, then log out and back in and restart Sholto.";
                FixCommand = preferred.InstallCommand ?? "";
            }
            else
            {
                FixLabel = fix.Length == 0 ? ""
                    : RunsFromTheSholtoFolder(capability) ? "To fix: run this in the Sholto folder." : "To fix:";
                FixCommand = fix;
            }
        }
        else if (ReferenceEquals(present, preferred))
        {
            State = SystemReportCapabilityState.Ready;
            StatusText = "Ready";
            Detail = GivesOf(capability);
            ToolLine = $"{preferred.ToolName} · {preferred.BinaryPath}";
            FixLabel = "";
            FixCommand = "";
        }
        else
        {
            State = SystemReportCapabilityState.ReadyWithFallback;
            StatusText = "Fallback";
            Detail = $"Working, using the {present.ToolName} fallback. {preferred.ToolName} is not installed.";
            ToolLine = $"{present.ToolName} · {present.BinaryPath}";
            FixLabel = fix.Length == 0 ? "" : $"Optional: install {preferred.ToolName} for more accurate beats.";
            FixCommand = fix;
        }
    }

    /// <summary>Stems and transcode are fixed by the installer, which runs from the Sholto folder.</summary>
    private bool RunsFromTheSholtoFolder(string capability) =>
        capability is ToolCapabilities.Stems or ToolCapabilities.Transcode;

    private string NameOf(string capability) => capability switch
    {
        ToolCapabilities.Beats => "Beats, BPM & key",
        ToolCapabilities.Stems => "Stem separation",
        ToolCapabilities.Transcode => "M4A / AAC playback",
        ToolCapabilities.RealtimeAudio => "Real-time audio",
        _ => capability,
    };

    private string GivesOf(string capability) => capability switch
    {
        ToolCapabilities.Beats => "Beatgrid, BPM, waveform and key for every track.",
        ToolCapabilities.Stems => "Stem EQ, stem mutes and vocal regions.",
        ToolCapabilities.Transcode => "M4A and AAC files play. MP3, FLAC and WAV never need it.",
        ToolCapabilities.RealtimeAudio => "PipeWire's audio threads run real-time, so the music holds up while the computer is busy.",
        _ => "Available.",
    };

    private string CostOf(string capability) => capability switch
    {
        // Same wording as the boot-time console warning in SholtoStackFactory.Build.
        ToolCapabilities.Beats =>
            "No BPM, beatgrid, waveform or key for any track.",
        ToolCapabilities.Stems =>
            "No stem separation — no stem EQ, stem mutes or vocal regions.",
        ToolCapabilities.Transcode =>
            "No M4A/AAC playback (MP3, FLAC and WAV still work).",
        ToolCapabilities.RealtimeAudio =>
            "PipeWire's audio threads are not real-time, so sound can crackle or drop out when the computer is busy.",
        _ => "Unavailable.",
    };
}
