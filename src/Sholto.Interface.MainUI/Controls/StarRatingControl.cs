using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>
/// Five small stars showing a 0 to 5 rating: a rated star is filled, the rest are outlines. Moving over it previews
/// the rating under the pointer; a click raises <see cref="StarClicked"/> with the star's number and changes nothing
/// itself (the App owns the rating). Colours and the star shape come from the theme through the properties.
///
/// The styled-property and routed-event registrations and the static constructor are forced by Avalonia.
/// </summary>
public sealed class StarRatingControl : Control
{
    public static readonly StyledProperty<int> RatingProperty =
        AvaloniaProperty.Register<StarRatingControl, int>(nameof(Rating));

    /// <summary>The colour of a rated star: the theme's accent.</summary>
    public static readonly StyledProperty<IBrush?> FilledBrushProperty =
        AvaloniaProperty.Register<StarRatingControl, IBrush?>(nameof(FilledBrush));

    /// <summary>The outline colour of an empty star: the theme's muted text.</summary>
    public static readonly StyledProperty<IBrush?> EmptyBrushProperty =
        AvaloniaProperty.Register<StarRatingControl, IBrush?>(nameof(EmptyBrush));

    /// <summary>The star's outline, drawn in a 16 by 16 box and scaled to the cell.</summary>
    public static readonly StyledProperty<Geometry?> StarProperty =
        AvaloniaProperty.Register<StarRatingControl, Geometry?>(nameof(Star));

    public static readonly RoutedEvent<StarClickedEventArgs> StarClickedEvent =
        RoutedEvent.Register<StarRatingControl, StarClickedEventArgs>(nameof(StarClicked), RoutingStrategies.Bubble);

    private const int Stars = 5;
    private const double Cell = 17;

    private int _hover;

    static StarRatingControl()
    {
        AffectsRender<StarRatingControl>(RatingProperty, FilledBrushProperty, EmptyBrushProperty, StarProperty);
        AffectsMeasure<StarRatingControl>(StarProperty);
    }

    public int Rating { get => GetValue(RatingProperty); set => SetValue(RatingProperty, value); }

    public IBrush? FilledBrush { get => GetValue(FilledBrushProperty); set => SetValue(FilledBrushProperty, value); }

    public IBrush? EmptyBrush { get => GetValue(EmptyBrushProperty); set => SetValue(EmptyBrushProperty, value); }

    public Geometry? Star { get => GetValue(StarProperty); set => SetValue(StarProperty, value); }

    public event EventHandler<StarClickedEventArgs> StarClicked
    {
        add => AddHandler(StarClickedEvent, value);
        remove => RemoveHandler(StarClickedEvent, value);
    }

    /// <summary>The star (1 to 5) under an x position, 0 when it is outside the stars.</summary>
    public int StarAt(double x) => x < 0 || x >= Stars * Cell ? 0 : (int)(x / Cell) + 1;

    protected override Size MeasureOverride(Size availableSize) => new(Stars * Cell, Cell);

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        SetHover(StarAt(e.GetPosition(this).X));
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        SetHover(0);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        var star = StarAt(e.GetPosition(this).X);
        if (star == 0) return;
        RaiseEvent(new StarClickedEventArgs(StarClickedEvent, star) { Source = this });
        e.Handled = true;
    }

    private void SetHover(int star)
    {
        if (_hover == star) return;
        _hover = star;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        // A transparent fill makes the whole control, gaps included, take the pointer.
        context.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, Stars * Cell, Cell));
        if (Star is not { } star) return;
        var shown = _hover > 0 ? _hover : Math.Clamp(Rating, 0, Stars);
        var scale = Cell / 16.0;
        var outline = new Pen(EmptyBrush, 1.1, lineJoin: PenLineJoin.Round);
        for (var i = 0; i < Stars; i++)
        {
            var filled = i < shown;
            using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(i * Cell, 0)))
                context.DrawGeometry(filled ? FilledBrush : null, filled ? null : outline, star);
        }
    }
}
