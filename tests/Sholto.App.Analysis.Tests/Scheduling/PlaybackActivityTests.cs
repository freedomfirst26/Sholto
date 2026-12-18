using Sholto.App.Analysis.Scheduling;

namespace Sholto.App.Analysis.Tests.Scheduling;

public class PlaybackActivityTests
{
    [Fact]
    public void Is_playing_while_any_deck_plays()
    {
        var activity = new PlaybackActivity();
        activity.SetDeckPlaying(0, true);
        activity.SetDeckPlaying(1, true);
        activity.SetDeckPlaying(0, false);
        Assert.True(activity.IsPlaying);
        activity.SetDeckPlaying(1, false);
        Assert.False(activity.IsPlaying);
    }

    [Fact]
    public void Raises_changed_only_when_any_deck_playing_flips()
    {
        var activity = new PlaybackActivity();
        var seen = new List<bool>();
        activity.Changed += seen.Add;
        activity.SetDeckPlaying(0, true);
        activity.SetDeckPlaying(1, true);
        activity.SetDeckPlaying(1, false);
        activity.SetDeckPlaying(0, false);
        Assert.Equal([true, false], seen);
    }

    [Fact]
    public void Wait_completes_at_once_when_idle()
    {
        Assert.True(new PlaybackActivity().WaitUntilIdleAsync().IsCompleted);
    }

    [Fact]
    public async Task Wait_completes_when_the_last_deck_stops()
    {
        var activity = new PlaybackActivity();
        activity.SetDeckPlaying(0, true);
        var wait = activity.WaitUntilIdleAsync();
        Assert.False(wait.IsCompleted);
        activity.SetDeckPlaying(0, false);
        await wait.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Wait_honours_cancellation()
    {
        var activity = new PlaybackActivity();
        activity.SetDeckPlaying(0, true);
        using var cts = new CancellationTokenSource();
        var wait = activity.WaitUntilIdleAsync(cts.Token);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => wait);
    }
}
