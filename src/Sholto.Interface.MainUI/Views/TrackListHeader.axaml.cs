using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The Track List strip. Binds to an <see cref="ITrackListViewModel"/>; what it adds is routing a chip's ×
/// to the view model, which sends the command, and the keys and focus of the "Save as crate" name box.</summary>
public partial class TrackListHeader : UserControl
{
    public TrackListHeader() => InitializeComponent();

    private void OnSourceRemoved(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: TrackListSourceChip chip } && DataContext is ITrackListViewModel vm)
            vm.RemoveSource(chip.Key);
    }

    private void OnSaveAsCrateClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ITrackListViewModel vm) return;
        vm.BeginSaveAsCrate();
        Dispatcher.UIThread.Post(() =>
        {
            var box = this.FindControl<TextBox>("CrateNameBox")!;
            box.Focus();
            box.SelectAll();
        });
    }

    private void OnSaveAsCrateConfirm(object? sender, RoutedEventArgs e) =>
        (DataContext as ITrackListViewModel)?.ConfirmSaveAsCrate();

    private void OnSaveAsCrateCancel(object? sender, RoutedEventArgs e) =>
        (DataContext as ITrackListViewModel)?.CancelSaveAsCrate();

    private void OnCrateNameKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not ITrackListViewModel vm) return;
        if (e.Key == Key.Enter) vm.ConfirmSaveAsCrate();
        else if (e.Key == Key.Escape) vm.CancelSaveAsCrate();
        else return;
        e.Handled = true;
    }
}
