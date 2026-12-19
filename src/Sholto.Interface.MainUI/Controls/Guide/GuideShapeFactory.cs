using Avalonia;
using Avalonia.Media;

namespace Sholto.Interface.MainUI.Controls.Guide;

/// <summary>The guide spotlight's geometry: the dim with its rounded hole, the hole round a target, and the
/// filled arrow that points at it. Sizes are layout pixels (README › Look defaults).</summary>
public sealed class GuideShapeFactory : IGuideShapeFactory
{
    /// <summary>Clear space between the target and the ring.</summary>
    public const double RingGap = 6;

    /// <summary>Corner radius of the hole and the ring.</summary>
    public const double Corner = 8;

    private const double ShaftWidth = 4;
    private const double HeadWidth = 14;
    private const double HeadLength = 12;

    public Rect CreateHole(Rect target) => target.Inflate(RingGap);

    public Geometry CreateDim(Size layer, Rect hole) =>
        new CombinedGeometry(
            GeometryCombineMode.Exclude,
            new RectangleGeometry(new Rect(layer)),
            new RectangleGeometry(hole, Corner, Corner));

    public Geometry CreatePointer(Point from, Point to)
    {
        var delta = to - from;
        var length = Math.Sqrt(delta.X * delta.X + delta.Y * delta.Y);
        var along = length > 0 ? delta / length : new Vector(1, 0);
        var across = new Vector(-along.Y, along.X);
        var headLength = Math.Min(HeadLength, length);
        var headBase = to - along * headLength;
        var shaft = across * (ShaftWidth / 2);
        var head = across * (HeadWidth / 2);

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.SetFillRule(FillRule.NonZero);
            if (length > headLength)
            {
                ctx.BeginFigure(from + shaft, true);
                ctx.LineTo(headBase + shaft);
                ctx.LineTo(headBase + head);
                ctx.LineTo(to);
                ctx.LineTo(headBase - head);
                ctx.LineTo(headBase - shaft);
                ctx.LineTo(from - shaft);
            }
            else
            {
                ctx.BeginFigure(headBase + head, true);
                ctx.LineTo(to);
                ctx.LineTo(headBase - head);
            }
            ctx.EndFigure(true);
        }
        return geometry;
    }
}
