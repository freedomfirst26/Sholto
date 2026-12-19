namespace Sholto.App.Setup.Realtime;

/// <summary>
/// Reads group membership from files, as sholto-deps.sh did with <c>getent</c> and <c>id -nG</c>: the group and its
/// members from the group file (<c>/etc/group</c>), this session's groups from the gids on the <c>Groups:</c> line of
/// <c>/proc/self/status</c>. Reads files only; the paths are parameters so a test can point them at temp files.
/// </summary>
public sealed class LinuxGroupMembership(string groupFile, string procSelfStatus, string userName) : IGroupMembership
{
    private const string GroupsPrefix = "Groups:";

    private readonly string _groupFile = groupFile;
    private readonly string _procSelfStatus = procSelfStatus;
    private readonly string _userName = userName;

    public GroupMembershipState For(string group)
    {
        // name:password:gid:member,member
        var entry = SafeLines(_groupFile)
            .Select(l => l.Split(':'))
            .FirstOrDefault(p => p.Length >= 4 && p[0] == group);
        if (entry is null) return GroupMembershipState.NoGroup;

        if (SessionGids().Contains(entry[2].Trim())) return GroupMembershipState.InSession;
        var listed = entry[3].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(_userName, StringComparer.Ordinal);
        return listed ? GroupMembershipState.ListedNotInSession : GroupMembershipState.NotListed;
    }

    private HashSet<string> SessionGids()
    {
        var line = SafeLines(_procSelfStatus).FirstOrDefault(l => l.StartsWith(GroupsPrefix, StringComparison.Ordinal));
        if (line is null) return [];
        return [.. line[GroupsPrefix.Length..].Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries)];
    }

    private IEnumerable<string> SafeLines(string path)
    {
        try { return File.Exists(path) ? File.ReadAllLines(path) : []; }
        catch (IOException) { return []; }
        catch (UnauthorizedAccessException) { return []; }
    }
}
