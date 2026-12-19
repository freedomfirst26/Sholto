using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Rendering;
using Avalonia.Styling;

namespace Sholto.Interface.MainUI.Controls.Guide;

/// <summary>Draws the tour's spotlight over the whole window: a dim with a rounded hole round the target, an
/// amber halo and ring on the hole's edge, a ring pulsing out from it, and a filled pointer that bobs toward
/// the target. A read step swallows clicks outside the hole; a try step dims half as much and lets every click
/// through; a bare (controller) step draws nothing. Under reduced motion the ring, halo and pointer stand still.</summary>
public sealed class GuideSpotlight : Control, ICustomHitTest
{
    private const double RingThickness = 2;
    private const double HaloThickness = 10;
    private const double HaloOpacity = 0.35;
    private const double PulseReach = 14;
    private const double PulseOpacity = 0.85;
    private const double BobReach = 6;
    private const double TryDimOpacity = 0.5;

    /// <summary>The target's rect in this control's coordinates. Null dims everything.</summary>
    public static readonly StyledProperty<Rect?> TargetProperty =
        AvaloniaProperty.Register<GuideSpotlight, Rect?>(nameof(Target));

    /// <summary>Where the pointer starts (the card's edge). No pointer when this or <see cref="PointerTo"/> is null.</summary>
    public static readonly StyledProperty<Point?> PointerFromProperty =
        AvaloniaProperty.Register<GuideSpotlight, Point?>(nameof(PointerFrom));

    /// <summary>Where the pointer's tip sits, just outside the target.</summary>
    public static readonly StyledProperty<Point?> PointerToProperty =
        AvaloniaProperty.Register<GuideSpotlight, Point?>(nameof(PointerTo));

    public static readonly StyledProperty<GuideStepMode> ModeProperty =
        AvaloniaProperty.Register<GuideSpotlight, GuideStepMode>(nameof(Mode));

    public static readonly StyledProperty<bool> IsMotionReducedProperty =
        AvaloniaProperty.Register<GuideSpotlight, bool>(nameof(IsMotionReduced));

    public static readonly StyledProperty<TimeSpan> PulsePeriodProperty =
        AvaloniaProperty.Register<GuideSpotlight, TimeSpan>(nameof(PulsePeriod));

    /// <summary>The ring, halo, pulse and pointer colour.</summary>
    public static readonly StyledProperty<IBrush?> PointerBrushProperty =
        AvaloniaProperty.Register<GuideSpotlight, IBrush?>(nameof(PointerBrush));

    /// <summary>The dim laid over everything outside the hole.</summary>
    public static readonly StyledProperty<IBrush?> SpotlightBrushProperty =
        AvaloniaProperty.Register<GuideSpotlight, IBrush?>(nameof(SpotlightBrush));

    /// <summary>How far through the current pulse the ring and pointer are, 0 to 1. Animated; read by <see cref="Render"/>.</summary>
    public static readonly StyledProperty<double> PulsePhaseProperty =
        AvaloniaProperty.Register<GuideSpotlight, double>(nameof(PulsePhase));

    // Forced field initialiser: XAML constructs this control, so it has no constructor parameters (as MinimapControl._geometry).
    private readonly IGuideShapeFactory _shapes = new GuideShapeFactory();

    private CancellationTokenSource? _pulse;
    private TimeSpan _pulseRunningFor;
    private IBrush? _penBrush;
    private IPen? _ringPen;
    private IPen? _haloPen;
    private Geometry? _dim;
    private Size _dimLayer;
    private Rect _dimHole;
    private Geometry? _pointer;
    private Point _pointerFrom;
    private Point _pointerTo;

    static GuideSpotlight()
    {
        AffectsRender<GuideSpotlight>(
            TargetProperty, PointerFromProperty, PointerToProperty, ModeProperty, IsMotionReducedProperty,
            PointerBrushProperty, SpotlightBrushProperty, PulsePhaseProperty);
    }

    public Rect? Target
    {
        get => GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    public Point? PointerFrom
    {
        get => GetValue(PointerFromProperty);
        set => SetValue(PointerFromProperty, value);
    }

    public Point? PointerTo
    {
        get => GetValue(PointerToProperty);
        set => SetValue(PointerToProperty, value);
    }

    public GuideStepMode Mode
    {
        get => GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    public bool IsMotionReduced
    {
        get => GetValue(IsMotionReducedProperty);
        set => SetValue(IsMotionReducedProperty, value);
    }

    public TimeSpan PulsePeriod
    {
        get => GetValue(PulsePeriodProperty);
        set => SetValue(PulsePeriodProperty, value);
    }

    public IBrush? PointerBrush
    {
        get => GetValue(PointerBrushProperty);
        set => SetValue(PointerBrushProperty, value);
    }

    public IBrush? SpotlightBrush
    {
        get => GetValue(SpotlightBrushProperty);
        set => SetValue(SpotlightBrushProperty, value);
    }

    public double PulsePhase
    {
        get => GetValue(PulsePhaseProperty);
        set => SetValue(PulsePhaseProperty, value);
    }

    /// <summary>Read steps take clicks everywhere but the hole, so a click there reaches the control under it.
    /// Try and bare steps take none.</summary>
    public bool HitTest(Point point)
    {
        if (Mode != GuideStepMode.Read) return false;
        return Target is not { } target || !_shapes.CreateHole(target).Contains(point);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdatePulse();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        UpdatePulse();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PointerBrushProperty)
        {
            _penBrush = null;
        }
        else if (change.Property == IsVisibleProperty || change.Property == TargetProperty ||
                 change.Property == IsMotionReducedProperty || change.Property == PulsePeriodProperty ||
                 change.Property == ModeProperty)
        {
            UpdatePulse();
        }
    }

    private bool ShouldPulse =>
        VisualRoot is not null && IsVisible && Target is not null && !IsMotionReduced &&
        Mode != GuideStepMode.Bare && PulsePeriod > TimeSpan.Zero;

    private void UpdatePulse()
    {
        if (!ShouldPulse) { StopPulse(); return; }
        if (_pulse is not null && _pulseRunningFor == PulsePeriod) return;
        StopPulse();
        StartPulse();
    }

    private void StartPulse()
    {
        _pulse = new CancellationTokenSource();
        _pulseRunningFor = PulsePeriod;
        var animation = new Animation
        {
            Duration = PulsePeriod,
            IterationCount = IterationCount.Infinite,
            Children =
            {
                new KeyFrame { Cue = new Cue(0), Setters = { new Setter(PulsePhaseProperty, 0.0) } },
                new KeyFrame { Cue = new Cue(1), Setters = { new Setter(PulsePhaseProperty, 1.0) } },
            },
        };
        _ = animation.RunAsync(this, _pulse.Token);
    }

    private void StopPulse()
    {
        if (_pulse is null) return;
        _pulse.Cancel();
        _pulse.Dispose();
        _pulse = null;
        ClearValue(PulsePhaseProperty);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Mode == GuideStepMode.Bare) return;

        var target = Target;
        var hole = target is { } t ? _shapes.CreateHole(t) : default;

        if (SpotlightBrush is { } dimBrush)
        {
            using (context.PushOpacity(Mode == GuideStepMode.Try ? TryDimOpacity : 1))
            {
                if (target is null) context.FillRectangle(dimBrush, new Rect(Bounds.Size));
                else context.DrawGeometry(dimBrush, null, Dim(Bounds.Size, hole));
            }
        }

        if (PointerBrush is not { } brush) return;
        EnsurePens(brush);
        var phase = IsMotionReduced ? 0 : PulsePhase;

        if (target is not null)
        {
            using (context.PushOpacity(HaloOpacity))
            {
                var halo = hole.Inflate(HaloThickness / 2);
                context.DrawRectangle(null, _haloPen, halo, GuideShapeFactory.Corner + HaloThickness / 2,
                    GuideShapeFactory.Corner + HaloThickness / 2);
            }
            context.DrawRectangle(null, _ringPen, hole, GuideShapeFactory.Corner, GuideShapeFactory.Corner);

            if (!IsMotionReduced)
            {
                var reach = phase * PulseReach;
                using (context.PushOpacity((1 - phase) * PulseOpacity))
                    context.DrawRectangle(null, _ringPen, hole.Inflate(reach), GuideShapeFactory.Corner + reach,
                        GuideShapeFactory.Corner + reach);
            }
        }

        if (PointerFrom is { } from && PointerTo is { } to)
        {
            var delta = to - from;
            var length = Math.Sqrt(delta.X * delta.X + delta.Y * delta.Y);
            var bob = length > 0 ? delta / length * (Math.Sin(phase * Math.PI) * BobReach) : default;
            using (context.PushTransform(Matrix.CreateTranslation(bob)))
                context.DrawGeometry(brush, null, Pointer(from, to));
        }
    }

    private Geometry Dim(Size layer, Rect hole)
    {
        if (_dim is null || _dimLayer != layer || _dimHole != hole)
        {
            _dim = _shapes.CreateDim(layer, hole);
            _dimLayer = layer;
            _dimHole = hole;
        }
        return _dim;
    }

    private Geometry Pointer(Point from, Point to)
    {
        if (_pointer is null || _pointerFrom != from || _pointerTo != to)
        {
            _pointer = _shapes.CreatePointer(from, to);
            _pointerFrom = from;
            _pointerTo = to;
        }
        return _pointer;
    }

    private void EnsurePens(IBrush brush)
    {
        if (ReferenceEquals(_penBrush, brush)) return;
        _penBrush = brush;
        _ringPen = new Pen(brush, RingThickness);
        _haloPen = new Pen(brush, HaloThickness);
    }
}
