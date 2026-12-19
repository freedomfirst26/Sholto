using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Sholto.Interface.MainUI.Controls.Guide;

namespace Sholto.Interface.MainUI.Tests.Guide;

/// <summary>The locator finds a <see cref="GuideTarget"/>-marked control in a headless 800×600 window and measures it
/// in the window's coordinates.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class GuideTargetLocatorTests
{
    private readonly GuideTargetLocator _locator = new();

    [Fact]
    public void Finds_a_control_by_id_in_the_layers_coordinates()
    {
        var canvas = new Canvas();
        canvas.Children.Add(Placed(Target("x"), 30, 40));
        var window = Shown(canvas);

        Assert.Equal(new Rect(30, 40, 50, 20), _locator.Locate(window, window, "x", -1));
        window.Close();
    }

    [Fact]
    public void Matches_the_inherited_deck()
    {
        var deck0 = new Panel { Children = { Target("deck.bpm") } };
        var deck1 = new Panel { Children = { Target("deck.bpm") } };
        GuideTarget.SetDeck(deck0, 0);
        GuideTarget.SetDeck(deck1, 1);
        var canvas = new Canvas();
        canvas.Children.Add(Placed(deck0, 10, 10));
        canvas.Children.Add(Placed(deck1, 200, 300));
        var window = Shown(canvas);

        Assert.Equal(new Rect(200, 300, 50, 20), _locator.Locate(window, window, "deck.bpm", 1));
        window.Close();
    }

    [Fact]
    public void Deck_minus_one_takes_the_first_match()
    {
        var deck0 = new Panel { Children = { Target("deck.bpm") } };
        var deck1 = new Panel { Children = { Target("deck.bpm") } };
        GuideTarget.SetDeck(deck0, 0);
        GuideTarget.SetDeck(deck1, 1);
        var canvas = new Canvas();
        canvas.Children.Add(Placed(deck0, 10, 10));
        canvas.Children.Add(Placed(deck1, 200, 300));
        var window = Shown(canvas);

        Assert.Equal(new Rect(10, 10, 50, 20), _locator.Locate(window, window, "deck.bpm", -1));
        window.Close();
    }

    [Fact]
    public void Hidden_and_zero_sized_targets_are_null()
    {
        var hidden = Target("hidden");
        hidden.IsVisible = false;
        var flat = Target("flat");
        flat.Width = 0;
        var canvas = new Canvas();
        canvas.Children.Add(Placed(hidden, 30, 40));
        canvas.Children.Add(Placed(flat, 100, 40));
        var window = Shown(canvas);

        Assert.Null(_locator.Locate(window, window, "hidden", -1));
        Assert.Null(_locator.Locate(window, window, "flat", -1));
        window.Close();
    }

    [Fact]
    public void An_unknown_id_is_null()
    {
        var canvas = new Canvas();
        canvas.Children.Add(Placed(Target("x"), 30, 40));
        var window = Shown(canvas);

        Assert.Null(_locator.Locate(window, window, "nope", -1));
        window.Close();
    }

    private Border Target(string id)
    {
        var border = new Border { Width = 50, Height = 20 };
        GuideTarget.SetId(border, id);
        return border;
    }

    private Control Placed(Control control, double left, double top)
    {
        Canvas.SetLeft(control, left);
        Canvas.SetTop(control, top);
        return control;
    }

    private Window Shown(Canvas canvas)
    {
        AvaloniaTestApp.EnsureStarted();
        var window = new Window { Width = 800, Height = 600, Content = canvas };
        window.Show();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        return window;
    }
}
