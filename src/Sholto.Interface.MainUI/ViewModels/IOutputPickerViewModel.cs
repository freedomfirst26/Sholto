using System.Collections.ObjectModel;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The in-window "Choose Audio Output" picker, hosted in a <see cref="ModalShell"/>: <see cref="AskAsync"/>
/// opens it and the task completes with the chosen device name, or null if the user cancelled.</summary>
public interface IOutputPickerViewModel : IModalContent
{
    ObservableCollection<OutputDeviceRow> Devices { get; }
    string Headline { get; }
    string Subtext { get; }
    /// <summary>True while the highlighted device is not the controller but a controller is connected: master and headphones would then be on two sound cards.</summary>
    bool SplitsCards { get; }
    int SelectedIndex { get; set; }
    Task<string?> AskAsync(IReadOnlyList<OutputDeviceChoice> devices, string? currentName);
    void Move(int delta);
    void Commit();
    void Cancel();
}
