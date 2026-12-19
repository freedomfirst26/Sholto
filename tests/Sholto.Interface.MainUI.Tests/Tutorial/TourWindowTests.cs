using Avalonia.Controls;
using Avalonia.Input;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>The tour in the real main window: F1 opens its menu, a read step takes Enter, an open modal keeps its
/// keys, the guide layer paints last, and every step of the screen chapter finds its target.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class TourWindowTests
{
    [Fact]
    public void F1_opens_the_tour_menu()
    {
        var rig = new TourWindowRig();
        Assert.False(rig.Tour.Menu.IsOpen);

        rig.Press(Key.F1);

        Assert.True(rig.Tour.Menu.IsOpen);
        rig.Close();
    }

    [Fact]
    public void Enter_on_a_read_step_goes_to_the_tour()
    {
        var rig = new TourWindowRig();
        rig.Tour.StartEssentials();
        rig.Settle();
        Assert.Equal("screen.library", rig.Tour.CurrentStep?.Id);

        rig.Press(Key.Enter);

        Assert.Equal("screen.deck1", rig.Tour.CurrentStep?.Id);
        Assert.Empty(rig.Router.Routed);
        rig.Close();
    }

    [Fact]
    public void Enter_goes_to_an_open_modal_not_the_tour()
    {
        var rig = new TourWindowRig();
        rig.Tour.StartEssentials();
        rig.Vm.OpenSettings();
        rig.Settle();
        Assert.True(rig.Vm.IsGuideBlocked);
        Assert.False(rig.Vm.ShowGuide);

        rig.Press(Key.Enter);

        var routed = Assert.Single(rig.Router.Routed);
        Assert.Same(rig.Vm.Settings, routed.Modal);
        Assert.Equal(Key.Enter, routed.Key);
        Assert.Equal("screen.library", rig.Tour.CurrentStep?.Id);
        Assert.True(rig.Tour.IsShowing);
        rig.Close();
    }

    [Fact]
    public void The_guide_host_is_the_last_child_of_the_root_grid()
    {
        var rig = new TourWindowRig();

        var host = Assert.IsType<Panel>(rig.RootGrid.Children[^1]);
        Assert.Equal("GuideHost", host.Name);
        Assert.IsType<GuideLayer>(Assert.Single(host.Children));
        rig.Close();
    }

    [Fact]
    public void Every_step_of_the_screen_chapter_finds_its_target()
    {
        var rig = new TourWindowRig();
        rig.Tour.StartChapter("screen");
        rig.Settle();

        // A step whose target is missing is skipped by the layer, so each step must still be the current one after
        // the window settles, with the spotlight on its target.
        foreach (var id in new[] { "screen.library", "screen.deck1", "screen.deck2", "screen.sync" })
        {
            Assert.Equal(id, rig.Tour.CurrentStep?.Id);
            Assert.True(rig.Tour.IsShowing);
            Assert.NotNull(rig.Spotlight.Target);
            rig.Tour.Next();
            rig.Settle();
        }

        Assert.False(rig.Tour.IsShowing);
        Assert.Contains("screen", rig.Tour.Progress.DoneChapters);
        rig.Close();
    }
}
