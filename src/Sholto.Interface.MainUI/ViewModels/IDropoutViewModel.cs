using System.ComponentModel;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The top bar's dropout indicator: a tear icon that flashes red when the audio rips, with a count of the last minute.</summary>
public interface IDropoutViewModel : INotifyPropertyChanged
{
    /// <summary>A dropout happened a moment ago: the icon is lit red.</summary>
    bool IsFlashing { get; }

    /// <summary>There was at least one dropout in the counted window: the badge shows.</summary>
    bool HasRecent { get; }

    /// <summary>The badge text: how many dropouts in the window.</summary>
    string CountText { get; }

    /// <summary>Hover text, e.g. "Audio dropouts: 3 in the last minute (last at 21:04:09)".</summary>
    string Tooltip { get; }
}
