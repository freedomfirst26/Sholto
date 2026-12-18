using Microsoft.Extensions.Options;
using Sholto.Data;

namespace Sholto.App.Audio.Dropouts;

/// <summary>Wraps the timing reporter: besides logging a line a minute, it reads the router's late-callback counter a few
/// times a second, on a timer thread, and reports each increase as a dropout. Nothing here runs on the audio thread.</summary>
public sealed class DropoutWatchingTimingReporter(IAudioTimingReporter inner, IDropoutReporter dropouts, IOptions<DropoutOptions> options)
    : IAudioTimingReporter
{
    private readonly IAudioTimingReporter _inner = inner;
    private readonly IDropoutReporter _dropouts = dropouts;
    private readonly DropoutOptions _options = options.Value;
    private readonly object _gate = new();
    private Timer? _timer;
    private Func<AudioTimingSummary?>? _source;
    private long _lateSeen;

    public void Start(Func<AudioTimingSummary?> source)
    {
        _inner.Start(source);
        lock (_gate)
        {
            _timer?.Dispose();
            _source = source;
            _lateSeen = source()?.LateCallbacks ?? 0;
            _timer = new Timer(_ => Poll(), null, _options.LateCallbackPollInterval, _options.LateCallbackPollInterval);
        }
    }

    public void Stop()
    {
        lock (_gate)
        {
            _timer?.Dispose();
            _timer = null;
        }
        _inner.Stop();
    }

    internal void PollNow() => Poll();

    private void Poll()
    {
        long added;
        lock (_gate)
        {
            if (_timer is null || _source?.Invoke() is not { } summary) return;
            // A new router (the output device was switched) counts from zero again.
            added = summary.LateCallbacks >= _lateSeen ? summary.LateCallbacks - _lateSeen : 0;
            _lateSeen = summary.LateCallbacks;
        }
        if (added > 0) _dropouts.Report(DropoutSource.LateCallback, _options.LateCallbackLookback, (int)Math.Min(added, int.MaxValue));
    }
}
