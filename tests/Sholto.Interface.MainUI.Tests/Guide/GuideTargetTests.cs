using Avalonia.Controls;
using Sholto.Interface.MainUI.Controls.Guide;

namespace Sholto.Interface.MainUI.Tests.Guide;

/// <summary>The guide's attached properties: the deck is inherited down the tree, the id is not.</summary>
public class GuideTargetTests
{
    [Fact]
    public void Deck_defaults_to_minus_one()
    {
        AvaloniaTestApp.EnsureStarted();

        Assert.Equal(-1, GuideTarget.GetDeck(new Border()));
    }

    [Fact]
    public void Deck_is_inherited_by_children()
    {
        AvaloniaTestApp.EnsureStarted();
        var border = new Border();
        var panel = new StackPanel { Children = { border } };

        GuideTarget.SetDeck(panel, 1);

        Assert.Equal(1, GuideTarget.GetDeck(border));
    }

    [Fact]
    public void Id_is_not_inherited()
    {
        AvaloniaTestApp.EnsureStarted();
        var border = new Border();
        var panel = new StackPanel { Children = { border } };

        GuideTarget.SetId(panel, "deck");

        Assert.Null(GuideTarget.GetId(border));
    }
}
