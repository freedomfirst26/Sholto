using Sholto.Data;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>Draws the vocal-clash warning over a deck's waveform: a hatched band with solid edge bars, a start flag and a red vocal lane for a live clash; a thin hatch with a dashed outline for a potential one (a vocal is muted); and a pulsing frame while the clash is under way. Uses the control's paint cache; allocates nothing per frame once warm.</summary>
internal sealed class WaveformClashPainter(WaveformPaints paints)
{
    private const float EdgeBarH = 5f;
    private const float FlagHalfW = 7f;
    private const float FlagH = 14f;
    private const float LaneH = 10f;
    private const float FrameW = 4f;
    private const double PulseHz = 2.0;
    private const double PulseLow = 0.25;
    private const byte LiveStripeAlpha = 0x60;
    private const byte PotentialStripeAlpha = 0x38;
    private const float LaneLighten = 0.45f;

    private readonly WaveformPaints _paints = paints;

    /// <summary>x = (seconds - centreSec) * pxPerSec + width / 2, the same mapping as the vocal lane.</summary>
    public void Draw(SKCanvas canvas, in WaveformClashLayer layer, (double Start, double End)[]? regions, float width, float height, double centreSec, double pxPerSec)
    {
        if (layer.Spans is { Length: > 0 } spans)
        {
            foreach (var span in spans)
            {
                var x0 = (float)((span.StartSec - centreSec) * pxPerSec) + width / 2f;
                var x1 = (float)((span.EndSec - centreSec) * pxPerSec) + width / 2f;
                if (x1 <= 0 || x0 >= width) continue;
                var cx0 = Math.Max(0, x0);
                var cx1 = Math.Min(width, x1);
                if (span.Live) DrawLive(canvas, layer.Colour, regions, span, x0, cx0, cx1, width, height, centreSec, pxPerSec);
                else DrawPotential(canvas, layer.Colour, regions, span, cx0, cx1, width, height, centreSec, pxPerSec);
            }
        }

        if (layer.Now) DrawNowFrame(canvas, layer, width, height);
    }

    private void DrawLive(SKCanvas canvas, SKColor colour, (double Start, double End)[]? regions, VocalClashSpan span, float x0, float cx0, float cx1, float width, float height, double centreSec, double pxPerSec)
    {
        canvas.DrawRect(cx0, 0, cx1 - cx0, height, _paints.ClashHatch(colour, LiveStripeAlpha, 7));
        var solid = _paints.ClashSolid;
        solid.Color = colour;
        canvas.DrawRect(cx0, 0, cx1 - cx0, EdgeBarH, solid);
        canvas.DrawRect(cx0, height - EdgeBarH, cx1 - cx0, EdgeBarH, solid);
        DrawLane(canvas, colour, regions, span, width, height, centreSec, pxPerSec);

        if (x0 >= 0 && x0 < width)
        {
            var flag = _paints.ClashFlag;
            flag.Reset();
            flag.MoveTo(x0 - FlagHalfW, 0);
            flag.LineTo(x0 + FlagHalfW, 0);
            flag.LineTo(x0, FlagH);
            flag.Close();
            solid.Color = colour;
            canvas.DrawPath(flag, solid);
            var edge = _paints.ClashOutline;
            edge.PathEffect = null;
            edge.StrokeWidth = 1;
            edge.Color = SKColors.Black;
            canvas.DrawPath(flag, edge);
        }
    }

    private void DrawPotential(SKCanvas canvas, SKColor colour, (double Start, double End)[]? regions, VocalClashSpan span, float cx0, float cx1, float width, float height, double centreSec, double pxPerSec)
    {
        canvas.DrawRect(cx0, 0, cx1 - cx0, height, _paints.ClashHatch(colour, PotentialStripeAlpha, 3));
        var outline = _paints.ClashOutline;
        outline.PathEffect = _paints.ClashDash;
        outline.StrokeWidth = 2;
        outline.Color = colour;
        canvas.DrawRect(cx0 + 1, 1, Math.Max(0, cx1 - cx0 - 2), height - 2, outline);
        DrawLane(canvas, Lighten(colour), regions, span, width, height, centreSec, pxPerSec);
    }

    /// <summary>The vocal lane inside the span: the green 6 px bar becomes a taller bar in the clash colour.</summary>
    private void DrawLane(SKCanvas canvas, SKColor colour, (double Start, double End)[]? regions, VocalClashSpan span, float width, float height, double centreSec, double pxPerSec)
    {
        if (regions is null) return;
        var paint = _paints.ClashSolid;
        paint.Color = colour;
        var y = (height - LaneH) / 2f;
        foreach (var (rs, re) in regions)
        {
            var s = Math.Max(rs, span.StartSec);
            var e = Math.Min(re, span.EndSec);
            if (e <= s) continue;
            var lx0 = Math.Max(0f, (float)((s - centreSec) * pxPerSec) + width / 2f);
            var lx1 = Math.Min(width, (float)((e - centreSec) * pxPerSec) + width / 2f);
            if (lx1 > lx0) canvas.DrawRect(lx0, y, lx1 - lx0, LaneH, paint);
        }
    }

    private void DrawNowFrame(SKCanvas canvas, in WaveformClashLayer layer, float width, float height)
    {
        var phase = 0.5 + 0.5 * Math.Cos(2 * Math.PI * PulseHz * layer.PulseSec);
        var alpha = (byte)(255 * (PulseLow + (1 - PulseLow) * phase));
        var frame = _paints.ClashOutline;
        frame.PathEffect = null;
        frame.StrokeWidth = FrameW;
        frame.Color = layer.Colour.WithAlpha(alpha);
        canvas.DrawRect(FrameW / 2f, FrameW / 2f, width - FrameW, height - FrameW, frame);
    }

    private SKColor Lighten(SKColor c) => new(
        (byte)(c.Red + (255 - c.Red) * LaneLighten), (byte)(c.Green + (255 - c.Green) * LaneLighten), (byte)(c.Blue + (255 - c.Blue) * LaneLighten), c.Alpha);
}
