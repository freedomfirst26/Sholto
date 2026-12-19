using Avalonia.Controls;
using Avalonia.Input;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The Enter-mode action menu's body: the action list and the inline name field, hosted in a
/// <c>ModalShell</c>. Keys are routed from MainWindow; the only input handled here is a double-tap on a row.</summary>
public partial class TrackActionsOverlay : UserControl
{
    public TrackActionsOverlay() => InitializeComponent();

    private void OnActionActivated(object? sender, TappedEventArgs e)
    {
        if (DataContext is TrackActionsViewModel menu) menu.Commit();
        e.Handled = true;
    }
}
