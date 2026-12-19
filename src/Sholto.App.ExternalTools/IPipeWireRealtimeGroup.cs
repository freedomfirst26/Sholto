namespace Sholto.App.ExternalTools;

/// <summary>The group the distro's PipeWire limits file grants real-time priority to, and the command that joins it.
/// Read by the app's real-time probe and by sholto-setup's offer, so both name the same group.</summary>
public interface IPipeWireRealtimeGroup
{
    /// <summary>The group a <c>*pw*rlimits*</c> limits file grants <c>rtprio</c> to (a line such as
    /// <c>@pipewire - rtprio 95</c>), or null when there is no such file or line (rtkit does the job).</summary>
    string? Find();

    /// <summary>The command a user runs to join <paramref name="group"/>.</summary>
    string FixCommand(string group);
}
