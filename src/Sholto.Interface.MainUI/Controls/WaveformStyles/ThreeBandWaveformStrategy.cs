using System.Diagnostics;
using Sholto.Interface.MainUI.Theming;
using SkiaSharp;
using Sholto.Data;

namespace Sholto.Interface.MainUI.Controls.WaveformStyles;

/// <summary>Rekordbox "3Band": every 150-a-second detail column is a 1 px bar mirrored about the centre line, and
/// the bands are NOT stacked: each is measured from the axis. Whichever of low and mid is taller sets the outer
/// colour (blue for bass, amber for mids), the part both cover is brown, and the highs are drawn last on top: pure
/// white where they reach past both, an 80% white wash over whatever is under them where they do not. A kick is
/// therefore a blue triangle with a vertical front on an amber/brown body, which is what you pin the beat grid to.
///
/// Geometry: columns are edge to edge, no gate, no smoothing, no attack/release, nothing below 1 px. Each band is
/// divided by its own track reference (a high percentile of its bytes, <see cref="IDetailBandCalibrator"/>) and
/// scaled by a height weight from <see cref="WaveformStyleOptions"/>. The colours are Rekordbox's own, fixed in the
/// palette rather than taken from the theme's band colours. Pixels are written straight into the tile, not drawn.
///
/// Without detail (the minimap, or an analysis not yet filled in) the same layering is drawn from the peaks, one
/// column per peak column.</summary>
public sealed class ThreeBandWaveformStrategy(
    IWaveformBandScaler bandScaler,
    IDetailBandCalibrator calibrator,
    IWaveformBakeFactory bakes,
    WaveformStyleOptions options) : IWaveformStyleStrategy
{
    // Strip height when the caller gives none (the minimap strip, the preview); a deck bakes at its device-pixel height.
    private const int BakedHeight = 128;
    // Detail columns per baked tile; one image of a 6-minute track would be ~54,000 columns wide.
    private const int TileColumns = 4096;

    private readonly IWaveformBandScaler _bandScaler = bandScaler;
    private readonly IDetailBandCalibrator _calibrator = calibrator;
    private readonly IWaveformBakeFactory _bakes = bakes;
    private readonly WaveformStyleOptions _options = options;

    public string Id => "three-band";

    public string DisplayName => "3-BAND";

    public bool BakesSameColours(WaveformPalette baked, WaveformPalette next) =>
        (baked.Background, baked.ThreeBandLow, baked.ThreeBandLowMid, baked.ThreeBandMid, baked.ThreeBandHigh)
        == (next.Background, next.ThreeBandLow, next.ThreeBandLowMid, next.ThreeBandMid, next.ThreeBandHigh);

    public WaveformBake? BakeDeck(WaveformPeaks peaks, WaveformPalette palette, CancellationToken ct, int pixelHeight = 0)
    {
        int height = pixelHeight >= 2 ? pixelHeight & ~1 : BakedHeight;
        if (peaks.Detail is not { Columns: > 0 } detail)
            return _bakes.Single(BakeStrip(peaks, palette, height, ct));

        int total = detail.Columns;
        float percentile = _options.ThreeBandCalibrationPercentile;
        var low = Levels(detail.Low, _calibrator.Reference(detail.Low, percentile));
        var mid = Levels(detail.Mid, _calibrator.Reference(detail.Mid, percentile));
        var high = Levels(detail.High, _calibrator.Reference(detail.High, percentile));
        var look = new Look(palette, _options.ThreeBandHighOverlayAlpha);

        int tileCount = (total + TileColumns - 1) / TileColumns;
        var tiles = new List<SKImage>(tileCount);
        var clock = new Stopwatch();
        for (int t = 0; t < tileCount; t++)
        {
            int start = t * TileColumns;
            clock.Restart();
            var tile = Render(low, mid, high, start, Math.Min(TileColumns, total - start), height, look, ct);
            clock.Stop();
            Debug.WriteLine($"3-BAND bake: tile {t} ({Math.Min(TileColumns, total - start)} cols x {height} rows) in {clock.Elapsed.TotalMilliseconds:F1} ms");
            if (tile is null)
            {
                foreach (var done in tiles) done.Dispose();
                return null;
            }
            tiles.Add(tile);
        }
        return new WaveformBake([.. tiles], TileColumns, total);
    }

    public SKImage? Bake(WaveformPeaks peaks, WaveformPalette palette, CancellationToken ct) =>
        BakeStrip(peaks, palette, BakedHeight, ct);

    private SKImage? BakeStrip(WaveformPeaks peaks, WaveformPalette palette, int height, CancellationToken ct)
    {
        int width = peaks.Min.Length;
        if (width == 0) return null;

        var low = new float[width];
        var mid = new float[width];
        var high = new float[width];
        if (peaks.Low.Length == width)
        {
            var scaling = _bandScaler.Calibrate(peaks.Low, peaks.Mid, peaks.High, _options.ThreeBandCalibrationPercentile);
            for (int x = 0; x < width; x++)
                (low[x], mid[x], high[x]) = scaling.NormalizeAbsolute(peaks.Low[x], peaks.Mid[x], peaks.High[x]);
        }
        else
        {
            // No band data: the broadband amplitude as one bass-coloured bar.
            float loudest = 1e-3f;
            for (int x = 0; x < width; x++) loudest = MathF.Max(loudest, Amplitude(peaks, x));
            for (int x = 0; x < width; x++) low[x] = Amplitude(peaks, x) / loudest;
        }
        return Render(low, mid, high, 0, width, height, new Look(palette, _options.ThreeBandHighOverlayAlpha), ct);
    }

    private float Amplitude(WaveformPeaks peaks, int x) =>
        MathF.Max(MathF.Abs(peaks.Max[x]), MathF.Abs(peaks.Min[x]));

    private float[] Levels(byte[] band, float reference)
    {
        var levels = new float[band.Length];
        for (int i = 0; i < band.Length; i++) levels[i] = band[i] / reference;
        return levels;
    }

    private float Rows(float level, float weight, int half) =>
        half * Math.Clamp(weight * level, 0f, 1f);

    /// <summary>One tile of <paramref name="width"/> columns from <paramref name="start"/>, <paramref name="height"/> device
    /// rows tall, or null if cancelled. The levels are each band's column value over its reference; the height weights
    /// are applied here. Each band's top edge is anti-aliased vertically only: the row it ends in gets coverage equal to
    /// the fractional part of the height, composited in layer order (outer band, the low/mid overlap, then the highs).
    /// Columns stay hard-edged.</summary>
    private SKImage? Render(float[] low, float[] mid, float[] high, int start, int width, int height, Look look, CancellationToken ct)
    {
        int half = height / 2;
        var px = new byte[width * height * 4];
        for (int i = 0; i < px.Length; i += 4) look.BackgroundBytes.CopyTo(px, i);
        var acc = new float[4];

        for (int x = 0; x < width; x++)
        {
            if (ct.IsCancellationRequested) return null;
            int c = start + x;
            float hl = Rows(low[c], _options.ThreeBandLowHeightWeight, half);
            float hm = Rows(mid[c], _options.ThreeBandMidHeightWeight, half);
            float hh = Rows(high[c], _options.ThreeBandHighHeightWeight, half);

            float outer = Math.Max(hl, hm), inner = Math.Min(hl, hm);
            float[] outerColour = hl > hm ? look.Low : look.Mid;
            int rows = Math.Min(half, (int)MathF.Ceiling(Math.Max(outer, hh)));
            for (int j = 0; j < rows; j++)
            {
                float cOuter = Math.Clamp(outer - j, 0f, 1f);
                float cInner = Math.Clamp(inner - j, 0f, 1f);
                float cHigh = Math.Clamp(hh - j, 0f, 1f);
                Array.Copy(look.Background, acc, 4);
                Over(acc, outerColour, cOuter);
                Over(acc, look.LowMid, cInner);
                Over(acc, look.High, cHigh * (cOuter * look.HighAlpha + (1f - cOuter)));
                var colour = new byte[]
                {
                    (byte)MathF.Round(acc[0]), (byte)MathF.Round(acc[1]), (byte)MathF.Round(acc[2]), (byte)MathF.Round(acc[3]),
                };
                colour.CopyTo(px, ((half - 1 - j) * width + x) * 4);
                colour.CopyTo(px, ((half + j) * width + x) * 4);
            }
        }
        return SKImage.FromPixelCopy(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul), px, width * 4);
    }

    /// <summary>Premultiplied source-over of <paramref name="src"/> at <paramref name="coverage"/> onto <paramref name="dst"/>.</summary>
    private void Over(float[] dst, float[] src, float coverage)
    {
        if (coverage <= 0f) return;
        float inv = 1f - src[3] * coverage / 255f;
        for (int k = 0; k < 4; k++) dst[k] = src[k] * coverage + dst[k] * inv;
    }

    /// <summary>The bake's colours as premultiplied RGBA floats (0..255).</summary>
    private sealed class Look
    {
        public Look(WaveformPalette palette, float highAlpha)
        {
            Background = Pixel(palette.Background.ToSk());
            BackgroundBytes = [.. Background.Select(v => (byte)MathF.Round(v))];
            Low = Pixel(palette.ThreeBandLow.ToSk());
            LowMid = Pixel(palette.ThreeBandLowMid.ToSk());
            Mid = Pixel(palette.ThreeBandMid.ToSk());
            High = Pixel(palette.ThreeBandHigh.ToSk());
            HighAlpha = highAlpha;
        }

        public float[] Background { get; }
        public byte[] BackgroundBytes { get; }
        public float[] Low { get; }
        public float[] LowMid { get; }
        public float[] Mid { get; }
        public float[] High { get; }
        public float HighAlpha { get; }

        private float[] Pixel(SKColor c) =>
        [
            c.Red * c.Alpha / 255f,
            c.Green * c.Alpha / 255f,
            c.Blue * c.Alpha / 255f,
            c.Alpha,
        ];
    }
}
