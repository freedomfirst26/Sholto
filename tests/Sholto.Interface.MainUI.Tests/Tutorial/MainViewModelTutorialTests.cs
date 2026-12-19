using Sholto.App.Audio;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>The main view model holds the tour, lists its menu as the last modal, and shows the guide only while a
/// step is up and no modal covers it.</summary>
[Collection(MainViewModelCollection.Name)]
public class MainViewModelTutorialTests
{
    private readonly FakeTutorialViewModelFactory _tours = new();

    private MainViewModel NewVm(ITutorialViewModelFactory? tours)
    {
        AvaloniaTestApp.EnsureStarted();
        return new TestMainViewModelFactory(tours).Create(new AudioFileDecoder([])).Vm;
    }

    private List<string?> Record(MainViewModel vm)
    {
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        return changed;
    }

    [Fact]
    public void Without_a_tutorial_factory_Tutorial_is_null_and_Modals_is_unchanged()
    {
        var vm = NewVm(null);

        Assert.Null(vm.Tutorial);
        Assert.Same(vm.TrackActions, vm.Modals[^1]);
        Assert.False(vm.ShowGuide);
    }

    [Fact]
    public void The_tour_menu_is_the_last_modal()
    {
        var vm = NewVm(_tours);

        Assert.Same(_tours.Tour, vm.Tutorial);
        Assert.Same(_tours.Tour!.Menu, vm.Modals[^1]);
        Assert.Same(vm.TrackActions, vm.Modals[^2]);
    }

    [Fact]
    public void The_tour_is_built_over_a_stage_of_the_same_search()
    {
        var vm = NewVm(_tours);

        vm.Glance.Open();

        Assert.True(_tours.Tour!.Stage.IsSearchOpen);
    }

    [Fact]
    public void ShowGuide_follows_the_tour()
    {
        var vm = NewVm(_tours);
        var changed = Record(vm);
        Assert.False(vm.ShowGuide);

        _tours.Tour!.IsShowing = true;

        Assert.True(vm.ShowGuide);
        Assert.Contains(nameof(MainViewModel.ShowGuide), changed);
        Assert.Contains(nameof(MainViewModel.IsGuideBlocked), changed);

        changed.Clear();
        _tours.Tour.IsShowing = false;

        Assert.False(vm.ShowGuide);
        Assert.Contains(nameof(MainViewModel.ShowGuide), changed);
    }

    [Fact]
    public void ShowGuide_is_false_while_a_modal_is_open()
    {
        var vm = NewVm(_tours);
        _tours.Tour!.IsShowing = true;
        var changed = Record(vm);

        vm.Settings.Open();

        Assert.True(vm.IsGuideBlocked);
        Assert.False(vm.ShowGuide);
        Assert.Contains(nameof(MainViewModel.ShowGuide), changed);

        changed.Clear();
        vm.Settings.Dismiss();

        Assert.False(vm.IsGuideBlocked);
        Assert.True(vm.ShowGuide);
        Assert.Contains(nameof(MainViewModel.ShowGuide), changed);
    }

    [Fact]
    public void The_faceplate_does_not_block_the_guide()
    {
        var vm = NewVm(_tours);
        _tours.Tour!.IsShowing = true;

        vm.IsFaceplateOpen = true;

        Assert.False(vm.IsGuideBlocked);
        Assert.True(vm.ShowGuide);
    }
}
