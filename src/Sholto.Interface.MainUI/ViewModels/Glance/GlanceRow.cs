using System.ComponentModel;
using System.Globalization;
using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <summary>One row of the Glance table: the library <see cref="TrackRow"/> plus what the App's ranking said
/// about it. Holds levels, not brushes; the XAML maps a level to a theme resource through a class.</summary>
public sealed class GlanceRow(TrackRow row, RankedTrack ranked, bool isInTrackList = false,
    double inListKeyOpacity = 1) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _isInTrackList = isInTrackList;

    public TrackRow Row { get; } = row;

    public string FilePath => Row.FilePath;

    /// <summary>The tooltip on the row's Track List key and list mark.</summary>
    public string TrackListTip => IsInTrackList ? "In the Track List: click to take it out" : "Add to the Track List";

    /// <summary>The row's Track List key: off once the song is in the list.</summary>
    public bool CanAddToTrackList => !IsInTrackList;

    /// <summary>The Track List key's tooltip: "Already in Track List" while it is greyed out.</summary>
    public string AddKeyTip => IsInTrackList ? "Already in Track List" : "Add to the Track List";

    /// <summary>How faint the Track List key is drawn: full while the song can be added, the faint level once it is in.</summary>
    public double AddKeyOpacity => IsInTrackList ? inListKeyOpacity : 1;

    public bool IsReference { get; } = ranked.IsReference;

    /// <summary>The fit bar. The reference deck's own track shows none.</summary>
    public FitLevel FitLevel { get; } = ranked.IsReference ? FitLevel.None : ranked.Fit;

    /// <summary>Tempo difference to the reference, "+0.8%"; empty when there is none or this is the reference.</summary>
    public string TempoDeltaDisplay { get; } = ranked is { IsReference: false, TempoDeltaPercent: { } d }
        ? d.ToString("+0.0;-0.0;+0.0", CultureInfo.InvariantCulture) + "%"
        : "";

    /// <summary>At most 2 % is good, at most 4 % usable, anything more a clash; None when there is no delta.</summary>
    public FitLevel TempoDeltaLevel { get; } = ranked is { IsReference: false, TempoDeltaPercent: { } d }
        ? Math.Abs(d) <= 2 ? FitLevel.Good : Math.Abs(d) <= 4 ? FitLevel.Usable : FitLevel.Clash
        : FitLevel.None;

    /// <summary>Played tracks and the reference recede.</summary>
    public bool IsFaded => IsReference || Row.IsPlayed;

    /// <summary>The song is in the Track List (the library rows are the list): the row's star is filled.</summary>
    public bool IsInTrackList
    {
        get => _isInTrackList;
        set
        {
            if (_isInTrackList == value) return;
            _isInTrackList = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsInTrackList)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TrackListTip)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanAddToTrackList)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AddKeyTip)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AddKeyOpacity)));
        }
    }

    /// <summary>The status under the title: "on the other deck" (the reference: the other deck's loaded track, playing or not)
    /// or "played", then " · analysing" or " · analysis failed"; empty when there is none. Artist and genre have columns.</summary>
    public string Subtitle
    {
        get
        {
            var parts = new List<string>();
            if (IsReference) parts.Add("on the other deck");
            else if (Row.IsPlayed) parts.Add("played");
            if (Row.IsAnalyzing) parts.Add("analysing");
            else if (Row.ShowAnalysisFailed) parts.Add("analysis failed");
            return string.Join(" · ", parts);
        }
    }
}
