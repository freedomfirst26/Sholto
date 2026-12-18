using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.Data;

namespace Sholto.App.VocalClash;

/// <summary>See <see cref="IVocalClashMonitor"/>. Runs only while both decks play; either deck being scrubbed or scratched freezes it. Allocates only when it publishes.</summary>
public sealed class VocalClashMonitor(
    IFrameClock clock, IDecks decks, IDeckVocalSnapshotReader reader, IVocalClashForecaster forecaster,
    IEventPublisher publisher, IOptions<VocalClashOptions> options) : IVocalClashMonitor
{
    private const int Order = 11;

    private readonly IFrameClock _clock = clock;
    private readonly IDecks _decks = decks;
    private readonly IDeckVocalSnapshotReader _reader = reader;
    private readonly IVocalClashForecaster _forecaster = forecaster;
    private readonly IEventPublisher _publisher = publisher;
    private readonly double _tolerance = options.Value.SpanToleranceSec;
    private bool _disposed;
    private bool _published;
    private VocalClashWarning _lastWarning;
    private VocalClashSpan[] _last1 = [];
    private VocalClashSpan[] _last2 = [];

    public void Start() => _clock.Subscribe(this, Order);

    public void OnFrame(DateTime now)
    {
        if (_disposed) return;
        var s1 = _reader.Read(_decks.Deck1);
        var s2 = _reader.Read(_decks.Deck2);
        if (s1.Frozen || s2.Frozen) return;

        if (!(s1.Playing && s2.Playing))
        {
            PublishIfChanged(default, [], []);
            return;
        }

        var bpm = s1.Bpm > 0 ? s1.Bpm : s2.Bpm;
        var f = _forecaster.Forecast(s1, s2, bpm);
        var warning = new VocalClashWarning(f.State, f.BarsToClash, f.BeatsToClash, f.ClashBars, f.UnknownDeck);
        PublishIfChanged(warning, f.Deck1, f.Deck2, f.Live);
    }

    private void PublishIfChanged(VocalClashWarning warning, ClashSpanBuffer b1, ClashSpanBuffer b2, bool live)
    {
        var first = !_published;
        _published = true;
        var changed1 = first || SpansChanged(_last1, b1, live);
        var changed2 = first || SpansChanged(_last2, b2, live);
        if (changed1) { _last1 = ToArray(b1, live); _publisher.Publish(new VocalClashSpansChanged(0, _last1)); }
        if (changed2) { _last2 = ToArray(b2, live); _publisher.Publish(new VocalClashSpansChanged(1, _last2)); }
        if (first || warning != _lastWarning)
        {
            _lastWarning = warning;
            _publisher.Publish(warning);
        }
    }

    private void PublishIfChanged(VocalClashWarning warning, VocalClashSpan[] s1, VocalClashSpan[] s2)
    {
        var first = !_published;
        _published = true;
        if (first || _last1.Length != 0) { _last1 = s1; _publisher.Publish(new VocalClashSpansChanged(0, s1)); }
        if (first || _last2.Length != 0) { _last2 = s2; _publisher.Publish(new VocalClashSpansChanged(1, s2)); }
        if (first || warning != _lastWarning)
        {
            _lastWarning = warning;
            _publisher.Publish(warning);
        }
    }

    private bool SpansChanged(VocalClashSpan[] last, ClashSpanBuffer now, bool live)
    {
        if (last.Length != now.Count) return true;
        for (var i = 0; i < last.Length; i++)
        {
            if (last[i].Live != live
                || Math.Abs(last[i].StartSec - now.Start(i)) >= _tolerance
                || Math.Abs(last[i].EndSec - now.End(i)) >= _tolerance) return true;
        }
        return false;
    }

    private VocalClashSpan[] ToArray(ClashSpanBuffer b, bool live)
    {
        if (b.Count == 0) return [];
        var a = new VocalClashSpan[b.Count];
        for (var i = 0; i < a.Length; i++) a[i] = new VocalClashSpan(b.Start(i), b.End(i), live);
        return a;
    }

    /// <summary>The clock cannot unsubscribe; stop ticking instead.</summary>
    public void Dispose() => _disposed = true;
}
