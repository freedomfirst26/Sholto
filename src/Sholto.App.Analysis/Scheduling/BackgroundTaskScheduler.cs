using System.Collections.Concurrent;

namespace Sholto.App.Analysis.Scheduling;

/// <summary>A task scheduler over a few dedicated threads that put themselves in the idle scheduling class. The shared
/// thread pool cannot be lowered (UI continuations run there too), so work meant to yield to everything else
/// runs here.</summary>
public sealed class BackgroundTaskScheduler : TaskScheduler
{
    private readonly BlockingCollection<Task> _queue = [];
    private readonly Thread[] _threads;

    public BackgroundTaskScheduler(int threads, IThreadScheduling scheduling)
    {
        _threads = new Thread[Math.Max(1, threads)];
        for (var i = 0; i < _threads.Length; i++)
        {
            var name = $"sholto-bg-{i + 1}";
            _threads[i] = new Thread(() =>
            {
                scheduling.NameCurrentThread(name);
                scheduling.SetCurrentThreadIdle();
                foreach (var task in _queue.GetConsumingEnumerable()) TryExecuteTask(task);
            })
            { IsBackground = true, Name = name };
            _threads[i].Start();
        }
    }

    public override int MaximumConcurrencyLevel => _threads.Length;

    protected override void QueueTask(Task task) => _queue.Add(task);

    // Never inline: the caller is by definition not one of the idle threads.
    protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued) => false;

    protected override IEnumerable<Task> GetScheduledTasks() => _queue.ToArray();
}
