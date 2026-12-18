using Microsoft.Extensions.Options;
using Sholto.Data;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests;

public class DropoutViewModelTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly HandClock _time = new();
    private readonly DropoutViewModel _vm;

    public DropoutViewModelTests() =>
        _vm = new DropoutViewModel(_bus, new ImmediateAppThread(), _time, Options.Create(new DropoutDisplayOptions()));

    private void Tear() => _bus.Publish(new AudioDropout(_time.GetUtcNow(), DropoutSource.StreamXrun, TimeSpan.FromMilliseconds(500)));

    [Fact]
    public void Calm_until_the_first_dropout()
    {
        Assert.False(_vm.IsFlashing);
        Assert.False(_vm.HasRecent);
        Assert.Equal("Audio dropouts: none", _vm.Tooltip);
    }

    [Fact]
    public void A_dropout_flashes_and_counts_with_the_time_in_the_tooltip()
    {
        Tear();

        Assert.True(_vm.IsFlashing);
        Assert.True(_vm.HasRecent);
        Assert.Equal("1", _vm.CountText);
        Assert.Equal($"Audio dropouts: 1 in the last minute (last at {_time.GetUtcNow().ToLocalTime():HH:mm:ss})", _vm.Tooltip);
    }

    [Fact]
    public void The_flash_ends_after_a_second_and_a_half_but_the_count_stays_for_a_minute()
    {
        Tear();
        _time.Advance(TimeSpan.FromSeconds(2));
        _vm.Refresh();
        Tear();
        _time.Advance(TimeSpan.FromSeconds(1.6));
        _vm.Refresh();

        Assert.False(_vm.IsFlashing);
        Assert.Equal("2", _vm.CountText);

        _time.Advance(TimeSpan.FromSeconds(58));
        _vm.Refresh();
        Assert.Equal("1", _vm.CountText);

        _time.Advance(TimeSpan.FromSeconds(10));
        _vm.Refresh();
        Assert.False(_vm.HasRecent);
        Assert.StartsWith("Audio dropouts: none in the last minute (last at ", _vm.Tooltip);
    }

    [Fact]
    public void Defaults_of_the_display_options()
    {
        var options = new DropoutDisplayOptions();

        Assert.Equal(TimeSpan.FromSeconds(1.5), options.FlashDuration);
        Assert.Equal(TimeSpan.FromMinutes(1), options.CountWindow);
        Assert.Equal(TimeSpan.FromMilliseconds(250), options.RefreshInterval);
    }

    /// <summary>A clock a test moves by hand; its timers never fire (the test calls Refresh itself).</summary>
    private sealed class HandClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 16, 21, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) => new NoTimer();
    }

    private sealed class NoTimer : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
