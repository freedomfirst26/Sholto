using Avalonia;

namespace Sholto.Interface.MainUI.Controls.Guide;

/// <summary>A placed card: its top-left, the side of the target it sits on, and the pointer from the card's edge
/// to just outside the target. For <see cref="CalloutSide.Centre"/> both pointer ends are the card's centre (no
/// pointer is drawn).</summary>
public readonly record struct CalloutPlacementResult(Point CardTopLeft, CalloutSide Side, Point PointerFrom, Point PointerTo);
