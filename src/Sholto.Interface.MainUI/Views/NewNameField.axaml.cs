using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Sholto.Interface.MainUI.ViewModels.Naming;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The inline name field for a new crate or tag. Takes the keyboard when it shows; Enter creates, Esc cancels.</summary>
public partial class NewNameField : UserControl
{
    public NewNameField()
    {
        InitializeComponent();
        // Tunnel, so the box's own handling never sees Enter or Esc.
        NameBox.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty && IsVisible)
                Dispatcher.UIThread.Post(() => { NameBox.Focus(); NameBox.SelectAll(); });
        };
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not INewNameEntry entry) return;
        if (e.Key == Key.Enter) entry.Confirm();
        else if (e.Key == Key.Escape) entry.Cancel();
        else return;
        e.Handled = true;
    }
}
