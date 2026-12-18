namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <summary>The Track List, pinned at the top of the rail above the crates: the crate you are playing from.
/// Adding its chip narrows the search to the Track List's songs.</summary>
/// <param name="Count">Songs in the Track List.</param>
/// <param name="IsActive">A chip for the Track List is in the search box.</param>
public sealed record GlanceRailTrackList(int Count, bool IsActive)
{
    public string Name => "Track List";
}
