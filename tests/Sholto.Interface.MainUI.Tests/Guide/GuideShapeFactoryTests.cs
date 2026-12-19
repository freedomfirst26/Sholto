using Avalonia;
using Sholto.Interface.MainUI.Controls.Guide;

namespace Sholto.Interface.MainUI.Tests.Guide;

/// <summary>The spotlight's geometry: the hole round the target, the dim with that hole, and the pointer's tip.</summary>
public class GuideShapeFactoryTests
{
    private readonly GuideShapeFactory _shapes = new();

    [Fact]
    public void The_hole_is_the_target_inflated_by_six()
    {
        Assert.Equal(new Rect(94, 94, 92, 52), _shapes.CreateHole(new Rect(100, 100, 80, 40)));
    }

    [Fact]
    public void The_dim_has_a_hole()
    {
        AvaloniaTestApp.EnsureStarted();
        var hole = _shapes.CreateHole(new Rect(100, 100, 80, 40));

        var dim = _shapes.CreateDim(new Size(400, 300), hole);

        Assert.False(dim.FillContains(hole.Center));
        Assert.True(dim.FillContains(new Point(1, 1)));
    }

    [Theory]
    [InlineData(40, 200, 140, 150)]
    [InlineData(300, 40, 200, 150)]
    [InlineData(10, 10, 30, 12)]
    public void The_pointer_tip_is_at_to(double fromX, double fromY, double toX, double toY)
    {
        AvaloniaTestApp.EnsureStarted();
        var from = new Point(fromX, fromY);
        var to = new Point(toX, toY);

        var pointer = _shapes.CreatePointer(from, to);

        var bounds = pointer.Bounds.Inflate(0.01);
        Assert.True(bounds.Contains(from));
        Assert.True(bounds.Contains(to));
        var delta = to - from;
        var along = delta / Math.Sqrt(delta.X * delta.X + delta.Y * delta.Y);
        Assert.True(pointer.FillContains(to - along * 2));
        Assert.False(pointer.FillContains(to + along * 2));
    }
}
