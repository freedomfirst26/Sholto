using Sholto.Data;
using Sholto.Interface.Faceplate.Devices.DdjFlx4;
using Sholto.Interface.Faceplate.Model;
using Sholto.Interface.Faceplate.ViewModels;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>The tour's driver over the real DDJ-FLX4 guide: Show lights a control quietly, and every press, live or
/// clicked, is reported with its control and deck.</summary>
public class FaceplateStepDriverTests
{
    private readonly FaceplateViewModel _faceplate =
        new(new FaceplateDocLoader().Load(new DdjFlx4Faceplate()), new DataBus(new ThrowingFailureSink()));
    private readonly List<(string Id, int Deck)> _presses = [];
    private readonly FaceplateStepDriver _driver;

    public FaceplateStepDriverTests()
    {
        _driver = new FaceplateStepDriver(_faceplate);
        _driver.Pressed += (id, deck) => _presses.Add((id, deck));
    }

    [Fact]
    public void Show_selects_the_control_without_reporting_a_press()
    {
        _driver.Show("deck.play", 0);

        Assert.Equal("deck.play", _faceplate.Selected?.Id);
        Assert.Equal(0, _faceplate.SelectedDeck);
        Assert.Empty(_presses);
    }

    [Fact]
    public void A_live_press_of_the_shown_control_is_reported()
    {
        _driver.Show("deck.play", 0);

        Press("deck.play", "play.press", 0);

        Assert.Equal([("deck.play", 0)], _presses);
    }

    [Fact]
    public void A_live_press_of_another_control_is_reported_with_its_id_and_deck()
    {
        _driver.Show("deck.play", 0);

        Press("deck.jog", "jog.top.touch", 1);

        Assert.Equal([("deck.jog", 1)], _presses);
    }

    [Fact]
    public void A_click_on_the_picture_is_reported()
    {
        _driver.Show("deck.play", 0);

        _faceplate.Select("deck.cue.transport", 0);

        Assert.Equal([("deck.cue.transport", 0)], _presses);
    }

    private void Press(string controlId, string gesture, int deck) =>
        _faceplate.Handle(new CommandReceived(new Origin(InterfaceIds.Controller, controlId, gesture, deck), "TogglePlay"));
}
