namespace Sholto.App.Setup.Realtime;

/// <summary>Tells whether the user running sholto-setup is in a group.</summary>
public interface IGroupMembership
{
    /// <summary>The user's membership of <paramref name="group"/>.</summary>
    GroupMembershipState For(string group);
}
