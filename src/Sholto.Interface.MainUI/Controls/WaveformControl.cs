using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Theming;
using SkiaSharp;
using Sholto.Data;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>
/// Pre-renders the entire waveform to an offscreen SKImage at track load,
/// then blits a window per frame. One textured rectangle per frame instead of
/// thousands of DrawLine calls.
/// </summary>
public sealed class WaveformControl : Control
{
    // Render-thread paint cache, one per control (see WaveformPaints).
    private readonly WaveformPaints _paints = new();
    private readonly WaveformClashPainter _clashPainter;

    // Forced: a XAML-created control has no constructor parameters; the painter shares this control's paint cache.
    public WaveformControl() => _clashPainter = new WaveformClashPainter(_paints);
    // Whole-device-pixel scroll snapping, so the baked body does not flicker as it scrolls (see the class).
    private readonly WaveformScrollSnap _snap = new();

    public static readonly StyledProperty<WaveformPeaks?> PeaksProperty =
        AvaloniaProperty.Register<WaveformControl, WaveformPeaks?>(nameof(Peaks));

    /// <summary>Mixed-track peaks used purely as the time→pixel reference for the
    /// scrolling beatgrid and live overlays. Stays populated even when every stem
    /// is muted, so the grid keeps moving while <see cref="Peaks"/> is empty.</summary>
    public static readonly StyledProperty<WaveformPeaks?> GridPeaksProperty =
        AvaloniaProperty.Register<WaveformControl, WaveformPeaks?>(nameof(GridPeaks));

    /// <summary>Vocal-presence regions (from <c>VocalRegionAnalyzer</c>). Not a
    /// waveform — the control paints one solid green rectangle per span on top of the
    /// band waveform, so you can see where the vocals sit at a glance. Null until
    /// stems land.</summary>
    public static readonly StyledProperty<IReadOnlyList<VocalRegion>?> VocalRegionsProperty =
        AvaloniaProperty.Register<WaveformControl, IReadOnlyList<VocalRegion>?>(nameof(VocalRegions));

    /// <summary>Whether the vocal stem is currently audible. The vocal-presence
    /// rectangles are green when it's on and grey when it's muted — so muting VOX
    /// visibly greys out where the vocals are. Default true.</summary>
    public static readonly StyledProperty<bool> VocalsActiveProperty =
        AvaloniaProperty.Register<WaveformControl, bool>(nameof(VocalsActive), true);

    /// <summary>Marker positions (seconds) to flag on the waveform — saved cue points
    /// (Rekordbox-style memory cues). Drawn as thin vertical lines with a top flag.</summary>
    public static readonly StyledProperty<double[]?> MarkerSecsProperty =
        AvaloniaProperty.Register<WaveformControl, double[]?>(nameof(MarkerSecs));

    /// <summary>The deck's cue point in seconds (the transport CUE button's), drawn as an orange line with a flag;
    /// null draws nothing.</summary>
    public static readonly StyledProperty<double?> CuePointSecProperty =
        AvaloniaProperty.Register<WaveformControl, double?>(nameof(CuePointSec));

    /// <summary>Where this deck's vocal will overlap the other deck's, in this deck's track seconds; drawn as a hatched warning band. Null or empty draws nothing.</summary>
    public static readonly StyledProperty<VocalClashSpan[]?> ClashSpansProperty =
        AvaloniaProperty.Register<WaveformControl, VocalClashSpan[]?>(nameof(ClashSpans));

    /// <summary>Both decks' audible vocals overlap right now: draws the pulsing frame.</summary>
    public static readonly StyledProperty<bool> ClashNowProperty =
        AvaloniaProperty.Register<WaveformControl, bool>(nameof(ClashNow));

    public static readonly StyledProperty<double[]?> BeatTimesProperty =
        AvaloniaProperty.Register<WaveformControl, double[]?>(nameof(BeatTimes));

    public static readonly StyledProperty<double[]?> DownbeatTimesProperty =
        AvaloniaProperty.Register<WaveformControl, double[]?>(nameof(DownbeatTimes));

    /// <summary>Debug: bars (start, end in seconds) whose detected beats sit off the grid; a thin theme-coloured mark is
    /// drawn on the bottom edge under each. Empty draws nothing.</summary>
    public static readonly StyledProperty<(double Start, double End)[]?> GridFitMarksProperty =
        AvaloniaProperty.Register<WaveformControl, (double Start, double End)[]?>(nameof(GridFitMarks));

    public static readonly StyledProperty<double> PlayPositionProperty =
        AvaloniaProperty.Register<WaveformControl, double>(nameof(PlayPosition));

    /// <summary>Live tempo multiplier from the deck (1.0 = unity). Higher = compressed
    /// waveform (more peaks per pixel); lower = stretched. Matches the visual feel of
    /// Serato/Rekordbox when the pitch fader moves.</summary>
    public static readonly StyledProperty<double> PlaybackSpeedProperty =
        AvaloniaProperty.Register<WaveformControl, double>(nameof(PlaybackSpeed), 1.0);

    /// <summary>Device pixels one detail column is drawn across (1 = one column per screen pixel, as Rekordbox). Bound from
    /// the deck view model, which reads it from the waveform style options.</summary>
    public static readonly StyledProperty<double> DevicePixelsPerDetailColumnProperty =
        AvaloniaProperty.Register<WaveformControl, double>(nameof(DevicePixelsPerDetailColumn), 1.0);

    /// <summary>Above this many bake columns per device pixel the blit averages (mipmaps) instead of sampling the nearest.</summary>
    public static readonly StyledProperty<double> MinifyAboveColumnsPerDevicePixelProperty =
        AvaloniaProperty.Register<WaveformControl, double>(nameof(MinifyAboveColumnsPerDevicePixel), 1.5);

    public static readonly StyledProperty<double> GainOverlayProperty =
        AvaloniaProperty.Register<WaveformControl, double>(nameof(GainOverlay), 1.0);

    // Whether the channel gain has actually been measured. Until the FLX-4 fader is
    // touched we don't know it, so the gain line is not drawn (we never render an
    // unmeasured value). Default false.
    public static readonly StyledProperty<bool> GainKnownProperty =
        AvaloniaProperty.Register<WaveformControl, bool>(nameof(GainKnown), false);

    public static readonly StyledProperty<double> MagneticGlowSecProperty =
        AvaloniaProperty.Register<WaveformControl, double>(nameof(MagneticGlowSec), -1.0);

    public static readonly StyledProperty<bool> IsScrubbingProperty =
        AvaloniaProperty.Register<WaveformControl, bool>(nameof(IsScrubbing), false);

    /// <summary>Every colour this control draws, from the active theme
    /// (bound via DynamicResource SholtoWaveformPalette). Null until it
    /// arrives (MainWindow sets it before render); the control draws nothing while null.</summary>
    public static readonly StyledProperty<WaveformPalette?> PaletteProperty =
        AvaloniaProperty.Register<WaveformControl, WaveformPalette?>(nameof(Palette));
    public WaveformPalette? Palette { get => GetValue(PaletteProperty); set => SetValue(PaletteProperty, value); }

    /// <summary>How the waveform body is drawn (3-BAND, RGB, …), bound via DynamicResource
    /// SholtoWaveformStyle, which MainWindow publishes from the view model's chosen style. Null until it
    /// arrives; the control bakes nothing while null. Changing it rebakes; the live overlays are the same
    /// for every style.</summary>
    public static readonly StyledProperty<IWaveformStyleStrategy?> StyleStrategyProperty =
        AvaloniaProperty.Register<WaveformControl, IWaveformStyleStrategy?>(nameof(StyleStrategy));
    public IWaveformStyleStrategy? StyleStrategy { get => GetValue(StyleStrategyProperty); set => SetValue(StyleStrategyProperty, value); }

    /// <summary>True once the user has nudged this deck's beatgrid; the loop band
    /// turns red so the grid edit is visible. Replaces LoopColorConverter.</summary>
    public static readonly StyledProperty<bool> IsGridNudgedProperty =
        AvaloniaProperty.Register<WaveformControl, bool>(nameof(IsGridNudged));
    public bool IsGridNudged { get => GetValue(IsGridNudgedProperty); set => SetValue(IsGridNudgedProperty, value); }


    /// <summary>Loop-in point in seconds, or null = no loop. The control paints
    /// a translucent band between this and <see cref="LoopEndSec"/>.</summary>
    public static readonly StyledProperty<double?> LoopStartSecProperty =
        AvaloniaProperty.Register<WaveformControl, double?>(nameof(LoopStartSec));

    /// <summary>Loop-out point in seconds, or null = no loop.</summary>
    public static readonly StyledProperty<double?> LoopEndSecProperty =
        AvaloniaProperty.Register<WaveformControl, double?>(nameof(LoopEndSec));

    /// <summary>When true, clicking the waveform raises <see cref="GridAnchorClicked"/>
    /// with the clicked track-time instead of doing nothing — the two-point
    /// grid-edit gesture. Also tints the control border so the mode is obvious.</summary>
    public static readonly StyledProperty<bool> GridEditModeProperty =
        AvaloniaProperty.Register<WaveformControl, bool>(nameof(GridEditMode), false);

    public bool GridEditMode
    {
        get => GetValue(GridEditModeProperty);
        set => SetValue(GridEditModeProperty, value);
    }

    /// <summary>Raised on click while <see cref="GridEditMode"/> is true.
    /// Argument is the clicked position in track seconds.</summary>
    public event Action<double>? GridAnchorClicked;

    private WaveformBake? _baked;
    private WaveformPeaks? _bakedFor;
    private CancellationTokenSource? _bakeCts;
    private int _bakeTargetHeight;

    /// <summary>The deck's height in device pixels (even), the height the body is baked at so it is never stretched vertically; 0 before layout.</summary>
    private int DevicePixelHeight()
    {
        double h = Bounds.Height * (TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0);
        return h < 2 ? 0 : (int)Math.Round(h) & ~1;
    }

    // Contiguous vocal-present spans in track SECONDS (start, end), derived from
    // VocalPeaks whenever it changes. Precomputed (not per-frame) since it's a
    // full pass over the stem's per-column envelope; the render loop just maps
    // each span through the same time→screen transform the beatgrid uses.
    // null = vocal analysis hasn't landed (draw no lane); empty = analyzed, no
    // vocals found (draw the all-grey lane).
    private (double Start, double End)[]? _vocalRegions;

    static WaveformControl()
    {
        AffectsRender<WaveformControl>(GridEditModeProperty);
        AffectsRender<WaveformControl>(PlayPositionProperty);
        AffectsRender<WaveformControl>(PlaybackSpeedProperty);
        AffectsRender<WaveformControl>(DevicePixelsPerDetailColumnProperty);
        AffectsRender<WaveformControl>(MinifyAboveColumnsPerDevicePixelProperty);
        AffectsRender<WaveformControl>(GainOverlayProperty);
        AffectsRender<WaveformControl>(GainKnownProperty);
        AffectsRender<WaveformControl>(MagneticGlowSecProperty);
        AffectsRender<WaveformControl>(IsScrubbingProperty);
        PeaksProperty.Changed.AddClassHandler<WaveformControl>((c, _) => c.Rebake());
        PaletteProperty.Changed.AddClassHandler<WaveformControl>((c, _) => c.OnPaletteChanged());
        StyleStrategyProperty.Changed.AddClassHandler<WaveformControl>((c, _) => c.Rebake());
        AffectsRender<WaveformControl>(IsGridNudgedProperty);
        // Vocal overlay is drawn live (not baked); cache the incoming spans then
        // invalidate so the next frame paints the green rectangles.
        VocalRegionsProperty.Changed.AddClassHandler<WaveformControl>((c, _) => c.OnVocalRegionsChanged());
        AffectsRender<WaveformControl>(VocalsActiveProperty);
        AffectsRender<WaveformControl>(MarkerSecsProperty);
        AffectsRender<WaveformControl>(CuePointSecProperty);
        AffectsRender<WaveformControl>(GridFitMarksProperty);
        AffectsRender<WaveformControl>(ClashSpansProperty);
        AffectsRender<WaveformControl>(ClashNowProperty);
        // Beatgrid is drawn live (not baked), so it doesn't need a rebake — just
        // an invalidate so the next frame picks up the new ticks.
        AffectsRender<WaveformControl>(GridPeaksProperty);
        AffectsRender<WaveformControl>(BeatTimesProperty);
        AffectsRender<WaveformControl>(DownbeatTimesProperty);
        AffectsRender<WaveformControl>(LoopStartSecProperty);
        AffectsRender<WaveformControl>(LoopEndSecProperty);
    }

    // Only the baked image depends on the colours the active style bakes;
    // everything else is drawn live. Rebake only when one of those actually
    // changed, so a theme switch that keeps them doesn't redo the whole bake.
    // Forced field initialiser: XAML constructs this control, so it has no constructor parameters (as MinimapControl._geometry).
    private readonly IWaveformPaletteSync _paletteSync = new WaveformPaletteSync();
    private void OnPaletteChanged()
    {
        if (Palette is not { } p) { InvalidateVisual(); return; }
        if (_paletteSync.NeedsRebake(p, StyleStrategy)) Rebake();
        else InvalidateVisual();
    }

    public WaveformPeaks? Peaks
    {
        get => GetValue(PeaksProperty);
        set => SetValue(PeaksProperty, value);
    }

    public WaveformPeaks? GridPeaks
    {
        get => GetValue(GridPeaksProperty);
        set => SetValue(GridPeaksProperty, value);
    }

    public IReadOnlyList<VocalRegion>? VocalRegions
    {
        get => GetValue(VocalRegionsProperty);
        set => SetValue(VocalRegionsProperty, value);
    }

    public bool VocalsActive
    {
        get => GetValue(VocalsActiveProperty);
        set => SetValue(VocalsActiveProperty, value);
    }

    public double[]? MarkerSecs
    {
        get => GetValue(MarkerSecsProperty);
        set => SetValue(MarkerSecsProperty, value);
    }

    public double? CuePointSec
    {
        get => GetValue(CuePointSecProperty);
        set => SetValue(CuePointSecProperty, value);
    }

    public double[]? BeatTimes
    {
        get => GetValue(BeatTimesProperty);
        set => SetValue(BeatTimesProperty, value);
    }

    public VocalClashSpan[]? ClashSpans
    {
        get => GetValue(ClashSpansProperty);
        set => SetValue(ClashSpansProperty, value);
    }

    public bool ClashNow
    {
        get => GetValue(ClashNowProperty);
        set => SetValue(ClashNowProperty, value);
    }

    public (double Start, double End)[]? GridFitMarks
    {
        get => GetValue(GridFitMarksProperty);
        set => SetValue(GridFitMarksProperty, value);
    }

    public double[]? DownbeatTimes
    {
        get => GetValue(DownbeatTimesProperty);
        set => SetValue(DownbeatTimesProperty, value);
    }

    public double PlayPosition
    {
        get => GetValue(PlayPositionProperty);
        set => SetValue(PlayPositionProperty, value);
    }

    public double PlaybackSpeed
    {
        get => GetValue(PlaybackSpeedProperty);
        set => SetValue(PlaybackSpeedProperty, value);
    }

    public double DevicePixelsPerDetailColumn
    {
        get => GetValue(DevicePixelsPerDetailColumnProperty);
        set => SetValue(DevicePixelsPerDetailColumnProperty, value);
    }

    public double MinifyAboveColumnsPerDevicePixel
    {
        get => GetValue(MinifyAboveColumnsPerDevicePixelProperty);
        set => SetValue(MinifyAboveColumnsPerDevicePixelProperty, value);
    }

    /// <summary>Grid peaks one logical pixel shows: the tempo times the zoom that puts one detail column on
    /// <see cref="DevicePixelsPerDetailColumn"/> device pixels. Every overlay and the pointer divide by this.
    /// Detail columns per second come from the bake itself (its columns over the track's seconds), so no
    /// column rate is repeated here.</summary>
    private double PeaksPerPixel()
    {
        var grid = GridPeaks is { Min.Length: > 0 } ? GridPeaks : Peaks;
        double speed = PlaybackSpeed > 0.01 ? PlaybackSpeed : 1.0;
        if (grid is null || grid.Min.Length == 0 || _baked is null || _bakedFor is null || _bakedFor.Min.Length == 0) return speed;
        double peaksPerSecond = 1.0 / grid.SecondsPerPeak;
        double columnsPerSecond = _baked.TotalColumns / (_bakedFor.Min.Length * _bakedFor.SecondsPerPeak);
        double renderScaling = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;
        double devicePerColumn = DevicePixelsPerDetailColumn > 0.01 ? DevicePixelsPerDetailColumn : 1.0;
        return speed * (peaksPerSecond / columnsPerSecond) * renderScaling / devicePerColumn;
    }

    public double GainOverlay
    {
        get => GetValue(GainOverlayProperty);
        set => SetValue(GainOverlayProperty, value);
    }

    public bool GainKnown
    {
        get => GetValue(GainKnownProperty);
        set => SetValue(GainKnownProperty, value);
    }

    public double MagneticGlowSec
    {
        get => GetValue(MagneticGlowSecProperty);
        set => SetValue(MagneticGlowSecProperty, value);
    }

    /// <summary>When true and a magnetic beat is highlighted, draw a full-height green
    /// line instead of the top/bottom stripes — much easier to eyeball alignment while
    /// turning the jog wheel.</summary>
    public bool IsScrubbing
    {
        get => GetValue(IsScrubbingProperty);
        set => SetValue(IsScrubbingProperty, value);
    }

    public double? LoopStartSec
    {
        get => GetValue(LoopStartSecProperty);
        set => SetValue(LoopStartSecProperty, value);
    }

    public double? LoopEndSec
    {
        get => GetValue(LoopEndSecProperty);
        set => SetValue(LoopEndSecProperty, value);
    }

    /// <summary>Cache the analyzer's spans in render-friendly form. The presence
    /// detection itself lives in <c>VocalRegionAnalyzer</c> — here we just
    /// project to (start, end) seconds and invalidate.</summary>
    private void OnVocalRegionsChanged()
    {
        var vr = VocalRegions;
        _vocalRegions = vr is null
            ? null
            : vr.Select(r => (r.StartSec, r.EndSec)).ToArray();
        InvalidateVisual();
    }

    private void Rebake()
    {
        var peaks = Peaks;
        _bakeCts?.Cancel();
        if (peaks is null || peaks.Min.Length == 0)
        {
            _baked = null;
            _bakedFor = null;
            InvalidateVisual();
            return;
        }

        int pixelHeight = DevicePixelHeight();
        if (pixelHeight == 0) return; // laid out later: Render rebakes once the height is known
        var cts = new CancellationTokenSource();
        _bakeCts = cts;
        var snapshot = peaks;
        if (Palette is not { } p) return;
        if (StyleStrategy is not { } style) return;
        _bakeTargetHeight = pixelHeight;
        Task.Run(() =>
        {
            var img = style.BakeDeck(snapshot, p, cts.Token, pixelHeight);
            if (cts.IsCancellationRequested || img is null) { img?.Dispose(); return; }
            Dispatcher.UIThread.Post(() =>
            {
                if (cts.IsCancellationRequested) { img.Dispose(); return; }
                _baked = img;
                _bakedFor = snapshot;
                _paletteSync.MarkBaked(p);
                InvalidateVisual();
            });
        });
    }

    private bool _rebakePosted;

    /// <summary>Rebakes when the device-pixel height no longer matches the bake. Safe to call from layout/scaling events.</summary>
    private void RebakeIfHeightChanged()
    {
        int want = DevicePixelHeight();
        if (want > 0 && want != _bakeTargetHeight && Peaks is not null) Rebake();
    }

    private void ScheduleRebake()
    {
        if (_rebakePosted) return;
        _rebakePosted = true;
        Dispatcher.UIThread.Post(() => { _rebakePosted = false; RebakeIfHeightChanged(); }, DispatcherPriority.Background);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty) RebakeIfHeightChanged();
    }

    private TopLevel? _scalingTopLevel;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _scalingTopLevel = TopLevel.GetTopLevel(this);
        if (_scalingTopLevel is not null) _scalingTopLevel.ScalingChanged += OnScalingChanged;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_scalingTopLevel is not null) _scalingTopLevel.ScalingChanged -= OnScalingChanged;
        _scalingTopLevel = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnScalingChanged(object? sender, EventArgs e) => RebakeIfHeightChanged();

    public override void Render(DrawingContext context)
    {
        if (Palette is not { } p) return;
        int wantHeight = DevicePixelHeight();
        // Never rebake (InvalidateVisual) inside the render pass: draw the old bake stretched this frame and rebake after it.
        if (wantHeight > 0 && wantHeight != _bakeTargetHeight && Peaks is not null) ScheduleRebake();
        var bgColor       = _paletteSync.ToSk(p.Background);
        var downbeatColor = _paletteSync.ToSk(p.Downbeat);
        var gainColor     = _paletteSync.ToSk(p.Gain);
        var loopColor     = _paletteSync.LoopColour(p, IsGridNudged);
        var live = _paletteSync.LiveColours(p);
        context.Custom(new WaveformBlitOperation(_paints, _snap, new Rect(Bounds.Size), _baked, _bakedFor, GridPeaks, PlayPosition, PeaksPerPixel(), MinifyAboveColumnsPerDevicePixel, GainOverlay, GainKnown, MagneticGlowSec, IsScrubbing, BeatTimes, DownbeatTimes, LoopStartSec, LoopEndSec, downbeatColor, gainColor, loopColor, _vocalRegions, VocalsActive, MarkerSecs, bgColor, live, CuePointSec, GridFitMarks,
            _clashPainter, new WaveformClashLayer(ClashSpans, ClashNow, live.VocalClash, Environment.TickCount64 / 1000.0)));

        // Grid-edit mode: red border tint so the user knows clicks set anchors.
        if (GridEditMode)
        {
            var pen = _paletteSync.GridEditPen(p);
            context.DrawRectangle(null, pen, new Rect(Bounds.Size));
        }
    }

    // Forced field initialiser: XAML constructs this control, so it has no constructor parameters (as MinimapControl._geometry).
    private readonly IWaveformPointerHandler _pointer = new WaveformPointerHandler();

    protected override void OnPointerPressed(Avalonia.Input.PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!GridEditMode) return;

        if (!_pointer.TryAnchorSeconds(e.GetPosition(this).X, Bounds.Width, PlayPosition, PeaksPerPixel(), GridPeaks, Peaks, out var seconds)) return;
        GridAnchorClicked?.Invoke(seconds);
        e.Handled = true;
    }
}
