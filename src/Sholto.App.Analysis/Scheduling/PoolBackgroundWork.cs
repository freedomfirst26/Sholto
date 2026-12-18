namespace Sholto.App.Analysis.Scheduling;

/// <summary>Background work on the shared thread pool at normal priority: the behaviour before idle threads, and the
/// default wherever a harness or a test does not hand in anything else.</summary>
public sealed class PoolBackgroundWork : IBackgroundWork
{
    public Task RunAsync(Action work, CancellationToken ct = default) => Task.Run(work, ct);

    public Task<T> RunAsync<T>(Func<T> work, CancellationToken ct = default) => Task.Run(work, ct);
}
