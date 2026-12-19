using Avalonia;
using Avalonia.Media;

namespace Sholto.Interface.MainUI.Controls.Guide;

/// <summary>The geometry the guide spotlight draws.</summary>
public interface IGuideShapeFactory
{
    /// <summary>The whole layer minus a rounded hole.</summary>
    Geometry CreateDim(Size layer, Rect hole);

    /// <summary>A filled arrow from <paramref name="from"/>, its tip exactly at <paramref name="to"/>.</summary>
    Geometry CreatePointer(Point from, Point to);

    /// <summary>The target inflated by the ring gap: the clear hole the ring is drawn round.</summary>
    Rect CreateHole(Rect target);
}
