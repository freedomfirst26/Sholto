using Sholto.Data;
using Sholto.App.Decks;

namespace Sholto.App.Performance;

/// <summary>See <see cref="IPhaseMeter"/>. Publishes only when a beat number changes, the offset's presence flips, the nudged deck changes, or the offset moves by half a millisecond.</summary>
public sealed class PhaseMeter(IFrameClock clock, IDecks decks, IBeatPositionReader reader, IJogRecencyReader recency, IEventPublisher publisher, IBarPhaseError barPhase, IMagnetSnap magnet) : IPhaseMeter
{
    private const int Order = 10;
    private const double PublishStepMs = 0.5;
    private const double MsPerMinute = 60000.0;
    private const double TempoTouchBpm = 1e-4;

    private readonly IFrameClock _clock = clock;
    private readonly IDecks _decks = decks;
    private readonly IBeatPositionReader _reader = reader;
    private readonly IJogRecencyReader _recency = recency;
    private readonly IEventPublisher _publisher = publisher;
    private readonly IBarPhaseError _barPhase = barPhase;
    private readonly IMagnetSnap _magnet = magnet;
    private bool _disposed;
    private bool _published;
    private PhaseMeterFrame _last;
    private double _bpm1 = double.NaN, _bpm2 = double.NaN;
    private DateTime _tempoAt1 = DateTime.MinValue, _tempoAt2 = DateTime.MinValue;

    public void Start() => _clock.Subscribe(this, Order);

    public void OnFrame(DateTime now)
    {
        if (_disposed) return;

        var deck1 = _decks.Deck1;
        var deck2 = _decks.Deck2;
        var p1 = _reader.Read(deck1);
        var p2 = _reader.Read(deck2);
        TrackTempoTouches(deck1.EffectiveBpm, deck2.EffectiveBpm, now);

        double bpm = deck1.EffectiveBpm > 0 ? deck1.EffectiveBpm : deck2.EffectiveBpm;
        bool hasOffset = p1.Valid && p2.Valid && deck1.HasAnalysis && deck2.HasAnalysis && bpm > 0;
        double beats = 0, ms = 0;
        int nudged = NudgedDeck();
        if (hasOffset)
        {
            // Bar phase (0..1 through the bar), so the difference is to the nearest DOWNBEAT, not the nearest beat.
            var moving = nudged == 1 ? p1 : p2;
            var other = nudged == 1 ? p2 : p1;
            // Positive: the nudged deck is behind and must go forward (right). The right-hand deck is mirrored.
            beats = _barPhase.Beats(moving, other) * (nudged == 1 ? 1 : -1);
            ms = beats * MsPerMinute / bpm;
        }

        var frame = new PhaseMeterFrame(
            p1.Valid ? p1.BeatInBar : 0, p1.Valid ? p1.BeatsPerBar : 4,
            p2.Valid ? p2.BeatInBar : 0, p2.Valid ? p2.BeatsPerBar : 4,
            hasOffset, beats, ms, nudged, hasOffset && _magnet.IsLocked, deck1.IsPlaying && deck2.IsPlaying);

        if (_published && !Changed(frame)) return;
        _published = true;
        _last = frame;
        _publisher.Publish(frame);
    }

    private void TrackTempoTouches(double bpm1, double bpm2, DateTime now)
    {
        if (!double.IsNaN(_bpm1) && Math.Abs(bpm1 - _bpm1) > TempoTouchBpm) _tempoAt1 = now;
        if (!double.IsNaN(_bpm2) && Math.Abs(bpm2 - _bpm2) > TempoTouchBpm) _tempoAt2 = now;
        _bpm1 = bpm1;
        _bpm2 = bpm2;
    }

    /// <summary>The deck whose jog or tempo was touched most recently (1 or 2); deck 2 (the non-master deck) when neither was.</summary>
    private int NudgedDeck()
    {
        var at1 = _recency.LastJogAt1 > _tempoAt1 ? _recency.LastJogAt1 : _tempoAt1;
        var at2 = _recency.LastJogAt2 > _tempoAt2 ? _recency.LastJogAt2 : _tempoAt2;
        return at1 > at2 ? 1 : 2;
    }

    private bool Changed(in PhaseMeterFrame f) =>
        f.Deck1BeatInBar != _last.Deck1BeatInBar || f.Deck1BeatsPerBar != _last.Deck1BeatsPerBar
        || f.Deck2BeatInBar != _last.Deck2BeatInBar || f.Deck2BeatsPerBar != _last.Deck2BeatsPerBar
        || f.HasOffset != _last.HasOffset || f.Locked != _last.Locked || f.BothPlaying != _last.BothPlaying || f.NudgedDeck != _last.NudgedDeck
        || (f.HasOffset && Math.Abs(f.OffsetMs - _last.OffsetMs) >= PublishStepMs);

    /// <summary>The clock cannot unsubscribe; stop ticking instead.</summary>
    public void Dispose() => _disposed = true;
}
