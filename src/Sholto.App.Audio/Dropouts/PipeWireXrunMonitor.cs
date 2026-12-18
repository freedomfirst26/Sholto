using Microsoft.Extensions.Options;
using Sholto.Data;

namespace Sholto.App.Audio.Dropouts;

/// <summary>Reads the ERR column of <c>pw-top -b</c> for three nodes: Sholto's own stream, the device it plays to (its target) and the
/// driver of its graph (the row above its own, with no "+"). Device-side increases (target and driver) are reported as one dropout per
/// block; the stream's own increases are only logged (see <see cref="DropoutOptions.ShowStreamXruns"/>). Everything runs on the feed's
/// thread; the first reading of a node is its baseline, never a dropout.</summary>
public sealed class PipeWireXrunMonitor(
    IPwTopFeed feed, IPwTopRowFactory rows, IOwnStreamLocator locator, IDropoutReporter reporter, TimeProvider time,
    IOptions<DropoutOptions> options, ILog log) : IPipeWireXrunMonitor
{
    private readonly IPwTopFeed _feed = feed;
    private readonly IPwTopRowFactory _rows = rows;
    private readonly IOwnStreamLocator _locator = locator;
    private readonly IDropoutReporter _reporter = reporter;
    private readonly TimeProvider _time = time;
    private readonly DropoutOptions _options = options.Value;
    private readonly ILog _log = log;
    private readonly List<PwTopRow> _block = [];
    private readonly Dictionary<int, int> _baseline = [];
    private OwnStream? _stream;
    private DateTimeOffset _lastSearch = DateTimeOffset.MinValue;

    public void Start()
    {
        if (_options.WatchPipeWire) _feed.Start(OnLine);
    }

    public void Dispose() => _feed.Dispose();

    /// <summary>One line from pw-top; a header line closes the block of node lines before it.</summary>
    internal void OnLine(string line)
    {
        try
        {
            if (_rows.IsHeader(line)) EndBlock();
            else if (_rows.Create(line) is { } row) _block.Add(row);
        }
        catch (Exception ex)
        {
            _block.Clear();
            _log.Warn($"xrun watch skipped a block: {ex.Message}");
        }
    }

    private void EndBlock()
    {
        if (_block.Count == 0) return;
        try { Evaluate(_block); }
        finally { _block.Clear(); }
    }

    private void Evaluate(List<PwTopRow> block)
    {
        if (_stream is null && !TryLocate()) return;
        var ownIndex = block.FindIndex(r => r.Id == _stream!.Id);
        if (ownIndex < 0)
        {
            _stream = null; // the device was reopened: the stream has a new id
            return;
        }
        var own = block[ownIndex];
        PwTopRow? driver = null;
        for (var i = ownIndex; i >= 0 && driver is null; i--)
            if (!block[i].IsFollower) driver = block[i];
        var sink = _stream!.TargetSink is { } name ? block.FirstOrDefault(r => r.Name == name) : null;

        var streamErrors = NewErrors(own);
        var sinkErrors = 0;
        foreach (var node in new[] { driver, sink }.OfType<PwTopRow>().DistinctBy(r => r.Id).Where(r => r.Id != own.Id))
            sinkErrors += NewErrors(node);
        if (streamErrors > 0)
            _log.Info($"pipewire stream xruns +{streamErrors} on Sholto's stream (device +{sinkErrors}){(_options.ShowStreamXruns || sinkErrors > 0 ? "" : ", not shown")}");
        // At most one dropout per block, however many nodes counted errors in it.
        if (sinkErrors > 0 && sinkErrors >= _options.MinDeviceXrunsPerBlock)
            _reporter.Report(DropoutSource.SinkXrun, _options.PipeWireLookback, sinkErrors);
        else if (streamErrors > 0 && _options.ShowStreamXruns)
            _reporter.Report(DropoutSource.StreamXrun, _options.PipeWireLookback, streamErrors);
    }

    /// <summary>How many xruns the node counted since the last block (0 on first sight or after a restart).</summary>
    private int NewErrors(PwTopRow row)
    {
        var added = _baseline.TryGetValue(row.Id, out var before) && row.Errors > before ? row.Errors - before : 0;
        _baseline[row.Id] = row.Errors;
        return added;
    }

    private bool TryLocate()
    {
        var now = _time.GetUtcNow();
        if (now - _lastSearch < _options.OwnStreamSearchInterval) return false;
        _lastSearch = now;
        _stream = _locator.Locate();
        if (_stream is not null) _log.Info($"watching PipeWire node {_stream.Id} (plays to {_stream.TargetSink ?? "the default device"}) for xruns");
        return _stream is not null;
    }
}
