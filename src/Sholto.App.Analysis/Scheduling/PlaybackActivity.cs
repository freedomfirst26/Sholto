namespace Sholto.App.Analysis.Scheduling;

/// <summary>One flag per deck, "any deck playing" derived from them. Written from the app thread, read from anywhere.</summary>
public sealed class PlaybackActivity : IPlaybackActivity, IPlaybackActivityReporter
{
    private readonly object _gate = new();
    private int _playingMask;
    private TaskCompletionSource _idle;

    public PlaybackActivity() => _idle = Completed();

    public bool IsPlaying
    {
        get { lock (_gate) return _playingMask != 0; }
    }

    public event Action<bool>? Changed;

    public void SetDeckPlaying(int deck, bool playing)
    {
        bool? flipped = null;
        lock (_gate)
        {
            var wasPlaying = _playingMask != 0;
            var bit = 1 << deck;
            _playingMask = playing ? _playingMask | bit : _playingMask & ~bit;
            var isPlaying = _playingMask != 0;
            if (isPlaying == wasPlaying) return;
            flipped = isPlaying;
            if (isPlaying) _idle = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            else _idle.TrySetResult();
        }
        Changed?.Invoke(flipped.Value);
    }

    public Task WaitUntilIdleAsync(CancellationToken ct = default)
    {
        Task idle;
        lock (_gate) idle = _idle.Task;
        return idle.IsCompleted ? idle : idle.WaitAsync(ct);
    }

    private TaskCompletionSource Completed()
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        done.SetResult();
        return done;
    }
}
