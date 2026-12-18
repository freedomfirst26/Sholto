using Avalonia.Media;
using Microsoft.Extensions.Options;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Theming;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Tests.WaveformStyles;

public class ThreeBandWaveformStrategyTests
{
    private const int Half = 64;
    private const int Kick = 100; // column of the synthetic kick

    private readonly IWaveformStyleStrategy _threeBand = new WaveformStylesFactory(Options.Create(new WaveformStyleOptions())).Create().ById("three-band");
    private readonly WaveformPalette _palette = new TestWaveformPalette().Create();
    private readonly BakedPixels _pixels = new();

    private WaveformPeaks Detail(byte[] low, byte[] mid, byte[] high) =>
        new([0f], [0f], [0f], [0f], [0f], 1024, 48000) { Detail = new WaveformDetail(low, mid, high, 320, 48000) };

    private byte[] Filled(int columns, byte value) => Enumerable.Repeat(value, columns).ToArray();

    /// <summary>Low is quiet (10) until a kick every 50 columns (255, decaying over ~6); mid constant 128, high 10.
    /// Columns 1..4 carry 255 in mid and high so each band's 99th-percentile reference is 255: mid sits at half its
    /// reference, high far below it. (Column 0 is a kick, so low reaches 255 often enough to set its own.)</summary>
    private WaveformPeaks KickDetail(int columns)
    {
        var low = new byte[columns];
        for (int c = 0; c < columns; c++)
            low[c] = (byte)Math.Max(10, Math.Round(255 * Math.Exp(-(c % 50) / 6.0)));
        var mid = Filled(columns, 128);
        var high = Filled(columns, 10);
        for (int c = 1; c <= 4; c++) { mid[c] = 255; high[c] = 255; }
        return Detail(low, mid, high);
    }

    private SKColor Row(SKImage tile, int x, int j) => _pixels.At(tile, x, Half - 1 - j);

    private int Outer(SKImage tile, int x)
    {
        int k = 0;
        while (k < Half && _pixels.At(tile, x, Half - 1 - k) != _palette.Background.ToSk()) k++;
        return k;
    }

    private SKColor Lerp(Color under, Color over, float a)
    {
        var u = under.ToSk();
        var o = over.ToSk();
        return new SKColor(
            (byte)Math.Round(u.Red + (o.Red - u.Red) * a),
            (byte)Math.Round(u.Green + (o.Green - u.Green) * a),
            (byte)Math.Round(u.Blue + (o.Blue - u.Blue) * a));
    }

    private bool InHull(IEnumerable<SKColor> colours, SKColor c)
    {
        var all = colours.ToList();
        bool Inside(Func<SKColor, byte> channel) => channel(c) >= all.Min(channel) - 1 && channel(c) <= all.Max(channel) + 1;
        return Inside(k => k.Red) && Inside(k => k.Green) && Inside(k => k.Blue);
    }

    private void AssertNear(SKColor expected, SKColor actual)
    {
        Assert.InRange(actual.Red, expected.Red - 1, expected.Red + 1);
        Assert.InRange(actual.Green, expected.Green - 1, expected.Green + 1);
        Assert.InRange(actual.Blue, expected.Blue - 1, expected.Blue + 1);
    }

    [Fact]
    public void A_kick_is_a_full_height_blue_front_on_the_hit_after_a_lower_amber_bed()
    {
        using var bake = _threeBand.BakeDeck(KickDetail(300), _palette, CancellationToken.None)!;
        var tile = bake.Tiles[0];

        int onset = Outer(tile, Kick);
        Assert.True(onset >= 0.9 * Half, $"onset {onset}");
        // The top row of a bar is anti-aliased (0c909e1); the row below it is the band's own colour.
        Assert.Equal(_palette.ThreeBandLow.ToSk(), Row(tile, Kick, onset - 2));

        int before = Outer(tile, Kick - 3);
        Assert.True(before <= 0.4 * Half, $"three columns before the hit is {before}");
        Assert.Equal(_palette.ThreeBandMid.ToSk(), Row(tile, Kick - 3, before - 2));
    }

    [Fact]
    public void Where_bass_is_taller_the_rows_between_are_blue_and_inside_the_mids_are_brown()
    {
        using var bake = _threeBand.BakeDeck(KickDetail(300), _palette, CancellationToken.None)!;
        var tile = bake.Tiles[0];
        int hl = Outer(tile, Kick);
        // Mid is 128 of its 255 reference, times the mid weight; the high bar is a single row.
        int hm = (int)Math.Round(Half * 0.55 * 128 / 255);
        Assert.True(hl > hm);
        // Edge rows are anti-aliased (0c909e1), so read one row clear of each edge.
        Assert.Equal(_palette.ThreeBandLow.ToSk(), Row(tile, Kick, hl - 2));
        Assert.Equal(_palette.ThreeBandLow.ToSk(), Row(tile, Kick, hm));
        Assert.Equal(_palette.ThreeBandLowMid.ToSk(), Row(tile, Kick, hm - 2));
        // Inside the high extent the brown is washed with white: 80%, scaled by the high bar's coverage of that row
        // (10 of its 255 reference at the 0.35 high weight is 0.88 of a row, anti-aliased since 0c909e1).
        float highCoverage = (float)(Half * 0.35 * 10 / 255);
        AssertNear(Lerp(_palette.ThreeBandLowMid, _palette.ThreeBandHigh, 0.8f * highCoverage), Row(tile, Kick, 0));
    }

    [Fact]
    public void Where_mid_is_taller_the_outer_rows_are_amber_and_a_high_past_both_is_pure_white()
    {
        int n = 120;
        var low = Filled(n, 20);
        var mid = Filled(n, 100);
        var high = Filled(n, 5);
        for (int c = 0; c < 3; c++) { low[c] = 255; mid[c] = 255; high[c] = 255; } // pin the references (99th percentile of 120 columns)
        // Column 50: tiny low and mid, big high, so the high bar passes both.
        low[50] = 5; mid[50] = 5; high[50] = 255;
        using var bake = _threeBand.BakeDeck(Detail(low, mid, high), _palette, CancellationToken.None)!;
        var tile = bake.Tiles[0];

        int outer = Outer(tile, 10);
        Assert.Equal(_palette.ThreeBandMid.ToSk(), Row(tile, 10, outer - 2));

        int pastBoth = Outer(tile, 50);
        Assert.Equal(_palette.ThreeBandHigh.ToSk(), Row(tile, 50, pastBoth - 2));
    }

    [Fact]
    public void Every_column_is_mirrored_about_the_centre_line()
    {
        using var bake = _threeBand.BakeDeck(KickDetail(300), _palette, CancellationToken.None)!;
        var tile = bake.Tiles[0];
        for (int x = 0; x < tile.Width; x += 7)
            for (int j = 1; j <= Half; j++)
                Assert.Equal(_pixels.At(tile, x, Half - j), _pixels.At(tile, x, Half - 1 + j));
    }

    [Fact]
    public void The_bake_is_tiled_at_4096_columns_and_128_high_and_covers_every_detail_column()
    {
        using var bake = _threeBand.BakeDeck(KickDetail(10000), _palette, CancellationToken.None)!;

        Assert.Equal(10000, bake.TotalColumns);
        Assert.Equal(4096, bake.TileWidth);
        Assert.Equal([4096, 4096, 1808], bake.Tiles.Select(t => t.Width));
        Assert.Equal(128, bake.Height);
    }

    [Fact]
    public void Without_detail_the_peaks_are_drawn_one_column_each_in_three_band_colours()
    {
        using var image = _threeBand.Bake(new TestWaveformPeaks().Create(), _palette, CancellationToken.None)!;
        var allowed = new HashSet<SKColor>
        {
            _palette.Background.ToSk(), _palette.ThreeBandLow.ToSk(), _palette.ThreeBandLowMid.ToSk(),
            _palette.ThreeBandMid.ToSk(), _palette.ThreeBandHigh.ToSk(),
            Lerp(_palette.ThreeBandLow, _palette.ThreeBandHigh, 0.8f), Lerp(_palette.ThreeBandMid, _palette.ThreeBandHigh, 0.8f),
            Lerp(_palette.ThreeBandLowMid, _palette.ThreeBandHigh, 0.8f),
        };
        Assert.Equal(new TestWaveformPeaks().Create().Min.Length, image.Width);
        using var bmp = SKBitmap.FromImage(image);
        var seen = new HashSet<SKColor>();
        for (int y = 0; y < bmp.Height; y += 3)
            for (int x = 0; x < bmp.Width; x += 5) seen.Add(bmp.GetPixel(x, y));
        Assert.Contains(_palette.ThreeBandLow.ToSk(), seen);
        // Bar tops are anti-aliased (0c909e1): a blend of two layers, so every channel stays inside the palette's range.
        Assert.All(seen, c => Assert.True(InHull(allowed, c), $"{c} is outside the palette"));
    }

    [Fact]
    public void Peaks_without_bands_draw_one_blue_bar()
    {
        using var image = _threeBand.Bake(new TestWaveformPeaks().CreateWithoutBands(), _palette, CancellationToken.None)!;
        using var bmp = SKBitmap.FromImage(image);
        var seen = new HashSet<SKColor>();
        for (int y = 0; y < bmp.Height; y++)
            for (int x = 0; x < bmp.Width; x++) seen.Add(bmp.GetPixel(x, y));
        // The bar's top row is anti-aliased (0c909e1): a blend of the background and the bass colour, nothing else.
        Assert.Contains(_palette.Background.ToSk(), seen);
        Assert.Contains(_palette.ThreeBandLow.ToSk(), seen);
        Assert.All(seen, c => Assert.True(InHull([_palette.Background.ToSk(), _palette.ThreeBandLow.ToSk()], c), $"{c} is not a blend"));
    }

    [Fact]
    public void A_cancelled_bake_returns_null()
    {
        var cancelled = new CancellationToken(canceled: true);
        Assert.Null(_threeBand.Bake(new TestWaveformPeaks().Create(), _palette, cancelled));
        Assert.Null(_threeBand.BakeDeck(KickDetail(300), _palette, cancelled));
    }

    [Fact]
    public void Only_the_background_and_the_four_three_band_colours_force_a_rebake()
    {
        var p = _palette;
        Assert.True(_threeBand.BakesSameColours(p, p with { Marker = Colors.Pink, Low = Colors.Pink, Mid = Colors.Pink, High = Colors.Pink, RgbLow = Colors.Pink }));
        Assert.False(_threeBand.BakesSameColours(p, p with { Background = Colors.Pink }));
        Assert.False(_threeBand.BakesSameColours(p, p with { ThreeBandLow = Colors.Pink }));
        Assert.False(_threeBand.BakesSameColours(p, p with { ThreeBandLowMid = Colors.Pink }));
        Assert.False(_threeBand.BakesSameColours(p, p with { ThreeBandMid = Colors.Pink }));
        Assert.False(_threeBand.BakesSameColours(p, p with { ThreeBandHigh = Colors.Pink }));
    }
}
