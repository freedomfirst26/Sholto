using Microsoft.Extensions.Options;
using Sholto.Data;

namespace Sholto.App.Audio.Dropouts;

/// <summary>Logs every report and publishes an <see cref="AudioDropout"/> onto the app thread, one per
/// <see cref="DropoutOptions.MergeWindow"/>, so the same tear noticed by two detectors is one dropout.</summary>
public sealed class DropoutReporter(IAppThread appThread, IEventPublisher publisher, TimeProvider time, IOptions<DropoutOptions> options, ILog log)
    : IDropoutReporter
{
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _publisher = publisher;
    private readonly TimeProvider _time = time;
    private readonly DropoutOptions _options = options.Value;
    private readonly ILog _log = log;
    private readonly object _gate = new();
    private DateTimeOffset _lastPublished = DateTimeOffset.MinValue;

    public void Report(DropoutSource source, TimeSpan lookback, int count)
    {
        if (count <= 0) return;
        var now = _time.GetUtcNow();
        bool publish;
        lock (_gate)
        {
            publish = now - _lastPublished >= _options.MergeWindow;
            if (publish) _lastPublished = now;
        }
        _log.Info($"dropout: {Describe(source)} +{count}{(publish ? "" : " (same tear as the last one)")}");
        if (!publish) return;
        var dropout = new AudioDropout(now, source, lookback);
        _appThread.Post(() => _publisher.Publish(dropout));
    }

    internal string Describe(DropoutSource source) => source switch
    {
        DropoutSource.LateCallback => "late audio callback",
        DropoutSource.StreamXrun => "PipeWire xrun on Sholto's stream",
        DropoutSource.SinkXrun => "PipeWire xrun on the output device or its driver",
        _ => source.ToString(),
    };
}
