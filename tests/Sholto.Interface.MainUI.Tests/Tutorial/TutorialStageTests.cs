using Sholto.Data;
using Sholto.Interface.Faceplate.ViewModels;
using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>What the tour watches: search, typed text, each deck's tuner and the controller guide.</summary>
[Collection(MainViewModelCollection.Name)]
public class TutorialStageTests
{
    private readonly MainViewModelRig _rig = new();
    private readonly FaceplateGuideCoordinator _coordinator = new(new CollapseToIconSequence(new FakeFrameClock(),
        new FixedMotionPreference(false), new CollapseToIconOptions("faceplate", new CollapseToIconTimingsFactory().Standard()),
        new AlwaysHintPolicy()));
    private readonly CountingDriverFactory _drivers = new();
    private readonly TutorialStage _stage;
    private int _changes;

    public TutorialStageTests()
    {
        _stage = new TutorialStage(_rig.Vm.Glance, _rig.Vm.Deck1, _rig.Vm.Deck2, _coordinator, _drivers);
        _stage.Changed += () => _changes++;
    }

    [Fact]
    public void Changed_fires_and_IsSearchOpen_follows_when_search_opens()
    {
        Assert.False(_stage.IsSearchOpen);

        _rig.Vm.Glance.Open();

        Assert.True(_stage.IsSearchOpen);
        Assert.True(_changes > 0);
    }

    [Fact]
    public void HasSearchQuery_follows_the_typed_text()
    {
        _rig.Vm.Glance.Open();
        _changes = 0;

        _rig.Vm.Glance.Query = "   ";
        Assert.False(_stage.HasSearchQuery);

        _rig.Vm.Glance.Query = "bassline";
        Assert.True(_stage.HasSearchQuery);
        Assert.True(_changes > 0);
    }

    [Fact]
    public void IsTunerOpen_follows_each_deck()
    {
        _rig.Bus.Publish(new DeckEditChanged(1, true, false, false));

        Assert.False(_stage.IsTunerOpen(0));
        Assert.True(_stage.IsTunerOpen(1));
        Assert.True(_changes > 0);

        _rig.Bus.Publish(new DeckEditChanged(0, true, false, false));
        Assert.True(_stage.IsTunerOpen(0));
    }

    [Fact]
    public void Faceplate_is_null_until_attached_then_built_once()
    {
        Assert.Null(_stage.Faceplate);

        var faceplate = _rig.NewFaceplate();
        _coordinator.AttachFaceplate(faceplate);
        var built = _stage.Faceplate;
        _coordinator.IsFaceplateOpen = true;
        _coordinator.IsFaceplateOpen = false;

        Assert.NotNull(built);
        Assert.Same(built, _stage.Faceplate);
        Assert.Equal(1, _drivers.Count);
        Assert.True(_changes > 0);
    }

    [Fact]
    public void A_faceplate_attached_before_the_stage_is_built_at_construction()
    {
        _coordinator.AttachFaceplate(_rig.NewFaceplate());
        var drivers = new CountingDriverFactory();

        var stage = new TutorialStage(_rig.Vm.Glance, _rig.Vm.Deck1, _rig.Vm.Deck2, _coordinator, drivers);

        Assert.NotNull(stage.Faceplate);
        Assert.Equal(1, drivers.Count);
    }

    private sealed class CountingDriverFactory : IFaceplateStepDriverFactory
    {
        public int Count { get; private set; }

        public ITutorialFaceplate Create(FaceplateViewModel faceplate)
        {
            Count++;
            return new FaceplateStepDriver(faceplate);
        }
    }
}
