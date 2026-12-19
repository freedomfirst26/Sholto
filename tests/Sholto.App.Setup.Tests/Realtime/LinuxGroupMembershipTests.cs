using Sholto.App.Setup.Realtime;
using Sholto.App.Setup.Tests.Fakes;

namespace Sholto.App.Setup.Tests.Realtime;

public sealed class LinuxGroupMembershipTests : IDisposable
{
    private readonly TempFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void A_gid_on_the_session_groups_line_is_in_session() =>
        Assert.Equal(GroupMembershipState.InSession, Membership("pipewire:x:121:\n", "Groups:\t4 24 121 \n").For("pipewire"));

    [Fact]
    public void Listed_but_not_in_the_session_needs_a_new_log_in() =>
        Assert.Equal(GroupMembershipState.ListedNotInSession,
            Membership("pipewire:x:121:alice,sebastian\n", "Groups:\t4 24\n").For("pipewire"));

    [Fact]
    public void Not_a_member_is_not_listed() =>
        Assert.Equal(GroupMembershipState.NotListed, Membership("pipewire:x:121:alice\n", "Groups:\t4 24\n").For("pipewire"));

    [Fact]
    public void A_group_missing_from_the_group_file_is_no_group() =>
        Assert.Equal(GroupMembershipState.NoGroup, Membership("audio:x:29:sebastian\n", "Groups:\t29\n").For("pipewire"));

    private LinuxGroupMembership Membership(string groupFile, string groupsLine)
    {
        var groups = Path.Combine(_folder.Path, "group");
        var status = Path.Combine(_folder.Path, "status");
        File.WriteAllText(groups, "root:x:0:\n" + groupFile);
        File.WriteAllText(status, "Name:\tsholto-setup\nUid:\t1000\t1000\t1000\t1000\n" + groupsLine);
        return new LinuxGroupMembership(groups, status, "sebastian");
    }
}
