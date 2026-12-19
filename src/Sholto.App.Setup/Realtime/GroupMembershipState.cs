namespace Sholto.App.Setup.Realtime;

/// <summary>Where the user stands with a group.</summary>
public enum GroupMembershipState
{
    /// <summary>In the group in this log-in session.</summary>
    InSession,

    /// <summary>Listed as a member, but this session started before that (log out and back in).</summary>
    ListedNotInSession,

    /// <summary>Not a member.</summary>
    NotListed,

    /// <summary>The group does not exist on this system.</summary>
    NoGroup,
}
