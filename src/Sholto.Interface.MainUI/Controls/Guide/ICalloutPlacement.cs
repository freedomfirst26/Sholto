using Avalonia;

namespace Sholto.Interface.MainUI.Controls.Guide;

/// <summary>Where the guide's card goes beside a target, and where its pointer runs.</summary>
public interface ICalloutPlacement
{
    /// <summary>The card beside <paramref name="target"/>, inside <paramref name="layer"/>, on
    /// <paramref name="preferred"/> when it fits; falls back to <see cref="Centre"/> when no side fits.</summary>
    CalloutPlacementResult Place(Rect target, Size card, Size layer, CalloutSide preferred);

    /// <summary>The card centred in <paramref name="layer"/>, with no pointer.</summary>
    CalloutPlacementResult Centre(Size card, Size layer);
}
