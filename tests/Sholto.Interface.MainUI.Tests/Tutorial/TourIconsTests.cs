using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>Every picture the tour names is a geometry in <c>Themes/TourIcons.axaml</c>, merged into the app's
/// resources, and drawn on the 24×24 grid.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class TourIconsTests
{
    private readonly Rect _grid = new(0, 0, 24, 24);

    public TourIconsTests() => AvaloniaTestApp.EnsureStarted();

    [Fact]
    public void Every_chapter_icon_in_the_bundled_tour_is_a_geometry_resource()
    {
        var script = new TutorialScriptLoader(new TutorialScriptFactory()).Load();

        Assert.All(script.Chapters, chapter => AssertGlyph(chapter.IconKey));
    }

    [Theory]
    [InlineData("TourDoneGlyph")]
    [InlineData("TourCurrentGlyph")]
    [InlineData("TourNotStartedGlyph")]
    [InlineData("TourEssentialGlyph")]
    [InlineData("TourTryGlyph")]
    public void The_status_essential_and_try_glyphs_are_geometry_resources(string key) => AssertGlyph(key);

    [Fact]
    public void The_status_glyphs_differ_in_shape()
    {
        var done = Glyph("TourDoneGlyph");
        var current = Glyph("TourCurrentGlyph");
        var notStarted = Glyph("TourNotStartedGlyph");
        var centre = new Point(12, 12);

        // A ring with a dot is filled at its centre; a hollow ring is not; the check's tick crosses (11,15).
        Assert.True(current.FillContains(centre));
        Assert.False(notStarted.FillContains(centre));
        Assert.False(done.FillContains(new Point(11, 15)));
        Assert.True(done.FillContains(new Point(12, 3)));
    }

    private void AssertGlyph(string key)
    {
        var glyph = Glyph(key);
        Assert.True(_grid.Contains(glyph.Bounds), $"{key} leaves the 24×24 grid: {glyph.Bounds}");
        Assert.True(glyph.Bounds.Width > 4 && glyph.Bounds.Height > 4, $"{key} is too small: {glyph.Bounds}");
    }

    private Geometry Glyph(string key)
    {
        Assert.True(Application.Current!.TryFindResource(key, out var value), $"{key} is not a resource");
        return Assert.IsAssignableFrom<Geometry>(value);
    }
}
