namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <summary>A section header in the rail ("CRATES", "TAGS") with its item count.
/// Never highlighted.</summary>
public sealed record GlanceRailHeader(string Title, int Count)
{
    /// <summary>CRATES and TAGS carry a "+" to make a new one.</summary>
    public bool CanCreate => Title is "CRATES" or "TAGS";
}
