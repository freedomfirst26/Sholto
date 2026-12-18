using Sholto.App.ExternalTools;

namespace Sholto.App.ExternalTools.Tests;

public sealed class LinuxRealtimeAudioProbeTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("rtprobe").FullName;

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void Reports_realtime_when_a_data_loop_thread_is_round_robin() =>
        Assert.Equal(RealtimeAudioState.Realtime, Probe(policy: 2).Probe().State);

    [Fact]
    public void Reports_the_limits_group_fix_when_threads_are_normal_and_user_is_not_listed() =>
        Assert.Equal("sudo usermod -aG pipewire $USER", Probe(policy: 0, members: "").Probe().FixCommand);

    [Fact]
    public void Needs_only_a_login_when_the_user_is_already_in_the_group() =>
        Assert.Null(Probe(policy: 0, members: "tester").Probe().FixCommand);

    [Fact]
    public void Reports_nothing_without_pipewire()
    {
        Directory.CreateDirectory(Path.Combine(_root, "proc"));
        var probe = new LinuxRealtimeAudioProbe(Path.Combine(_root, "proc"), _root, _root, "tester");
        Assert.Equal(RealtimeAudioState.NotApplicable, probe.Probe().State);
    }

    private LinuxRealtimeAudioProbe Probe(int policy, string members = "")
    {
        var proc = Path.Combine(_root, "proc");
        var task = Path.Combine(proc, "100", "task", "101");
        Directory.CreateDirectory(task);
        File.WriteAllText(Path.Combine(proc, "100", "comm"), "pipewire\n");
        File.WriteAllText(Path.Combine(task, "comm"), "pw-data-loop\n");
        // 41st field is the policy; field 2 holds spaces and parentheses to prove the parse counts from the last ')',
        // and field 3 ("S") is written out below, so the rest runs from field 4 to field 41.
        var rest = string.Join(' ', Enumerable.Range(4, 38).Select(i => i == 41 ? policy.ToString() : "0"));
        File.WriteAllText(Path.Combine(task, "stat"), $"101 (pw (data) loop) S {rest}\n");
        var limits = Path.Combine(_root, "limits.d");
        Directory.CreateDirectory(limits);
        File.WriteAllText(Path.Combine(limits, "25-pw-rlimits.conf"), "# c\n@pipewire   - rtprio  95\n");
        var groups = Path.Combine(_root, "group");
        File.WriteAllText(groups, $"pipewire:x:121:{members}\n");
        return new LinuxRealtimeAudioProbe(proc, limits, groups, "tester");
    }
}
