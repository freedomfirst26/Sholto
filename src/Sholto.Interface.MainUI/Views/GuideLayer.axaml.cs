using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Interactivity;
using Avalonia.Media;
using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The tour's layer, the last child of the window: the drawn spotlight and the step's card. The DataContext
/// is the <see cref="ITutorialViewModel"/>. On every step change, every layout pass of the window (a resize, a list
/// scrolling, a panel opening) and every change of the card's size it finds the step's target again, places the card
/// beside it and gives the spotlight the target's rect and the pointer line. A target it cannot find is reported once
/// per step (<see cref="ITutorialViewModel.TargetMissing"/>), so the step is skipped rather than ringing empty space.
/// A controller (bare) step draws no spotlight and docks the card bottom-left, clear of the Faceplate's picture.</summary>
public partial class GuideLayer : UserControl
{
    /// <summary>The bare-mode card's inset from the layer's bottom-left corner (DIPs).</summary>
    private const double BareInset = 24;

    /// <summary>A progress dot's diameter (DIPs).</summary>
    private const double DotSize = 7;

    // Forced field initialiser: XAML constructs this control, so it has no constructor parameters (as WaveformControl._pointer).
    private readonly IGuideTargetLocator _locator = new GuideTargetLocator();

    // Forced field initialiser: XAML constructs this control, so it has no constructor parameters (as WaveformControl._pointer).
    private readonly ICalloutPlacement _placement = new CalloutPlacement();

    private ITutorialViewModel? _tour;
    private TopLevel? _topLevel;
    private TutorialStep? _missingReportedFor;
    private TutorialStep? _dotsFor;
    private int _dotsAt = -1;

    public GuideLayer()
    {
        InitializeComponent();
        Card.SizeChanged += (_, _) => Remeasure();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_tour is not null) _tour.PropertyChanged -= OnTourChanged;
        _tour = DataContext as ITutorialViewModel;
        if (_tour is not null) _tour.PropertyChanged += OnTourChanged;
        UpdateCard();
        Remeasure();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null) _topLevel.LayoutUpdated += OnRootLayoutUpdated;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_topLevel is not null) _topLevel.LayoutUpdated -= OnRootLayoutUpdated;
        _topLevel = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnRootLayoutUpdated(object? sender, EventArgs e) => Remeasure();

    private void OnTourChanged(object? sender, PropertyChangedEventArgs e)
    {
        // A step left and come back to may be reported missing again.
        if (!ReferenceEquals(_tour?.CurrentStep, _missingReportedFor)) _missingReportedFor = null;
        UpdateCard();
        Remeasure();
    }

    /// <summary>Finds the step's target and moves the card and the spotlight to it. Writes a value only when it
    /// changed, so the layout pass this triggers settles.</summary>
    private void Remeasure()
    {
        var tour = _tour;
        var step = tour?.CurrentStep;
        if (tour is null || step is null || !tour.IsShowing)
        {
            Card.IsVisible = false;
            Spotlight.IsVisible = false;
            SetSpotlight(null, null, null);
            return;
        }

        Card.IsVisible = true;
        Spotlight.IsVisible = true;
        // Hidden (a modal is open, or the host is not shown yet) or not laid out: nothing to measure against, and
        // a target that cannot be found now is not missing.
        if (!IsEffectivelyVisible || Bounds.Width <= 0 || Bounds.Height <= 0) return;

        var card = Card.DesiredSize;
        var layer = Bounds.Size;

        if (tour.Mode == GuideStepMode.Bare)
        {
            SetSpotlight(null, null, null);
            MoveCard(new Point(BareInset, Math.Max(BareInset, layer.Height - card.Height - BareInset)));
            return;
        }

        if (step.TargetId is null)
        {
            SetSpotlight(null, null, null);
            MoveCard(_placement.Centre(card, layer).CardTopLeft);
            return;
        }

        var root = (Visual?)_topLevel ?? this;
        if (_locator.Locate(root, this, step.TargetId, step.TargetDeck) is not { } target)
        {
            if (ReferenceEquals(_missingReportedFor, step)) return;
            _missingReportedFor = step;
            tour.TargetMissing();
            return;
        }

        var placed = _placement.Place(target, card, layer, step.Side);
        var pointed = placed.Side != CalloutSide.Centre;
        SetSpotlight(target, pointed ? placed.PointerFrom : null, pointed ? placed.PointerTo : null);
        MoveCard(placed.CardTopLeft);
    }

    private void SetSpotlight(Rect? target, Point? from, Point? to)
    {
        if (Spotlight.Target != target) Spotlight.Target = target;
        if (Spotlight.PointerFrom != from) Spotlight.PointerFrom = from;
        if (Spotlight.PointerTo != to) Spotlight.PointerTo = to;
    }

    private void MoveCard(Point topLeft)
    {
        if (Canvas.GetLeft(Card) != topLeft.X) Canvas.SetLeft(Card, topLeft.X);
        if (Canvas.GetTop(Card) != topLeft.Y) Canvas.SetTop(Card, topLeft.Y);
    }

    /// <summary>The parts of the card bindings cannot say: the eyebrow (upper-cased), the chapter icon by its key,
    /// Next or Skip, "Your turn" or the check, and the progress dots.</summary>
    private void UpdateCard()
    {
        var tour = _tour;
        var step = tour?.CurrentStep;
        if (tour is null || step is null) return;

        var chapter = tour.CurrentChapter;
        Eyebrow.Text = $"{chapter?.Title.ToUpperInvariant()} · {tour.StepNumber}/{tour.StepCount}";
        ChapterIcon.Data = chapter is not null && this.TryFindResource(chapter.IconKey, out var icon)
            ? icon as Geometry
            : null;

        NextButton.IsVisible = !step.IsTry;
        SkipButton.IsVisible = step.IsTry;
        YourTurn.IsVisible = step.IsTry && !tour.IsSucceeded;
        Succeeded.IsVisible = step.IsTry && tour.IsSucceeded;
        BackButton.IsEnabled = tour.StepNumber > 1;

        UpdateDots(step, tour.StepNumber, tour.StepCount);
    }

    /// <summary>One dot per step of the chapter: done ones filled muted, the current one amber, the rest hollow.</summary>
    private void UpdateDots(TutorialStep step, int number, int count)
    {
        if (ReferenceEquals(_dotsFor, step) && _dotsAt == number && Dots.Children.Count == count) return;
        _dotsFor = step;
        _dotsAt = number;

        Dots.Children.Clear();
        for (var i = 1; i <= count; i++)
        {
            var dot = new Ellipse { Width = DotSize, Height = DotSize, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            if (i == number)
                dot.Bind(Shape.FillProperty, this.GetResourceObservable("SholtoGuidePointer"));
            else if (i < number)
                dot.Bind(Shape.FillProperty, this.GetResourceObservable("SholtoTextMuted"));
            else
            {
                dot.StrokeThickness = 1;
                dot.Bind(Shape.StrokeProperty, this.GetResourceObservable("SholtoTextMuted"));
            }
            Dots.Children.Add(dot);
        }
    }

    private void OnNextClick(object? sender, RoutedEventArgs e) => _tour?.Next();

    private void OnBackClick(object? sender, RoutedEventArgs e) => _tour?.Back();

    private void OnPauseClick(object? sender, RoutedEventArgs e) => _tour?.Pause();
}
