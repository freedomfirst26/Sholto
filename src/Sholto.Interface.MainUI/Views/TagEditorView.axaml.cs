using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The tag editor's body: input box, suggestions, chips and status line, hosted in a <c>ModalShell</c>.
/// Keys are routed from MainWindow and the shell focuses the box on open; the only input handled here is a chip's
/// remove button.</summary>
public partial class TagEditorView : UserControl
{
    public TagEditorView()
    {
        InitializeComponent();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async void OnRemoveChipClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not TagEditorViewModel vm) return;
        if (sender is Button { Tag: string name }) await vm.RemoveChipAsync(name);
    }
}
