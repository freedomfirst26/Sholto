using Sholto.App.Setup.Realtime;

namespace Sholto.App.Setup.Tests.Realtime;

/// <summary>An <see cref="IGroupMembership"/> that answers one state for every group.</summary>
public sealed class StubGroupMembership(GroupMembershipState state) : IGroupMembership
{
    private readonly GroupMembershipState _state = state;

    public GroupMembershipState For(string group) => _state;
}
