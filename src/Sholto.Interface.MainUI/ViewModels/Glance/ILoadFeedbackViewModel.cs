using System.ComponentModel;

namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <summary>The replace-a-playing-deck warning, and the undo command.</summary>
public interface ILoadFeedbackViewModel : INotifyPropertyChanged
{
    bool HasWarning { get; }

    /// <summary>Press again to confirm load</summary>
    string WarningText { get; }

    /// <summary>Undo the last load.</summary>
    void Undo();
}
