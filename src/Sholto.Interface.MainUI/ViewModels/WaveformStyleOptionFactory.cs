using Avalonia.Media;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Default <see cref="IWaveformStyleOptionFactory"/>: the wizard copy per style id.</summary>
public sealed class WaveformStyleOptionFactory : IWaveformStyleOptionFactory
{
    public WaveformStyleOption Create(IWaveformStyleStrategy style, int index, bool isCurrent, WaveformPalette palette,
        bool enabled = true)
    {
        var key = (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return style.Id switch
        {
            "three-band" => new WaveformStyleOption(style, key, enabled, isCurrent ? "CURRENT" : null, isCurrent,
                "The Rekordbox 3Band look: bass in blue, mids in amber, highs in white, 150 slices a second. " +
                "Each kick is a blue triangle with a vertical front exactly where it hits, so you can line the beat grid up by eye.",
                Legend(style, palette)),
            "rgb" => new WaveformStyleOption(style, key, enabled, isCurrent ? "CURRENT" : "NEW", isCurrent,
                "Fine stripes, each coloured by the mix of bass, mids and highs at that instant: red for bass, " +
                "green for mids, blue for highs, as in Rekordbox. Breakdowns and drops stand out by colour, even across the room.",
                Legend(style, palette)),
            _ => new WaveformStyleOption(style, key, enabled, isCurrent ? "CURRENT" : null, isCurrent, "", []),
        };
    }

    public IReadOnlyList<WaveformLegendEntry> Legend(IWaveformStyleStrategy style, WaveformPalette palette) => style.Id switch
    {
        "three-band" => [Entry("Bass", palette.ThreeBandLow), Entry("Mids", palette.ThreeBandMid), Entry("Highs", palette.ThreeBandHigh)],
        "rgb" => [Entry("Bass", palette.RgbLow), Entry("Mids", palette.RgbMid), Entry("Highs", palette.RgbHigh)],
        _ => [],
    };

    private WaveformLegendEntry Entry(string label, Color colour) => new(label, new SolidColorBrush(colour));
}
