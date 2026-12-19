using Sholto.App.Setup.Realtime;
using Sholto.App.Setup.Tests.Fakes;

namespace Sholto.App.Setup.Tests.Realtime;

public sealed class LinuxRealtimeGroupOfferTests
{
    private const string Drops =
        "info: Music can drop out when the computer is busy unless you are in the 'pipewire' group (it lets PipeWire run real-time).";

    private readonly RecordingProcessRunner _runner = new();
    private readonly RecordingConsole _console = new();

    [Fact]
    public void In_the_group_it_says_real_time_is_ready()
    {
        Offer(GroupMembershipState.InSession).Offer();

        Assert.Equal(["ok: Real-time audio ready (in the 'pipewire' group)"], _console.Lines);
        Assert.Empty(_runner.Calls);
    }

    [Fact]
    public void Listed_but_not_in_session_it_asks_for_a_new_log_in()
    {
        Offer(GroupMembershipState.ListedNotInSession).Offer();

        Assert.Equal(["info: You are in the 'pipewire' group already — log out and back in for real-time audio"], _console.Lines);
        Assert.Empty(_runner.Calls);
    }

    [Fact]
    public void A_group_the_system_lacks_says_nothing()
    {
        Offer(GroupMembershipState.NoGroup).Offer();

        Assert.Empty(_console.Lines);
        Assert.Empty(_runner.Calls);
    }

    [Fact]
    public void No_limits_file_says_nothing()
    {
        new LinuxRealtimeGroupOffer(new StubRealtimeGroup(null), new StubGroupMembership(GroupMembershipState.NotListed),
            _runner, _console, "sebastian").Offer();

        Assert.Empty(_console.Lines);
        Assert.Empty(_runner.Calls);
    }

    [Fact]
    public void Without_a_terminal_it_prints_the_command_and_runs_nothing()
    {
        _console.CanAsk = false;

        Offer(GroupMembershipState.NotListed).Offer();

        Assert.Equal(
            [Drops, "info: Not changing groups automatically. To fix it, run: sudo usermod -aG pipewire $USER"],
            _console.Lines);
        Assert.Empty(_runner.Calls);
    }

    [Fact]
    public void A_yes_runs_usermod_for_this_user()
    {
        _console.CanAsk = true;
        _console.Answer = true;

        Offer(GroupMembershipState.NotListed).Offer();

        Assert.Equal(["sudo usermod -aG pipewire sebastian"], _runner.Calls);
        Assert.Equal(
            [
                Drops,
                "ask: Add yourself to the 'pipewire' group now (sudo usermod -aG pipewire $USER)?",
                "ok: Added to 'pipewire' — log out and back in for real-time audio to start",
            ],
            _console.Lines);
    }

    [Fact]
    public void A_failed_usermod_prints_the_command()
    {
        _console.CanAsk = true;
        _console.Answer = true;
        _runner.Script("sudo", 1);

        Offer(GroupMembershipState.NotListed).Offer();

        Assert.Equal("warn: Could not add you to 'pipewire'. Run: sudo usermod -aG pipewire $USER", _console.Lines[^1]);
    }

    [Fact]
    public void A_no_prints_how_to_do_it_later()
    {
        _console.CanAsk = true;
        _console.Answer = false;

        Offer(GroupMembershipState.NotListed).Offer();

        Assert.Empty(_runner.Calls);
        Assert.Equal("info: Skipped. To do it later, run: sudo usermod -aG pipewire $USER", _console.Lines[^1]);
    }

    [Theory]
    [InlineData(GroupMembershipState.InSession,
        "ok: Real-time audio: you are in the 'pipewire' group, so PipeWire can run real-time")]
    [InlineData(GroupMembershipState.NotListed,
        "warn: Real-time audio: you are not in the 'pipewire' group, so sound can drop out when the computer is busy — fix: sudo usermod -aG pipewire $USER, then log out and back in")]
    [InlineData(GroupMembershipState.ListedNotInSession,
        "warn: Real-time audio: you were added to the 'pipewire' group but this session predates it — log out and back in")]
    [InlineData(GroupMembershipState.NoGroup,
        "info: Real-time audio: no PipeWire real-time group on this system (rtkit is used)")]
    public void Report_prints_the_verify_line_for_each_state(GroupMembershipState state, string line)
    {
        Offer(state).Report();

        Assert.Equal([line], _console.Lines);
        Assert.Empty(_runner.Calls);
    }

    private LinuxRealtimeGroupOffer Offer(GroupMembershipState state) =>
        new(new StubRealtimeGroup("pipewire"), new StubGroupMembership(state), _runner, _console, "sebastian");
}
