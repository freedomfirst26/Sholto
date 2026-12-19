using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>The guide layer in a headless 1000×700 window over a Canvas of <see cref="GuideTarget"/>-marked Borders,
/// bound to a fake tour: where the card and the spotlight go, that they follow the target, and that a target that
/// disappears is reported once.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class GuideLayerTests
{
    private readonly Rect _targetRect = new(100, 120, 160, 40);

    private sealed class Rig
    {
        public Rig()
        {
            Target = new Border { Width = 160, Height = 40, Background = Brushes.SteelBlue };
            GuideTarget.SetId(Target, "library.list");
            Canvas.SetLeft(Target, 100);
            Canvas.SetTop(Target, 120);
            var other = new Border { Width = 200, Height = 300, Background = Brushes.DimGray };
            GuideTarget.SetId(other, "deck.waveform");
            Canvas.SetLeft(other, 600);
            Canvas.SetTop(other, 300);

            Layer = new GuideLayer { DataContext = Tour };
            var stage = new Canvas { Background = Brushes.DarkSlateGray, Children = { Target, other } };
            Screen = new TourTestWindow(1000, 700, new Panel { Children = { stage, Layer } });
        }

        public FakeTutorialViewModel Tour { get; } = new();

        public Border Target { get; }

        public GuideLayer Layer { get; }

        public TourTestWindow Screen { get; }

        public GuideSpotlight Spotlight => Layer.FindControl<GuideSpotlight>("Spotlight")!;

        public Border Card => Layer.FindControl<Border>("Card")!;

        public Control Part(string name) => Layer.FindControl<Control>(name)!;

        public Point CardTopLeft => new(Canvas.GetLeft(Card), Canvas.GetTop(Card));

        public void Show(TutorialChapter chapter, int number, bool bare = false)
        {
            Tour.Show(chapter, number, bare);
            Screen.Settle();
        }
    }

    [Fact]
    public void Shows_nothing_without_a_step()
    {
        var rig = new Rig();

        Assert.False(rig.Card.IsVisible);
        Assert.False(rig.Spotlight.IsVisible);
        Assert.Null(rig.Spotlight.Target);
        rig.Screen.Close();
    }

    [Fact]
    public void Places_the_card_beside_the_target_and_sets_the_spotlight()
    {
        var rig = new Rig();
        rig.Show(Chapter(Read("library.list")), 1);

        Assert.True(rig.Card.IsVisible);
        Assert.Equal(_targetRect, rig.Spotlight.Target);
        var placed = new CalloutPlacement().Place(_targetRect, rig.Card.DesiredSize, rig.Layer.Bounds.Size, CalloutSide.Auto);
        Assert.Equal(placed.CardTopLeft, rig.CardTopLeft);
        Assert.Equal(placed.PointerFrom, rig.Spotlight.PointerFrom);
        Assert.Equal(placed.PointerTo, rig.Spotlight.PointerTo);
        Assert.Equal(0, rig.Tour.TargetMissingCalls);
        rig.Screen.Save("layer-read.png");
        rig.Screen.Close();
    }

    [Fact]
    public void Ring_follows_the_target_after_a_layout_change()
    {
        var rig = new Rig();
        rig.Show(Chapter(Read("library.list")), 1);
        var before = rig.CardTopLeft;

        Canvas.SetLeft(rig.Target, 400);
        Canvas.SetTop(rig.Target, 500);
        rig.Screen.Settle();

        Assert.Equal(new Rect(400, 500, 160, 40), rig.Spotlight.Target);
        Assert.NotEqual(before, rig.CardTopLeft);
        rig.Screen.Close();
    }

    [Fact]
    public void A_target_that_disappears_skips_the_step()
    {
        var rig = new Rig();
        rig.Show(Chapter(Read("library.list")), 1);
        Assert.Equal(0, rig.Tour.TargetMissingCalls);

        rig.Target.IsVisible = false;
        rig.Screen.Settle();
        rig.Screen.Settle();

        Assert.Equal(1, rig.Tour.TargetMissingCalls);
        rig.Screen.Close();
    }

    [Fact]
    public void A_target_that_is_never_there_is_reported_once()
    {
        var rig = new Rig();
        rig.Show(Chapter(Read("topbar.nowhere")), 1);
        rig.Screen.Settle();

        Assert.Equal(1, rig.Tour.TargetMissingCalls);
        rig.Screen.Close();
    }

    [Fact]
    public void A_centred_step_has_a_centred_card_and_no_target()
    {
        var rig = new Rig();
        rig.Show(Chapter(Read(null)), 1);

        Assert.Null(rig.Spotlight.Target);
        Assert.Null(rig.Spotlight.PointerFrom);
        Assert.Null(rig.Spotlight.PointerTo);
        var centred = new CalloutPlacement().Centre(rig.Card.DesiredSize, rig.Layer.Bounds.Size);
        Assert.Equal(centred.CardTopLeft, rig.CardTopLeft);
        Assert.Equal(0, rig.Tour.TargetMissingCalls);
        rig.Screen.Close();
    }

    [Fact]
    public void A_bare_step_docks_the_card_bottom_left_with_no_spotlight()
    {
        var rig = new Rig();
        rig.Show(Chapter(Try("library.list")), 1, bare: true);

        Assert.Null(rig.Spotlight.Target);
        Assert.Equal(GuideStepMode.Bare, rig.Spotlight.Mode);
        Assert.Equal(new Point(24, rig.Layer.Bounds.Height - rig.Card.DesiredSize.Height - 24), rig.CardTopLeft);
        rig.Screen.Close();
    }

    [Fact]
    public void Try_steps_show_skip_and_your_turn_read_steps_show_next()
    {
        var rig = new Rig();
        var chapter = Chapter(Read("library.list"), Try("deck.waveform"));

        rig.Show(chapter, 1);
        Assert.True(rig.Part("NextButton").IsVisible);
        Assert.False(rig.Part("SkipButton").IsVisible);
        Assert.False(rig.Part("YourTurn").IsVisible);
        Assert.False(rig.Part("Succeeded").IsVisible);

        rig.Show(chapter, 2);
        Assert.False(rig.Part("NextButton").IsVisible);
        Assert.True(rig.Part("SkipButton").IsVisible);
        Assert.True(rig.Part("YourTurn").IsVisible);
        Assert.Equal(GuideStepMode.Try, rig.Spotlight.Mode);
        rig.Screen.Save("layer-try.png");

        rig.Tour.Succeed();
        rig.Screen.Settle();
        Assert.False(rig.Part("YourTurn").IsVisible);
        Assert.True(rig.Part("Succeeded").IsVisible);
        rig.Screen.Close();
    }

    [Fact]
    public void The_eyebrow_names_the_chapter_and_the_step_and_one_dot_per_step()
    {
        var rig = new Rig();
        rig.Show(Chapter(Read("library.list"), Read("library.list"), Read(null)), 2);

        Assert.Equal("YOUR LIBRARY · 2/3", rig.Layer.FindControl<TextBlock>("Eyebrow")!.Text);
        Assert.Equal(3, rig.Layer.FindControl<StackPanel>("Dots")!.Children.Count);
        Assert.NotNull(rig.Layer.FindControl<Avalonia.Controls.Shapes.Path>("ChapterIcon")!.Data);
        Assert.Equal("Step title", Avalonia.Automation.AutomationProperties.GetName(rig.Card));
        rig.Screen.Close();
    }

    private int _steps;

    private TutorialStep Read(string? target) => Step(target, TutorialAdvance.Next);

    private TutorialStep Try(string? target) => Step(target, TutorialAdvance.DeckLoaded);

    private TutorialStep Step(string? target, TutorialAdvance advance) =>
        new("t." + ++_steps, "library", target, -1, CalloutSide.Auto, "Step title",
            "Every song you added sits here. Click a column header to sort by it.", ["1", "Shift+1"], advance, 0, null);

    private TutorialChapter Chapter(params TutorialStep[] steps) =>
        new("library", "Your library", "TourLibraryGlyph", true, TutorialNeed.None, steps);
}
