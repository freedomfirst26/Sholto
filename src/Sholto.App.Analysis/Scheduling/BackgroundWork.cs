using Microsoft.Extensions.Options;

namespace Sholto.App.Analysis.Scheduling;

/// <summary>Runs background work on <see cref="BackgroundTaskScheduler"/>'s idle threads, which start on first use.
/// With <see cref="BackgroundWorkOptions.Enabled"/> off it falls back to the thread pool.</summary>
public sealed class BackgroundWork(IOptions<BackgroundWorkOptions> options, IThreadScheduling scheduling) : IBackgroundWork
{
    private readonly BackgroundWorkOptions _options = options.Value;
    private readonly IThreadScheduling _scheduling = scheduling;
    private readonly Lazy<BackgroundTaskScheduler?> _scheduler = new(
        () => options.Value.Enabled ? new BackgroundTaskScheduler(options.Value.Threads, scheduling) : null,
        LazyThreadSafetyMode.ExecutionAndPublication);

    public Task RunAsync(Action work, CancellationToken ct = default) =>
        _scheduler.Value is { } s
            ? Task.Factory.StartNew(work, ct, TaskCreationOptions.DenyChildAttach, s)
            : Task.Run(work, ct);

    public Task<T> RunAsync<T>(Func<T> work, CancellationToken ct = default) =>
        _scheduler.Value is { } s
            ? Task.Factory.StartNew(work, ct, TaskCreationOptions.DenyChildAttach, s)
            : Task.Run(work, ct);
}
