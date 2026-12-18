using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Threading;

namespace Sholto.Interface.MainUI.Controls.PhaseMeter;

/// <summary>
/// The phase meter: a bar counter for each deck (the current beat is filled, the downbeat block is wider) either side of an
/// offset gauge whose marker shows how far apart the two decks' beats are. The marker's shape says how bad it is before its colour
/// does: a circle when in time, a triangle pointing at the deck that is ahead when off, the same triangle plus a bar when far off.
/// The drawn offset is eased over time so audio-buffer jitter does not make the marker flicker between shapes.
/// Plain <see cref="DrawingContext"/> primitives; every brush is a styled property bound to a theme resource.
/// </summary>
public sealed class PhaseMeterControl : Control
{
    private const double MeterWidth = 360, MeterHeight = 28;
    private const double Deck1CounterEnd = 72, Deck2CounterStart = 288;
    private const double DownbeatBlockWidth = 18, BeatBlockWidth = 14, BlockHeight = 14, BlockGap = 4, BlockRadius = 2;
    private const double GaugeCentre = 180, GaugeHalfWidth = 96, GaugeTrackHeight = 4, TickWidth = 1, TickHeight = 20;
    private const double BandHeight = 8, MarkerSize = 12, ErrorBarHeight = 2;
    /// <summary>Ease time constant, about the same as 0.35 per 16 ms frame; time-based so a long gap between renders lands on the target.</summary>
    private const double EaseSeconds = 0.038;
    private const double SnapBeats = 1.0;
    private const double SettledBeats = 0.0005;
    private const double InactiveOpacity = 0.35;
    private const double DefaultMsPerBeat = 468.75;
    private const double MinBeatsForTempo = 0.002;

    public static readonly StyledProperty<int> Deck1BeatInBarProperty = AvaloniaProperty.Register<PhaseMeterControl, int>(nameof(Deck1BeatInBar));
    public static readonly StyledProperty<int> Deck1BeatsPerBarProperty = AvaloniaProperty.Register<PhaseMeterControl, int>(nameof(Deck1BeatsPerBar), 4);
    public static readonly StyledProperty<int> Deck2BeatInBarProperty = AvaloniaProperty.Register<PhaseMeterControl, int>(nameof(Deck2BeatInBar));
    public static readonly StyledProperty<int> Deck2BeatsPerBarProperty = AvaloniaProperty.Register<PhaseMeterControl, int>(nameof(Deck2BeatsPerBar), 4);
    public static readonly StyledProperty<bool> HasOffsetProperty = AvaloniaProperty.Register<PhaseMeterControl, bool>(nameof(HasOffset));
    public static readonly StyledProperty<double> OffsetBeatsProperty = AvaloniaProperty.Register<PhaseMeterControl, double>(nameof(OffsetBeats));
    public static readonly StyledProperty<double> OffsetMsProperty = AvaloniaProperty.Register<PhaseMeterControl, double>(nameof(OffsetMs));
    /// <summary>The magnet holds the decks: the marker is a green circle whatever the offset.</summary>
    public static readonly StyledProperty<bool> LockedProperty = AvaloniaProperty.Register<PhaseMeterControl, bool>(nameof(Locked));
    /// <summary>Inside this many milliseconds the marker is a green circle.</summary>
    public static readonly StyledProperty<double> TightMsProperty = AvaloniaProperty.Register<PhaseMeterControl, double>(nameof(TightMs), 10);
    /// <summary>Past this many milliseconds the marker turns red and gets a bar.</summary>
    public static readonly StyledProperty<double> LooseMsProperty = AvaloniaProperty.Register<PhaseMeterControl, double>(nameof(LooseMs), 30);

    public static readonly StyledProperty<IBrush?> Deck1BrushProperty = AvaloniaProperty.Register<PhaseMeterControl, IBrush?>(nameof(Deck1Brush));
    public static readonly StyledProperty<IBrush?> Deck2BrushProperty = AvaloniaProperty.Register<PhaseMeterControl, IBrush?>(nameof(Deck2Brush));
    public static readonly StyledProperty<IBrush?> OkBrushProperty = AvaloniaProperty.Register<PhaseMeterControl, IBrush?>(nameof(OkBrush));
    public static readonly StyledProperty<IBrush?> OkTintBrushProperty = AvaloniaProperty.Register<PhaseMeterControl, IBrush?>(nameof(OkTintBrush));
    public static readonly StyledProperty<IBrush?> WarnBrushProperty = AvaloniaProperty.Register<PhaseMeterControl, IBrush?>(nameof(WarnBrush));
    public static readonly StyledProperty<IBrush?> ErrorBrushProperty = AvaloniaProperty.Register<PhaseMeterControl, IBrush?>(nameof(ErrorBrush));
    public static readonly StyledProperty<IBrush?> TrackBrushProperty = AvaloniaProperty.Register<PhaseMeterControl, IBrush?>(nameof(TrackBrush));
    public static readonly StyledProperty<IBrush?> TickBrushProperty = AvaloniaProperty.Register<PhaseMeterControl, IBrush?>(nameof(TickBrush));

    /// <summary>The gauge's full scale: half a bar, in beats.</summary>
    private double MaxOffsetBeats => Math.Max(Deck1BeatsPerBar, 1) / 2.0;

    private double _shownBeats;
    private double _shownMs;
    private double _msPerBeat = DefaultMsPerBeat;
    private bool _hadOffset;
    private long _lastRenderTicks;

    // Avalonia registers the properties' render effect here (forced static).
    static PhaseMeterControl()
    {
        AffectsRender<PhaseMeterControl>(
            Deck1BeatInBarProperty, Deck1BeatsPerBarProperty, Deck2BeatInBarProperty, Deck2BeatsPerBarProperty,
            HasOffsetProperty, LockedProperty, OffsetBeatsProperty, OffsetMsProperty, TightMsProperty, LooseMsProperty,
            Deck1BrushProperty, Deck2BrushProperty, OkBrushProperty, OkTintBrushProperty, WarnBrushProperty,
            ErrorBrushProperty, TrackBrushProperty, TickBrushProperty);
    }

    public int Deck1BeatInBar { get => GetValue(Deck1BeatInBarProperty); set => SetValue(Deck1BeatInBarProperty, value); }
    public int Deck1BeatsPerBar { get => GetValue(Deck1BeatsPerBarProperty); set => SetValue(Deck1BeatsPerBarProperty, value); }
    public int Deck2BeatInBar { get => GetValue(Deck2BeatInBarProperty); set => SetValue(Deck2BeatInBarProperty, value); }
    public int Deck2BeatsPerBar { get => GetValue(Deck2BeatsPerBarProperty); set => SetValue(Deck2BeatsPerBarProperty, value); }
    public bool HasOffset { get => GetValue(HasOffsetProperty); set => SetValue(HasOffsetProperty, value); }
    public bool Locked { get => GetValue(LockedProperty); set => SetValue(LockedProperty, value); }
    public double OffsetBeats { get => GetValue(OffsetBeatsProperty); set => SetValue(OffsetBeatsProperty, value); }
    public double OffsetMs { get => GetValue(OffsetMsProperty); set => SetValue(OffsetMsProperty, value); }
    public double TightMs { get => GetValue(TightMsProperty); set => SetValue(TightMsProperty, value); }
    public double LooseMs { get => GetValue(LooseMsProperty); set => SetValue(LooseMsProperty, value); }
    public IBrush? Deck1Brush { get => GetValue(Deck1BrushProperty); set => SetValue(Deck1BrushProperty, value); }
    public IBrush? Deck2Brush { get => GetValue(Deck2BrushProperty); set => SetValue(Deck2BrushProperty, value); }
    public IBrush? OkBrush { get => GetValue(OkBrushProperty); set => SetValue(OkBrushProperty, value); }
    public IBrush? OkTintBrush { get => GetValue(OkTintBrushProperty); set => SetValue(OkTintBrushProperty, value); }
    public IBrush? WarnBrush { get => GetValue(WarnBrushProperty); set => SetValue(WarnBrushProperty, value); }
    public IBrush? ErrorBrush { get => GetValue(ErrorBrushProperty); set => SetValue(ErrorBrushProperty, value); }
    public IBrush? TrackBrush { get => GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }
    public IBrush? TickBrush { get => GetValue(TickBrushProperty); set => SetValue(TickBrushProperty, value); }

    protected override Size MeasureOverride(Size availableSize) => new(MeterWidth, MeterHeight);

    public override void Render(DrawingContext ctx)
    {
        double originX = Math.Max(0, (Bounds.Width - MeterWidth) / 2);
        using var shift = ctx.PushTransform(Matrix.CreateTranslation(originX, 0));

        var track = TrackBrush;
        var pen = track is null ? null : new ImmutablePen(track.ToImmutable(), 1);
        DrawCounter(ctx, Deck1BeatInBar, Deck1BeatsPerBar, Deck1CounterEnd - CounterWidth(Deck1BeatsPerBar), Deck1Brush, pen);
        DrawCounter(ctx, Deck2BeatInBar, Deck2BeatsPerBar, Deck2CounterStart, Deck2Brush, pen);
        DrawGauge(ctx);
    }

    private double CounterWidth(int beats)
    {
        int n = Math.Max(beats, 1);
        return DownbeatBlockWidth + (n - 1) * (BeatBlockWidth + BlockGap);
    }

    private void DrawCounter(DrawingContext ctx, int beatInBar, int beatsPerBar, double x, IBrush? lit, IPen? unlitPen)
    {
        bool hasGrid = beatInBar > 0;
        using var fade = hasGrid ? default : ctx.PushOpacity(InactiveOpacity);
        double y = (MeterHeight - BlockHeight) / 2;
        for (int beat = 1; beat <= Math.Max(beatsPerBar, 1); beat++)
        {
            double width = beat == 1 ? DownbeatBlockWidth : BeatBlockWidth;
            var rect = new RoundedRect(new Rect(x, y, width, BlockHeight), BlockRadius);
            ctx.DrawRectangle(beat == beatInBar ? lit : null, beat == beatInBar ? null : unlitPen, rect);
            x += width + BlockGap;
        }
    }

    private void DrawGauge(DrawingContext ctx)
    {
        bool has = HasOffset;
        double target = OffsetBeats;
        long nowTicks = System.Diagnostics.Stopwatch.GetTimestamp();
        double elapsed = _lastRenderTicks == 0 ? 1 : (nowTicks - _lastRenderTicks) / (double)System.Diagnostics.Stopwatch.Frequency;
        _lastRenderTicks = nowTicks;
        if (has && Math.Abs(target) > MinBeatsForTempo) _msPerBeat = Math.Abs(OffsetMs / target);

        // Ease the drawn offset; a seek (a big jump) or a fresh reading snaps.
        if (!has) { _hadOffset = false; }
        else if (!_hadOffset || Math.Abs(target - _shownBeats) > SnapBeats)
        {
            _hadOffset = true;
            _shownBeats = target;
        }
        else _shownBeats += (1 - Math.Exp(-elapsed / EaseSeconds)) * (target - _shownBeats);
        _shownMs = _shownBeats * _msPerBeat;
        bool settled = !has || Math.Abs(target - _shownBeats) < SettledBeats;

        double left = GaugeCentre - GaugeHalfWidth;
        var trackRect = new RoundedRect(new Rect(left, (MeterHeight - GaugeTrackHeight) / 2, GaugeHalfWidth * 2, GaugeTrackHeight), GaugeTrackHeight / 2);
        using (has ? default : ctx.PushOpacity(InactiveOpacity))
        {
            ctx.DrawRectangle(TrackBrush, null, trackRect);
            if (has) ctx.DrawRectangle(OkTintBrush, null, new Rect(
                GaugeCentre - GaugeX(TightMs / _msPerBeat), (MeterHeight - BandHeight) / 2, GaugeX(TightMs / _msPerBeat) * 2, BandHeight));
            ctx.DrawRectangle(TickBrush, null, new Rect(GaugeCentre - TickWidth / 2, (MeterHeight - TickHeight) / 2, TickWidth, TickHeight));
        }

        if (has)
        {
            double abs = Math.Abs(_shownMs);
            double x = GaugeCentre + Math.Sign(_shownBeats) * GaugeX(Math.Abs(_shownBeats));
            double cy = MeterHeight / 2;
            if (Locked || abs <= TightMs)
            {
                ctx.DrawEllipse(OkBrush, null, new Point(x, cy), MarkerSize / 2, MarkerSize / 2);
            }
            else
            {
                var brush = abs <= LooseMs ? WarnBrush : ErrorBrush;
                if (abs > LooseMs)
                {
                    double from = Math.Min(GaugeCentre, x), to = Math.Max(GaugeCentre, x);
                    ctx.DrawRectangle(brush, null, new Rect(from, cy - ErrorBarHeight / 2, to - from, ErrorBarHeight));
                }
                double dir = Math.Sign(_shownBeats);
                var tri = new StreamGeometry();
                using (var g = tri.Open())
                {
                    g.BeginFigure(new Point(x + dir * MarkerSize / 2, cy), true);
                    g.LineTo(new Point(x - dir * MarkerSize / 2, cy - MarkerSize / 2));
                    g.LineTo(new Point(x - dir * MarkerSize / 2, cy + MarkerSize / 2));
                    g.EndFigure(true);
                }
                ctx.DrawGeometry(brush, null, tri);
            }
        }

        if (!settled) Dispatcher.UIThread.Post(InvalidateVisual, DispatcherPriority.Render);
    }

    /// <summary>Signed-square-root mapping so small errors stay visible: 0 at the centre, the half-width at half a bar.</summary>
    private double GaugeX(double beats) => GaugeHalfWidth * Math.Sqrt(Math.Min(Math.Abs(beats), MaxOffsetBeats) / MaxOffsetBeats);
}
