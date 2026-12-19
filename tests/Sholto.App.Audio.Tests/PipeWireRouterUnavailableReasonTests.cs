using Xunit;

namespace Sholto.App.Audio.Tests;

/// <summary>When master cannot move to a separate speaker, the reason must name what is missing: pw-link on Linux,
/// PipeWire itself (Linux only) everywhere else.</summary>
public sealed class PipeWireRouterUnavailableReasonTests
{
    [Theory]
    [InlineData(true, "pw-link not available (not on PipeWire?)")]
    [InlineData(false, "a separate master speaker needs PipeWire, which is Linux only")]
    public void The_reason_names_what_is_missing(bool isLinux, string expected)
    {
        var router = new PipeWireRouter(new PipeWireOwnPorts(), 1, isLinux, new LibcProcessEnvironment(isLinux), new RecordingLogFactory());
        Assert.Equal(expected, router.UnavailableReason);
    }
}
