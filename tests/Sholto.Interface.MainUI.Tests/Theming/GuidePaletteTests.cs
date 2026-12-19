using Avalonia.Media;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Tests.Theming;

/// <summary>The guide's pointer and spotlight colours come from the theme's optional "guide" group, else from
/// <c>Themes/defaults.json</c>; the brushes factory publishes both as <c>SholtoGuide…</c> resources.</summary>
public sealed class GuidePaletteTests
{
    public GuidePaletteTests() => AvaloniaTestApp.EnsureStarted();

    [Fact]
    public void A_theme_without_a_guide_group_takes_the_defaults()
    {
        var stack = new ThemeStackFactory(new RecordingLogFactory()).Build();
        Assert.True(stack.Defaults.TryGetColor("guide.pointer", out var pointer));
        Assert.True(stack.Defaults.TryGetColor("guide.spotlight", out var spotlight));
        foreach (var theme in stack.Catalog.All.Where(t => !t.IsUser))
        {
            Assert.Equal(pointer, theme.Guide.Pointer);
            Assert.Equal(spotlight, theme.Guide.Spotlight);
        }
    }

    [Fact]
    public void A_theme_guide_group_overrides_the_default()
    {
        var stack = new ThemeStackFactory(new RecordingLogFactory()).Build();
        var factory = new SholtoThemeFactory(
            new WaveformPaletteFactory(new TestWaveformPresets().Create(), stack.Defaults), new MinimapPaletteFactory(),
            stack.Defaults);
        var theme = factory.Create("""
            {
              "name": "Guide Test", "bgDeep": "#111111", "surface": "#1A1A1A", "surfaceRaised": "#222222",
              "border": "#333333", "primary": "#00FFCC", "accent": "#FFC700", "accentBg": "#33FFC700",
              "mint": "#FFFFFF", "textBright": "#EEEEEE", "textMuted": "#888888", "playedFadeColor": "#111111",
              "waveformPalette": "Bands",
              "camelotPalette": { "hueOffset": 0, "saturation": 0.78, "majorLightness": 0.55, "minorLightness": 0.42,
                                  "onChipForeground": "#101820" },
              "guide": { "pointer": "#112233" }
            }
            """);
        Assert.Equal(Color.Parse("#112233"), theme.Guide.Pointer);
        Assert.True(stack.Defaults.TryGetColor("guide.spotlight", out var spotlight));
        Assert.Equal(spotlight, theme.Guide.Spotlight);
    }

    [Fact]
    public void The_brushes_factory_publishes_both_guide_brushes()
    {
        var theme = new ThemeStackFactory(new RecordingLogFactory()).Build().Catalog.All[0];
        var resources = new ThemeBrushesFactory().Create(theme);
        Assert.Equal(theme.Guide.Pointer, Assert.IsAssignableFrom<ISolidColorBrush>(resources["SholtoGuidePointer"]).Color);
        Assert.Equal(theme.Guide.Spotlight, Assert.IsAssignableFrom<ISolidColorBrush>(resources["SholtoGuideSpotlight"]).Color);
    }
}
