using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.Models;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.Naming;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.Modal;

/// <summary>The track action menu hosted in the shell, with the router in front: Esc, a scrim click and the Close
/// button all close it, the way every other modal closes; Esc inside the name field only goes back to the list.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class TrackActionsShellTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly ModalKeyRouter _router = new();
    private readonly TrackActionsViewModel _menu;
    private readonly ModalShell _shell;
    private readonly TrackRow _row;

    public TrackActionsShellTests()
    {
        AvaloniaTestApp.EnsureStarted();
        _menu = new TrackActionsViewModel(
            new OverlayViewModelFactory(new TagRecency(), _bus, _bus, _bus, new ImmediateAppThread()).NewName());
        _row = new TrackRowFactory(new ThemeStackFactory(new RecordingLogFactory()).Build().Context).Create(
            new TrackSummary("/music/a.mp3", "Alpha", "Zed", TimeSpan.FromMinutes(3)) { TrackId = Guid.NewGuid() });
        _shell = new ModalShell { Modal = _menu, Body = new TrackActionsOverlay() };
    }

    private bool Route(Key key, KeyModifiers modifiers = KeyModifiers.None) => _router.Route(_menu, key, modifiers);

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
    public void The_shell_shows_while_the_menu_is_open()
    {
        Assert.False(_shell.IsVisible);

        _menu.Open(_row);

        Assert.True(_shell.IsVisible);
    }

    [Fact]
    public void Escape_closes()
    {
        _menu.Open(_row);

        Assert.True(Route(Key.Escape));

        Assert.False(_menu.IsOpen);
        Assert.False(_shell.IsVisible);
    }

    [Fact]
    public void A_scrim_click_closes()
    {
        _menu.Open(_row);

        PressScrim(_shell);

        Assert.False(_menu.IsOpen);
    }

    [Fact]
    public void The_close_button_closes()
    {
        _menu.Open(_row);

        Click(_shell, "DismissButton");

        Assert.False(_menu.IsOpen);
    }

    [Fact]
    public void Escape_in_the_name_field_goes_back_to_the_list_and_keeps_the_menu_open()
    {
        _menu.Open(_row);
        _menu.NewName.Begin(NewNameKind.Crate, _row.TrackId);

        Assert.False(Route(Key.A));
        Assert.True(Route(Key.Escape));

        Assert.False(_menu.NewName.IsOpen);
        Assert.True(_menu.IsOpen);
    }

    [Fact]
    public void A_digit_rates_the_song_and_closes()
    {
        _menu.Open(_row);
        int? rated = null;
        _menu.Rated += stars => rated = stars;

        Assert.True(Route(Key.D3));

        Assert.Equal(3, rated);
        Assert.False(_menu.IsOpen);
    }

    [Fact]
    public void Arrows_move_and_other_keys_are_swallowed_while_the_list_shows()
    {
        _menu.Open(_row);

        Assert.True(Route(Key.Down));
        Assert.Equal(1, _menu.SelectedIndex);
        Assert.True(Route(Key.X));
        Assert.True(_menu.IsOpen);
    }
}
