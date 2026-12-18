using Microsoft.Extensions.Options;

using Sholto.App.BeatTracking.Tracking;

namespace Sholto.App.BeatTracking.Tests;

public sealed class BeatRunOptionsFactoryTests
{
    [Fact]
    public void A_deck_load_uses_all_cores_but_one_by_default()
    {
        var run = new BeatRunOptionsFactory(Options.Create(new BeatTrackerOptions())).Create(false, CancellationToken.None);
        Assert.Equal(Math.Max(1, Environment.ProcessorCount - 1), run.MaxDegreeOfParallelism);
    }

    [Fact]
    public void A_batch_run_is_unlimited_so_the_idle_scheduler_decides()
    {
        var run = new BeatRunOptionsFactory(Options.Create(new BeatTrackerOptions())).Create(true, CancellationToken.None);
        Assert.Equal(-1, run.MaxDegreeOfParallelism);
    }

    [Fact]
    public void Configured_thread_counts_and_the_token_are_used()
    {
        using var cts = new CancellationTokenSource();
        var factory = new BeatRunOptionsFactory(Options.Create(new BeatTrackerOptions { MaxThreads = 3, BatchThreads = 2 }));
        Assert.Equal(3, factory.Create(false, cts.Token).MaxDegreeOfParallelism);
        var batch = factory.Create(true, cts.Token);
        Assert.Equal(2, batch.MaxDegreeOfParallelism);
        Assert.Equal(cts.Token, batch.CancellationToken);
    }
}
