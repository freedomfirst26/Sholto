using Sholto.App.ExternalTools;

namespace Sholto.App.ExternalTools.Tests;

public sealed class PipeWireRealtimeGroupTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("pwgroup").FullName;

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void Finds_the_group_a_limits_line_grants_rtprio_to() =>
        Assert.Equal("pipewire", WithLimits("@pipewire - rtprio 95\n").Find());

    [Fact]
    public void A_commented_line_grants_nothing() =>
        Assert.Null(WithLimits("# @pipewire - rtprio 95\n#@audio - rtprio 95\n").Find());

    [Fact]
    public void No_limits_folder_means_no_group() =>
        Assert.Null(new PipeWireRealtimeGroup(Path.Combine(_root, "missing")).Find());

    [Fact]
    public void The_fix_command_joins_the_group() =>
        Assert.Equal("sudo usermod -aG audio $USER", new PipeWireRealtimeGroup(_root).FixCommand("audio"));

    private PipeWireRealtimeGroup WithLimits(string text)
    {
        File.WriteAllText(Path.Combine(_root, "25-pw-rlimits.conf"), text);
        return new PipeWireRealtimeGroup(_root);
    }
}
