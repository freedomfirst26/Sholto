using Microsoft.Extensions.Options;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Theming;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Tests.WaveformStyles;

public class RgbDetailBakeTests
{
    private const int KickEvery = 75; // columns: half a second at 150 a second
    private const int MidY = 64;

    private readonly IWaveformStyleStrategy _rgb = new WaveformStylesFactory(Options.Create(new WaveformStyleOptions())).Create().ById("rgb");
    private readonly WaveformPalette _palette = new TestWaveformPalette().Create();
    private readonly BakedPixels _pixels = new();

    /// <summary>Low-band kicks every 75 columns: full level on the hit, decaying over ~10 columns; no mid or high.</summary>
    private WaveformPeaks KickDetail(int columns)
    {
        var low = new byte[columns];
        var mid = new byte[columns];
        var high = new byte[columns];
        for (int c = 0; c < columns; c++)
        {
            int j = c % KickEvery;
            low[c] = (byte)Math.Round(255 * Math.Exp(-j / 6.0));
        }
        return new WaveformPeaks([0f], [0f], [0f], [0f], [0f], 1024, 48000)
        {
            Detail = new WaveformDetail(low, mid, high, 320, 48000),
        };
    }

    private int Height(SKImage tile, int x)
    {
        var mask = _pixels.Coverage(tile, _palette.Background.ToSk());
        int count = 0;
        for (int y = 0; y < tile.Height; y++)
            if (mask[y * tile.Width + x]) count++;
        return count;
    }

    [Fact]
    public void A_kick_is_a_full_height_red_front_on_the_hit_after_a_quiet_bed()
    {
        using var bake = _rgb.BakeDeck(KickDetail(300), _palette, CancellationToken.None)!;
        var tile = bake.Tiles[0];

        int onset = Height(tile, KickEvery);
        int localMax = Enumerable.Range(KickEvery, 6).Max(x => Height(tile, x));
        Assert.True(onset >= 0.9 * localMax, $"onset {onset} of local max {localMax}");
        Assert.True(Height(tile, KickEvery - 3) <= 0.4 * localMax, "three columns before the hit is already tall");

        var kick = _pixels.At(tile, KickEvery, MidY);
        Assert.True(kick.Red > kick.Green && kick.Red > kick.Blue, $"kick {kick}");
    }

    [Fact]
    public void The_bake_is_tiled_at_4096_columns_and_covers_every_detail_column()
    {
        using var bake = _rgb.BakeDeck(KickDetail(10000), _palette, CancellationToken.None)!;

        Assert.Equal(10000, bake.TotalColumns);
        Assert.Equal(4096, bake.TileWidth);
        Assert.Equal([4096, 4096, 1808], bake.Tiles.Select(t => t.Width));
    }

    [Fact]
    public void Without_detail_the_bake_is_the_peaks_bake_in_one_tile()
    {
        var peaks = new WaveformPeaks([-.5f, -.5f], [.5f, .5f], [1f, 1f], [.1f, .1f], [.1f, .1f], 1024, 48000);

        using var bake = _rgb.BakeDeck(peaks, _palette, CancellationToken.None)!;

        Assert.Single(bake.Tiles);
        Assert.Equal(2, bake.TotalColumns);
    }

    [Fact]
    public void A_cancelled_detail_bake_returns_null() =>
        Assert.Null(_rgb.BakeDeck(KickDetail(300), _palette, new CancellationToken(canceled: true)));
}
