using System.ComponentModel;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The top bar's resources dot: the computer's CPU and memory headroom.</summary>
public interface IResourcesViewModel : INotifyPropertyChanged
{
    /// <summary>A reading has arrived. False on a platform with no sampler, where the dot stays hidden.</summary>
    bool IsAvailable { get; }

    /// <summary>CPU is busy or free memory is low (yellow).</summary>
    bool IsWarning { get; }

    /// <summary>CPU is nearly saturated or free memory nearly gone (red).</summary>
    bool IsCritical { get; }

    /// <summary>Hover text with the numbers, e.g. "CPU 34% · Memory 61% used".</summary>
    string Tooltip { get; }
}
