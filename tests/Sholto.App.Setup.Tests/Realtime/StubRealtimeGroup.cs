using Sholto.App.ExternalTools;

namespace Sholto.App.Setup.Tests.Realtime;

/// <summary>An <see cref="IPipeWireRealtimeGroup"/> that finds the group it was given (or none).</summary>
public sealed class StubRealtimeGroup(string? group) : IPipeWireRealtimeGroup
{
    private readonly string? _group = group;

    public string? Find() => _group;

    public string FixCommand(string group) => $"sudo usermod -aG {group} $USER";
}
