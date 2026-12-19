using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;
using Sholto.Data;

namespace Sholto.App.Audio;

/// <summary>One log line per <see cref="AudioTimingOptions.ReportInterval"/>: callbacks, callbacks over the deadline, the callback
/// time and the gap between callbacks as p50 / p99 / p99.9 / max, late wake-ups, and the garbage collector's pause time and collection
/// counts (a managed audio callback stops for every GC pause).</summary>
public sealed class AudioTimingReporter(IOptions<AudioTimingOptions> options, ILog log) : IAudioTimingReporter
{
    private readonly AudioTimingOptions _options = options.Value;
    private readonly ILog _log = log;
    private readonly object _gate = new();
    private Timer? _timer;
    private Func<AudioTimingSummary?>? _source;
    private TimeSpan _pauseAtLastReport;

    public void Start(Func<AudioTimingSummary?> source)
    {
        if (!_options.Enabled) return;
        lock (_gate)
        {
            _timer?.Dispose();
            _source = source;
            _pauseAtLastReport = GC.GetTotalPauseDuration();
            _timer = new Timer(_ => Report(), null, _options.ReportInterval, _options.ReportInterval);
        }
    }

    public void Stop()
    {
        lock (_gate)
        {
            if (_timer is null) return;
            _timer.Dispose();
            _timer = null;
        }
        Report();
    }

    private void Report()
    {
        AudioTimingSummary? summary;
        TimeSpan pause, pauseSince;
        lock (_gate)
        {
            summary = _source?.Invoke();
            pause = GC.GetTotalPauseDuration();
            pauseSince = pause - _pauseAtLastReport;
            _pauseAtLastReport = pause;
        }
        if (summary is null) return;
        _log.Info(Format(summary, pause, pauseSince, GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2)));
    }

    /// <summary>The line itself, split out so a test can pin its shape.</summary>
    internal string Format(AudioTimingSummary s, TimeSpan gcPauseTotal, TimeSpan gcPauseSinceLast, int gen0, int gen1, int gen2)
    {
        var line = new StringBuilder("audio timing: ");
        var c = CultureInfo.InvariantCulture;
        line.Append(c, $"{s.Callbacks} callbacks, {s.OverDeadline} over the {s.DeadlineMs:0.#} ms deadline; ");
        line.Append(c, $"callback ms p50 {s.Duration.P50Ms:0.00} p99 {s.Duration.P99Ms:0.00} p99.9 {s.Duration.P999Ms:0.00} max {s.Duration.MaxMs:0.00}; ");
        line.Append(c, $"wake-up gap ms p50 {s.Gaps.P50Ms:0.00} p99 {s.Gaps.P99Ms:0.00} max {s.Gaps.MaxMs:0.00}, ");
        line.Append(c, $"{s.LateCallbacks} late (gap over {_options.LateGapBufferMultiple:0.#}x buffer) ");
        if (s.AudioThreadAllocatedBytes >= 0) line.Append(c, $"| audio thread allocated +{s.AudioThreadAllocatedBytes} B since its first callback ");
        line.Append(c, $"| GC pause {gcPauseTotal.TotalMilliseconds:0} ms total (+{gcPauseSinceLast.TotalMilliseconds:0} this interval), collections gen0={gen0} gen1={gen1} gen2={gen2}");
        return line.ToString();
    }
}
