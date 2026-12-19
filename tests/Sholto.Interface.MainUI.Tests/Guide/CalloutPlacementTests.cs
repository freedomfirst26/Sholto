using Avalonia;
using Sholto.Interface.MainUI.Controls.Guide;

namespace Sholto.Interface.MainUI.Tests.Guide;

/// <summary>Where the guide's card goes beside a target in a 1200×800 layer, for a 300×120 card.</summary>
public class CalloutPlacementTests
{
    private readonly CalloutPlacement _placement = new();
    private readonly Size _layer = new(1200, 800);
    private readonly Size _card = new(300, 120);

    [Fact]
    public void Below_is_chosen_when_it_fits()
    {
        var result = _placement.Place(new Rect(100, 100, 200, 40), _card, _layer, CalloutSide.Auto);

        Assert.Equal(CalloutSide.Below, result.Side);
        Assert.Equal(new Point(50, 176), result.CardTopLeft);
    }

    [Fact]
    public void Above_when_below_would_leave_the_layer()
    {
        var result = _placement.Place(new Rect(100, 700, 200, 40), _card, _layer, CalloutSide.Auto);

        Assert.Equal(CalloutSide.Above, result.Side);
        Assert.Equal(544, result.CardTopLeft.Y);
    }

    [Fact]
    public void The_card_is_clamped_inside_the_margin()
    {
        var result = _placement.Place(new Rect(1100, 100, 80, 40), _card, _layer, CalloutSide.Auto);

        Assert.Equal(888, result.CardTopLeft.X);
    }

    [Fact]
    public void Preferred_side_wins_when_it_fits()
    {
        var result = _placement.Place(new Rect(100, 100, 200, 40), _card, _layer, CalloutSide.Right);

        Assert.Equal(CalloutSide.Right, result.Side);
        Assert.Equal(new Point(336, 60), result.CardTopLeft);
    }

    [Fact]
    public void Centre_when_no_side_fits()
    {
        var result = _placement.Place(new Rect(0, 0, 1200, 800), _card, _layer, CalloutSide.Auto);

        Assert.Equal(CalloutSide.Centre, result.Side);
        Assert.Equal(new Point(450, 340), result.CardTopLeft);
    }

    [Fact]
    public void The_pointer_stops_outside_the_target()
    {
        var result = _placement.Place(new Rect(100, 100, 200, 40), _card, _layer, CalloutSide.Auto);

        Assert.Equal(new Point(200, 150), result.PointerTo);
        Assert.Equal(176, result.PointerFrom.Y);
    }
}
