using Sholto.App.ExternalTools;
using Sholto.App.Setup.Output;
using Sholto.App.Setup.Processes;

namespace Sholto.App.Setup.Realtime;

/// <summary>
/// Offers to add the user to the group PipeWire's limits file grants real-time priority to, so music does not drop
/// out when the computer is busy. The words are sholto-deps.sh's (deps_offer_realtime, deps_check_realtime). Never
/// fatal. Without a person to answer (<c>--yes</c>, CI, no terminal) it prints the command and runs nothing.
/// </summary>
public sealed class LinuxRealtimeGroupOffer(
    IPipeWireRealtimeGroup group,
    IGroupMembership membership,
    IProcessRunner runner,
    ISetupConsole console,
    string userName) : IRealtimeGroupOffer
{
    private const string Sudo = "sudo";
    private const string Usermod = "usermod";

    private readonly IPipeWireRealtimeGroup _group = group;
    private readonly IGroupMembership _membership = membership;
    private readonly IProcessRunner _runner = runner;
    private readonly ISetupConsole _console = console;
    private readonly string _userName = userName;

    public void Offer()
    {
        var group = _group.Find();
        if (group is null) return;
        switch (_membership.For(group))
        {
            case GroupMembershipState.InSession:
                _console.Ok($"Real-time audio ready (in the '{group}' group)");
                return;
            case GroupMembershipState.ListedNotInSession:
                _console.Info($"You are in the '{group}' group already — log out and back in for real-time audio");
                return;
            case GroupMembershipState.NoGroup:
                return;
        }

        var command = _group.FixCommand(group);
        _console.Info($"Music can drop out when the computer is busy unless you are in the '{group}' group (it lets PipeWire run real-time).");
        if (!_console.CanAsk)
        {
            _console.Info($"Not changing groups automatically. To fix it, run: {command}");
            return;
        }

        if (!_console.Confirm($"Add yourself to the '{group}' group now ({command})?"))
        {
            _console.Info($"Skipped. To do it later, run: {command}");
            return;
        }

        if (_runner.RunInteractive(Sudo, [Usermod, "-aG", group, _userName]) == 0)
            _console.Ok($"Added to '{group}' — log out and back in for real-time audio to start");
        else
            _console.Warn($"Could not add you to '{group}'. Run: {command}");
    }

    public void Report()
    {
        var group = _group.Find();
        var state = group is null ? GroupMembershipState.NoGroup : _membership.For(group);
        switch (state)
        {
            case GroupMembershipState.InSession:
                _console.Ok($"Real-time audio: you are in the '{group}' group, so PipeWire can run real-time");
                break;
            case GroupMembershipState.NotListed:
                _console.Warn($"Real-time audio: you are not in the '{group}' group, so sound can drop out when the computer is busy — fix: {_group.FixCommand(group!)}, then log out and back in");
                break;
            case GroupMembershipState.ListedNotInSession:
                _console.Warn($"Real-time audio: you were added to the '{group}' group but this session predates it — log out and back in");
                break;
            default:
                _console.Info("Real-time audio: no PipeWire real-time group on this system (rtkit is used)");
                break;
        }
    }
}
