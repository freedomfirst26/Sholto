using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;
using Sholto.Data;

namespace Sholto.App.ExternalTools;

/// <summary>Stops the tracked batch processes when any deck starts playing and resumes them when every deck has stopped.
/// The signals go out on a thread-pool thread, never the one that raised the change (the app thread).</summary>
public sealed class BatchProcessPauser : IBatchProcessPauser
{
    private readonly IPlaybackActivity _playback;
    private readonly IBatchRunContext _batch;
    private readonly IProcessTreeSignaller _signals;
    private readonly bool _enabled;
    private readonly ILog _log;
    private readonly object _gate = new();
    private readonly HashSet<int> _tracked = [];
    private bool _frozen;

    public BatchProcessPauser(IPlaybackActivity playback, IBatchRunContext batch, IProcessTreeSignaller signals,
        IOptions<BackgroundWorkOptions> options, ILog log)
    {
        _playback = playback;
        _batch = batch;
        _signals = signals;
        _log = log;
        _enabled = options.Value.Enabled && options.Value.PauseBatchWhilePlaying;
        if (_enabled) _playback.Changed += _ => ThreadPool.QueueUserWorkItem(_ => Apply());
    }

    public IDisposable Track(int pid)
    {
        if (!_enabled || !_batch.InBatch) return _noTracking;
        lock (_gate)
        {
            _tracked.Add(pid);
            if (_frozen) Safely(() => _signals.Stop(pid));
        }
        return new Tracking(this, pid);
    }

    private void Apply()
    {
        lock (_gate)
        {
            var playing = _playback.IsPlaying;
            if (playing == _frozen) return;
            _frozen = playing;
            foreach (var pid in _tracked)
                Safely(() => { if (playing) _signals.Stop(pid); else _signals.Continue(pid); });
            if (_tracked.Count > 0)
                _log.Info($"batch analysis {(playing ? "paused" : "resumed")}: {_tracked.Count} process(es)");
        }
    }

    private void Safely(Action signal)
    {
        try { signal(); }
        catch (Exception ex) { _log.Warn($"could not signal an analysis process: {ex.Message}"); }
    }

    private readonly NoTracking _noTracking = new();

    private void Release(int pid)
    {
        lock (_gate) _tracked.Remove(pid);
    }

    private sealed class Tracking(BatchProcessPauser owner, int pid) : IDisposable
    {
        public void Dispose() => owner.Release(pid);
    }

    private sealed class NoTracking : IDisposable
    {
        public void Dispose() { }
    }
}
