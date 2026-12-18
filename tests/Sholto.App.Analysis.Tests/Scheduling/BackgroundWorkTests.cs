using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;

namespace Sholto.App.Analysis.Tests.Scheduling;

public class BackgroundWorkTests
{
    [Fact]
    public async Task Runs_on_dedicated_threads_that_were_dropped_to_idle()
    {
        var scheduling = new RecordingThreadScheduling();
        var work = new BackgroundWork(Options.Create(new BackgroundWorkOptions { Threads = 2 }), scheduling);

        var thread = await work.RunAsync(() => Environment.CurrentManagedThreadId);

        Assert.Contains(thread, scheduling.Idled);
        Assert.All(scheduling.Named, name => Assert.StartsWith("sholto-bg-", name));
        Assert.False(Thread.CurrentThread.IsThreadPoolThread && thread == Environment.CurrentManagedThreadId);
    }

    [Fact]
    public async Task Returns_the_result_and_runs_actions()
    {
        var work = new BackgroundWork(Options.Create(new BackgroundWorkOptions()), new RecordingThreadScheduling());
        var ran = false;
        await work.RunAsync(() => ran = true);
        Assert.True(ran);
        Assert.Equal(42, await work.RunAsync(() => 42));
    }

    [Fact]
    public async Task Disabled_uses_the_thread_pool_and_starts_no_idle_threads()
    {
        var scheduling = new RecordingThreadScheduling();
        var work = new BackgroundWork(Options.Create(new BackgroundWorkOptions { Enabled = false }), scheduling);
        var onPool = await work.RunAsync(() => Thread.CurrentThread.IsThreadPoolThread);
        Assert.True(onPool);
        Assert.Empty(scheduling.Idled);
    }

    [Fact]
    public async Task Faults_surface_to_the_awaiter()
    {
        var work = new BackgroundWork(Options.Create(new BackgroundWorkOptions()), new RecordingThreadScheduling());
        await Assert.ThrowsAsync<InvalidOperationException>(() => work.RunAsync(new Func<int>(() => throw new InvalidOperationException())));
    }
}
