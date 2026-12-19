using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.Modal;

/// <summary>The output picker hosted in the shell, with the router in front: Esc and the Cancel button cancel, a
/// scrim click cancels only when the user asked for the picker (the App's own question needs an answer), Enter and
/// the Use device button choose.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class OutputPickerShellTests
{
    private readonly OutputDeviceChoice[] Devices = [new("Speakers", true), new("DDJ-FLX4", false)];

    private readonly ModalKeyRouter _router = new();
    private readonly OutputPickerViewModel _picker = new();
    private readonly ModalShell _shell;

    public OutputPickerShellTests()
    {
        AvaloniaTestApp.EnsureStarted();
        _shell = new ModalShell { Modal = _picker, Body = new OutputPickerOverlay() };
    }

    private bool Route(Key key) => _router.Route(_picker, key, KeyModifiers.None);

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
    public async Task Escape_cancels_and_closes()
    {
        var ask = _picker.AskAsync(Devices, "Speakers");
        Assert.True(_shell.IsVisible);

        Assert.True(Route(Key.Escape));

        Assert.Null(await ask);
        Assert.False(_picker.IsOpen);
        Assert.False(_shell.IsVisible);
    }

    [Fact]
    public async Task The_cancel_button_cancels()
    {
        var ask = _picker.AskAsync(Devices, "Speakers");

        Click(_shell, "DismissButton");

        Assert.Null(await ask);
        Assert.False(_picker.IsOpen);
    }

    [Fact]
    public async Task A_scrim_click_cancels_when_the_user_asked_for_the_picker()
    {
        var ask = _picker.AskAsync(Devices, "Speakers");

        PressScrim(_shell);

        Assert.Null(await ask);
        Assert.False(_picker.IsOpen);
    }

    [Fact]
    public void A_scrim_click_does_nothing_when_the_app_needs_an_answer()
    {
        _ = _picker.AskAsync(Devices, null);

        PressScrim(_shell);

        Assert.True(_picker.IsOpen);
    }

    [Fact]
    public async Task Down_then_enter_chooses_the_highlighted_device()
    {
        var ask = _picker.AskAsync(Devices, "Speakers");

        Assert.True(Route(Key.Down));
        Assert.True(Route(Key.Enter));

        Assert.Equal("DDJ-FLX4", await ask);
        Assert.False(_picker.IsOpen);
    }

    [Fact]
    public async Task The_use_device_button_chooses()
    {
        var ask = _picker.AskAsync(Devices, "Speakers");

        Click(_shell, "PrimaryButton");

        Assert.Equal("Speakers", await ask);
    }
}
