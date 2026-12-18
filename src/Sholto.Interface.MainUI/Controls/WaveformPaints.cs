using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>
/// Render-thread paint cache owned by one <see cref="WaveformControl"/>. Paints are
/// created lazily, once per thread, then re-used and mutated rather than allocated
/// per frame — at 60 Hz x 2 decks a per-frame <c>new SKPaint</c> was a real GC source.
/// Per-thread (not per-operation) because we have not shown that Avalonia never
/// renders two operations for one control at once.
/// </summary>
public sealed class WaveformPaints
{
    private readonly ThreadLocal<SKPaint> _blit = new(() => new SKPaint { FilterQuality = SKFilterQuality.Low });
    // Medium = bilinear plus mipmaps: for a bake with several columns per logical pixel (the RGB detail), so a thin kick front is averaged instead of skipped.
    private readonly ThreadLocal<SKPaint> _blitMinify = new(() => new SKPaint { FilterQuality = SKFilterQuality.Medium });
    // None = nearest, no mipmaps: at about one bake column per device pixel every column keeps its hard edge.
    private readonly ThreadLocal<SKPaint> _blitNearest = new(() => new SKPaint { FilterQuality = SKFilterQuality.None });
    private readonly ThreadLocal<SKPaint> _head = new(() => new SKPaint { StrokeWidth = 3, IsAntialias = false });
    private readonly ThreadLocal<SKPaint> _headHalo = new(() => new SKPaint { StrokeWidth = 5, IsAntialias = false });
    private readonly ThreadLocal<SKPaint> _gain = new(() => new SKPaint { StrokeWidth = 1, IsAntialias = false });
    private readonly ThreadLocal<SKPaint> _db = new(() => new SKPaint { StrokeWidth = 2, IsAntialias = false });
    private readonly ThreadLocal<SKPaint> _glow = new(() => new SKPaint { IsAntialias = false });
    private readonly ThreadLocal<SKPaint> _beatTick = new(() => new SKPaint { StrokeWidth = 1, IsAntialias = false });
    private readonly ThreadLocal<SKPaint> _loop = new(() => new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = false });
    private readonly ThreadLocal<SKPaint> _vocal = new(() => new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = false });
    private readonly ThreadLocal<SKPaint> _marker = new(() => new SKPaint { IsAntialias = false });

    // Vocal-clash overlay: a solid fill, a stroke (dash set per use), the flag path, and one cached hatch paint per kind.
    private readonly ThreadLocal<SKPaint> _clashSolid = new(() => new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = false });
    private readonly ThreadLocal<SKPaint> _clashOutline = new(() => new SKPaint { Style = SKPaintStyle.Stroke, IsAntialias = false });
    private readonly ThreadLocal<SKPath> _clashFlag = new(() => new SKPath());
    private readonly ThreadLocal<SKPathEffect> _clashDash = new(() => SKPathEffect.CreateDash([6f, 4f], 0));
    private readonly ThreadLocal<HatchPaint> _hatchThick = new(() => new HatchPaint());
    private readonly ThreadLocal<HatchPaint> _hatchThin = new(() => new HatchPaint());

    public SKPaint ClashSolid => _clashSolid.Value!;
    public SKPaint ClashOutline => _clashOutline.Value!;
    public SKPath ClashFlag => _clashFlag.Value!;
    public SKPathEffect ClashDash => _clashDash.Value!;

    /// <summary>A 45 degree hatch paint: stripes <paramref name="stripe"/> px wide every 14 px, in <paramref name="colour"/> at <paramref name="alpha"/>. Rebuilt only when the colour changes.</summary>
    public SKPaint ClashHatch(SKColor colour, byte alpha, int stripe) =>
        (stripe >= 5 ? _hatchThick : _hatchThin).Value!.For(colour.WithAlpha(alpha), stripe);

    /// <summary>One hatch paint and the colour its tile shader was built for.</summary>
    private sealed class HatchPaint
    {
        private const int Period = 14;
        private readonly SKPaint _paint = new() { Style = SKPaintStyle.Fill, IsAntialias = false };
        private SKColor _colour;
        private bool _built;

        public SKPaint For(SKColor colour, int stripe)
        {
            if (_built && colour == _colour) return _paint;
            using var tile = new SKBitmap(Period, Period);
            for (var y = 0; y < Period; y++)
                for (var x = 0; x < Period; x++)
                    tile.SetPixel(x, y, (x + y) % Period < stripe ? colour : SKColors.Transparent);
            _paint.Shader?.Dispose();
            _paint.Shader = SKShader.CreateBitmap(tile, SKShaderTileMode.Repeat, SKShaderTileMode.Repeat);
            _colour = colour;
            _built = true;
            return _paint;
        }
    }

    public SKPaint Blit => _blit.Value!;
    public SKPaint BlitMinify => _blitMinify.Value!;
    public SKPaint BlitNearest => _blitNearest.Value!;
    public SKPaint Head => _head.Value!;
    public SKPaint HeadHalo => _headHalo.Value!;
    public SKPaint Gain => _gain.Value!;
    public SKPaint Db => _db.Value!;
    public SKPaint Glow => _glow.Value!;
    public SKPaint BeatTick => _beatTick.Value!;
    public SKPaint Loop => _loop.Value!;
    public SKPaint Vocal => _vocal.Value!;
    public SKPaint Marker => _marker.Value!;
}
