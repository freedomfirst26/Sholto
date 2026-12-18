using Sholto.Data;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.TestSupport;
using Xunit;

namespace Sholto.Interface.MainUI.Tests;

public class PhaseMeterViewModelTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());

    private static PhaseMeterFrame Frame(bool bothPlaying, bool locked) =>
        new(1, 4, 1, 4, true, 0, 0, 2, locked, bothPlaying);

    [Fact]
    public void The_strip_is_empty_until_both_decks_play()
    {
        var vm = new PhaseMeterViewModel(_bus);
        _bus.Publish(Frame(false, false));
        Assert.False(vm.ShowMeter);
        _bus.Publish(Frame(true, false));
        Assert.True(vm.ShowMeter);
    }

    [Fact]
    public void A_held_lock_keeps_the_strip_shown()
    {
        var vm = new PhaseMeterViewModel(_bus);
        _bus.Publish(Frame(false, true));
        Assert.True(vm.ShowMeter);
    }
}
