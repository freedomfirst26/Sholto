using Avalonia.Controls;
using Avalonia.Input;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The "Choose Audio Output" picker's body: the device list and the two-sound-cards warning, hosted in a
/// <c>ModalShell</c>. Keys are routed from MainWindow; the only input handled here is a double-tap on a row.</summary>
public partial class OutputPickerOverlay : UserControl
{
    public OutputPickerOverlay() => InitializeComponent();

    private void OnDeviceActivated(object? sender, TappedEventArgs e)
    {
        if (DataContext is IOutputPickerViewModel picker) picker.Commit();
        e.Handled = true;
    }
}
