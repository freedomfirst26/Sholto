using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.Modal;

/// <summary>The tag editor hosted in the shell, with the router in front: Esc, a scrim click and the Close button all
/// close it, typing reaches the input box, Enter adds and closes, and the box takes focus on open.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class TagEditorShellTests
{
    private readonly F9FixTagEditorRig _rig = new();
    private readonly ModalKeyRouter _router = new();
    private readonly TagEditorView _body;
    private readonly ModalShell _shell;

    public TagEditorShellTests()
    {
        AvaloniaTestApp.EnsureStarted();
        _body = new TagEditorView();
        _shell = new ModalShell { Modal = _rig.Vm, Body = _body };
    }

    private bool Route(Key key) => _router.Route(_rig.Vm, key, KeyModifiers.None);

    private Task OpenAsync() => _rig.Vm.OpenForAsync(_rig.TrackId, "Artist", "Title");

    private void PressScrim(ModalShell shell)
    {
        var scrim = shell.FindControl<Grid>("Scrim")!;
        var pointer = new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true);
        scrim.RaiseEvent(new Avalonia.Input.PointerPressedEventArgs(scrim, pointer, new Border(), default, 0,
            new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed),
            KeyModifiers.None) { RoutedEvent = InputElement.PointerPressedEvent });
    }

    private void Click(ModalShell shell, string button) =>
        shell.FindControl<Button>(button)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    [Fact]
    public async Task The_input_box_is_the_focus_target_and_the_shell_shows_while_open()
    {
        Assert.False(_shell.IsVisible);

        await OpenAsync();

        Assert.True(_shell.IsVisible);
        Assert.Same(_body.FindControl<TextBox>("InputBox"), _shell.FindFocusTarget());
    }

    [Fact]
    public async Task Escape_closes()
    {
        await OpenAsync();

        Assert.True(Route(Key.Escape));

        Assert.False(_rig.Vm.IsOpen);
        Assert.False(_shell.IsVisible);
    }

    [Fact]
    public async Task A_scrim_click_closes()
    {
        await OpenAsync();

        PressScrim(_shell);

        Assert.False(_rig.Vm.IsOpen);
    }

    [Fact]
    public async Task The_close_button_closes_without_adding()
    {
        await OpenAsync();
        _rig.Vm.Input = "uncommitted";

        Click(_shell, "DismissButton");

        Assert.False(_rig.Vm.IsOpen);
        Assert.Empty(_rig.Adds.Received);
    }

    [Fact]
    public async Task Letters_are_left_for_the_input_box()
    {
        await OpenAsync();

        Assert.False(Route(Key.A));
        Assert.True(_rig.Vm.IsOpen);
    }

    [Fact]
    public async Task Enter_adds_what_was_typed_and_closes()
    {
        await OpenAsync();
        _rig.Vm.Input = "techno";

        Assert.True(Route(Key.Enter));

        Assert.Equal("techno", Assert.Single(_rig.Adds.Received).Name);
        Assert.False(_rig.Vm.IsOpen);
    }
}
