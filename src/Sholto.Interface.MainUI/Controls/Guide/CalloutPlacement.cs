using Avalonia;

namespace Sholto.Interface.MainUI.Controls.Guide;

/// <summary>Puts the guide's card beside its target. <see cref="CalloutSide.Auto"/> tries Below, Above, Right, Left;
/// a named side is tried first. The first side where the whole card fits inside the layer's margin wins; when none
/// fits the card is centred. The card is centred on the target along the side, then clamped inside the margin.</summary>
public sealed class CalloutPlacement : ICalloutPlacement
{
    /// <summary>Space between the target's edge and the card (DIPs).</summary>
    private const double Gap = 36;

    /// <summary>The card's minimum inset from the layer's edge (DIPs).</summary>
    private const double Margin = 12;

    /// <summary>How far outside the target the pointer's tip stops: the 6 DIP ring gap plus 4.</summary>
    private const double PointerStandoff = 10;

    /// <summary>How far in from each end of the card's edge the pointer's tail may sit (DIPs).</summary>
    private const double PointerInset = 10;

    private readonly CalloutSide[] _autoOrder = [CalloutSide.Below, CalloutSide.Above, CalloutSide.Right, CalloutSide.Left];

    public CalloutPlacementResult Place(Rect target, Size card, Size layer, CalloutSide preferred)
    {
        if (preferred is not (CalloutSide.Auto or CalloutSide.Centre)
            && TryPlace(target, card, layer, preferred) is { } chosen)
            return chosen;

        foreach (var side in _autoOrder)
        {
            if (side != preferred && TryPlace(target, card, layer, side) is { } placed)
                return placed;
        }
        return Centre(card, layer);
    }

    public CalloutPlacementResult Centre(Size card, Size layer)
    {
        var topLeft = new Point((layer.Width - card.Width) / 2, (layer.Height - card.Height) / 2);
        var middle = new Point(topLeft.X + card.Width / 2, topLeft.Y + card.Height / 2);
        return new CalloutPlacementResult(topLeft, CalloutSide.Centre, middle, middle);
    }

    private CalloutPlacementResult? TryPlace(Rect target, Size card, Size layer, CalloutSide side)
    {
        var vertical = side is CalloutSide.Above or CalloutSide.Below;
        var x = vertical
            ? Clamp(target.Center.X - card.Width / 2, Margin, layer.Width - card.Width - Margin)
            : side == CalloutSide.Right ? target.Right + Gap : target.Left - Gap - card.Width;
        var y = vertical
            ? side == CalloutSide.Below ? target.Bottom + Gap : target.Top - Gap - card.Height
            : Clamp(target.Center.Y - card.Height / 2, Margin, layer.Height - card.Height - Margin);

        var box = new Rect(x, y, card.Width, card.Height);
        if (box.Left < Margin || box.Top < Margin
            || box.Right > layer.Width - Margin || box.Bottom > layer.Height - Margin)
            return null;

        var (from, to) = side switch
        {
            CalloutSide.Below => (new Point(PointerCross(target.Center.X, box.Left, box.Right), box.Top),
                new Point(target.Center.X, target.Bottom + PointerStandoff)),
            CalloutSide.Above => (new Point(PointerCross(target.Center.X, box.Left, box.Right), box.Bottom),
                new Point(target.Center.X, target.Top - PointerStandoff)),
            CalloutSide.Right => (new Point(box.Left, PointerCross(target.Center.Y, box.Top, box.Bottom)),
                new Point(target.Right + PointerStandoff, target.Center.Y)),
            _ => (new Point(box.Right, PointerCross(target.Center.Y, box.Top, box.Bottom)),
                new Point(target.Left - PointerStandoff, target.Center.Y)),
        };
        return new CalloutPlacementResult(box.TopLeft, side, from, to);
    }

    /// <summary>The pointer's tail on the card's edge: the target's centre, kept within the edge less the inset.</summary>
    private double PointerCross(double centre, double start, double end) =>
        Clamp(centre, start + PointerInset, end - PointerInset);

    /// <summary>Like <see cref="Math.Clamp(double,double,double)"/>, but a card wider than the layer takes the low
    /// bound instead of throwing (the fit check then rejects the side).</summary>
    private double Clamp(double value, double low, double high) =>
        Math.Max(low, Math.Min(value, high));
}
