using Microsoft.Extensions.Options;
using Sholto.Data;
using Sholto.App.Decks;

namespace Sholto.App.Performance;

/// <summary>See <see cref="IMagnetSnap"/>. Computed from jog recency, which is why it reads
/// <see cref="IJogRecencyReader"/>.</summary>
public sealed class MagnetSnap : IMagnetSnap
{
    private readonly IDecks _decks;
    private readonly IJogRecencyReader _recency;
    private readonly IBeatPositionReader _positions;
    private readonly IFrameClock _clock;
    private readonly MagnetismOptions _options;
    private readonly ILog _log;
    private readonly IBarPhaseError _barPhase;
    private const double TempoMatchTolerance = 1e-4;
    private const double MidiSteps = 127;
    private const double MinSeekSec = 0.002;
    private MagnetLink _lastLink;
    private bool _locked;
    private DateTime _lockedAt;
    private bool _quantizeFired;
    private bool _centreFired;
    private DateTime? _centreSince;
    private double _bpm1 = double.NaN, _bpm2 = double.NaN;
    private DateTime _tempoTouchAt = DateTime.MinValue;
    private IDeckSession? _follower, _leader;
    private DateTime _holdAt, _settleUntil;
    private double _followerPos, _leaderPos, _faderAtLock = double.NaN, _nudge;

    public MagnetSnap(IDecks decks, IJogRecencyReader recency, IBeatPositionReader positions, IFrameClock clock, IOptions<MagnetismOptions> options, ILog log, IBarPhaseError barPhase)
    {
        _decks = decks;
        _recency = recency;
        _positions = positions;
        _clock = clock;
        _options = options.Value;
        _log = log;
        _barPhase = barPhase;
    }

    public event Action<MagnetLink>? LinkChanged;

    /// <summary>True while the magnet is holding the follower slaved to the leader.</summary>
    public bool IsLocked => _locked;

    /// <summary>Holds the lock for one tick: unlocks (returns true) when the user takes the follower back or either deck stops
    /// playing normally; otherwise slaves the follower's tempo to the leader's and nudges its rate so the bar phase stays at about 0.
    /// A seek on the leader alone is followed by a re-align; a seek on the follower alone unlocks. Allocation-free.</summary>
    private bool LockBroken()
    {
        var follower = _follower;
        var leader = _leader;
        if (follower is null || leader is null) return true;
        if (!follower.HasAnalysis || !leader.HasAnalysis) return true;
        if (follower.IsScratching || leader.IsScratching) return true;
        if (!follower.Loading.IsPlaying || !leader.Loading.IsPlaying) return true;
        if (follower.Looping.ActiveLoop is not null || leader.Looping.ActiveLoop is not null) return true;
        if (JogAt(follower) > _lockedAt || JogAt(leader) > _lockedAt) return true;
        if (FaderMoved(follower)) return true;

        double leaderBpm = leader.EffectiveBpm;
        if (leaderBpm <= 0 || follower.SourceBpm <= 0) return true;

        var now = _clock.Now;
        double dt = Math.Max((now - _holdAt).TotalSeconds, 0);
        _holdAt = now;
        double followerPos = follower.PlaybackSeconds;
        double leaderPos = leader.PlaybackSeconds;
        bool settling = now < _settleUntil;
        bool leaderJumped = false;
        if (!settling && dt > 0)
        {
            if (Jumped(followerPos - _followerPos, dt * PlaybackRate(follower))) return true;
            leaderJumped = Jumped(leaderPos - _leaderPos, dt * PlaybackRate(leader));
        }
        _followerPos = followerPos;
        _leaderPos = leaderPos;

        var pf = _positions.Read(follower);
        var pl = _positions.Read(leader);
        double target = leaderBpm;
        if (pf.Valid && pl.Valid)
        {
            double errMs = _barPhase.Ms(pf, pl, leaderBpm);
            if (leaderJumped)
            {
                // The leader beat-jumped: carry the follower to the leader's bar phase and keep the lock.
                follower.Transport.SeekRelative(_barPhase.Beats(pf, pl) * 60.0 / follower.SourceBpm);
                _settleUntil = now + _options.LockSettle;
                _nudge = 0;
            }
            else if (!settling)
            {
                if (Math.Abs(errMs) > _options.HoldBreakMs) return true;
                double want = Math.Clamp(errMs * _options.HoldGainPerMs, -_options.HoldNudgeCap, _options.HoldNudgeCap);
                _nudge += (want - _nudge) * (1 - Math.Exp(-dt / _options.HoldSmoothSec));
                target = leaderBpm * (1 + _nudge);
            }
        }
        follower.MatchEffectiveBpm(target);
        // Our own tempo writes are not user tempo touches.
        _bpm1 = _decks.Deck1.EffectiveBpm;
        _bpm2 = _decks.Deck2.EffectiveBpm;

        // The follower's fader could not reach the leader (out of range): the lock cannot hold.
        double followerBpm = follower.EffectiveBpm;
        return Math.Abs(followerBpm - leaderBpm) / Math.Max(leaderBpm, followerBpm) > 2 * _options.HoldNudgeCap + TempoMatchTolerance;
    }

    private DateTime JogAt(IDeckSession deck) => ReferenceEquals(deck, _decks.Deck1) ? _recency.LastJogAt1 : _recency.LastJogAt2;

    private bool Jumped(double movedSec, double expectedSec) => Math.Abs(movedSec - expectedSec) * 1000.0 > _options.SeekDetectMs;

    /// <summary>The follower's physical tempo fader moved by more than the soft-takeover dead zone since the lock.</summary>
    private bool FaderMoved(IDeckSession follower)
    {
        double now = follower.PhysicalTempoPosition;
        if (double.IsNaN(now)) return false;
        // The first reading after a lock is the baseline, not a move.
        if (double.IsNaN(_faderAtLock))
        {
            _faderAtLock = now;
            return false;
        }
        // Whole MIDI steps: a one-step wobble is noise; two or more is the user.
        double steps = Math.Abs(Math.Round(now * MidiSteps) - Math.Round(_faderAtLock * MidiSteps));
        return steps > Math.Round(_options.TempoUnlockDeadZone * MidiSteps);
    }

    /// <summary>
    /// Magnet-lock eligibility. True iff both decks have completed basic analysis (BPM + beat grid), both
    /// are actually playing, neither is scratching, their <em>playback</em> BPMs (source x multiplier x tempo
    /// fader) are within <see cref="MagnetismOptions.BpmEligibilityTolerance"/>, and the user isn't rotating
    /// <em>both</em> jog wheels at once (a dual-jog gesture is deliberate; the magnet holds off).
    /// </summary>
    private bool IsBpmEligible()
    {
        var deck1 = _decks.Deck1;
        var deck2 = _decks.Deck2;
        if (!deck1.HasAnalysis || !deck2.HasAnalysis) return false;
        if (!deck1.Loading.IsPlaying || !deck2.Loading.IsPlaying) return false;
        // A scratching deck isn't a candidate for a magnetic beat-snap —
        // Quantize()'s SeekRelative would yank the platter out from under
        // the user's hand mid-gesture. (Also covers the force-Play() a
        // paused deck gets while scratched: without this gate that alone
        // could newly satisfy "both decks playing" and fire a surprise snap.)
        if (deck1.IsScratching || deck2.IsScratching) return false;

        double eff1 = deck1.EffectiveBpm;
        double eff2 = deck2.EffectiveBpm;
        if (eff1 <= 0 || eff2 <= 0) return false;

        double diff = Math.Abs(eff1 - eff2) / Math.Max(eff1, eff2);
        if (diff > _options.BpmEligibilityTolerance) return false;

        // Both decks being jogged simultaneously → user is in the middle of
        // a manual adjustment, don't surprise them with a lock.
        if (_recency.BothDecksActivelyJogging) return false;

        return true;
    }

    public double Factor()
    {
        if (!IsBpmEligible()) return 0;
        var deck1 = _decks.Deck1;
        var deck2 = _decks.Deck2;
        var p1 = _positions.Read(deck1);
        var p2 = _positions.Read(deck2);
        if (!p1.Valid || !p2.Valid) return 0;

        // The same bar-phase error the meter and the centre-zone snap use, wrapped to half a bar.
        double misalignBeats = Math.Abs(_barPhase.Beats(p1, p2));
        double t = Math.Min(misalignBeats / _options.PhaseWindowBeats, 1);
        return 1 - t * t * (3 - 2 * t);  // smoothstep, 1 at t=0 → 0 at t=1
    }

    public void Update()
    {
        // Publish the link state so the chain icon between the decks follows it.
        if (_locked && LockBroken())
        {
            // Re-arm both snap paths (centre zone and jog release) so the usual conditions can lock again.
            _locked = false;
            _quantizeFired = false;
            _centreFired = false;
        }
        var link = _locked ? MagnetLink.Locked : IsBpmEligible() ? MagnetLink.Eligible : MagnetLink.Off;
        if (link != _lastLink)
        {
            _lastLink = link;
            LinkChanged?.Invoke(link);
        }

        double f = Factor();

        if (f < _options.DisengageThreshold)
            _quantizeFired = false;  // user pulled them apart; re-arm

        // Fire once: greens visible + user let go of the jog for a beat.
        // Crucial gate: ignore if the user hasn't jogged at all this session
        // (LastJogAt = DateTime.MinValue), or if their last jog was so long ago
        // that "the user just let go" isn't a believable framing any more. This
        // is what stops two decks running at different tempos from triggering a
        // surprise seek every time their phases drift into alignment.
        var sinceJog = _clock.Now - _recency.LastJogAt;
        bool userRecentlyReleasedJog =
            _recency.LastJogAt != DateTime.MinValue
            && sinceJog > _options.JogIdleForQuantize
            && sinceJog < _options.JogRecencyForQuantize;

        if (!_quantizeFired
            && f >= _options.EngageThreshold
            && userRecentlyReleasedJog)
        {
            Quantize();
            _quantizeFired = true;
        }

        UpdateCentreZone();

        // Show greens whenever engaged AND we haven't snapped yet. Once snapped, the
        // visuals collapse — that's the "locked, hands off" signal.
        bool active = f >= _options.EngageThreshold && !_quantizeFired;
        _decks.Deck1.MagneticGlowSec = active ? _decks.Deck1.NearestDownbeatSec() : -1;
        _decks.Deck2.MagneticGlowSec = active ? _decks.Deck2.NearestDownbeatSec() : -1;
    }

    /// <summary>Centre-zone trigger: the bar-phase error (same value the phase meter shows) held within CentreSnapMs for CentreDwellMs snaps without a jog release.</summary>
    private void UpdateCentreZone()
    {
        var now = _clock.Now;
        var deck1 = _decks.Deck1;
        var deck2 = _decks.Deck2;
        TrackTempoTouches(deck1.EffectiveBpm, deck2.EffectiveBpm, now);

        var p1 = _positions.Read(deck1);
        var p2 = _positions.Read(deck2);
        double bpm = deck1.EffectiveBpm > 0 ? deck1.EffectiveBpm : deck2.EffectiveBpm;
        bool measurable = p1.Valid && p2.Valid && bpm > 0 && IsBpmEligible();
        double errMs = measurable ? Math.Abs(_barPhase.Ms(p1, p2, bpm)) : double.PositiveInfinity;

        bool jogMoving = _recency.LastJogAt != DateTime.MinValue && now - _recency.LastJogAt <= _recency.ActiveJogWindow;
        bool touched = _recency.LastJogAt > _lockedAt || _tempoTouchAt > _lockedAt;
        if (errMs > 2 * _options.CentreSnapMs || (touched && errMs > _options.CentreSnapMs)) _centreFired = false;

        bool inZone = errMs <= _options.CentreSnapMs && !jogMoving && _tempoTouchAt != now && !_locked && !_centreFired;
        if (!inZone)
        {
            _centreSince = null;
            return;
        }

        _centreSince ??= now;
        if ((now - _centreSince.Value).TotalMilliseconds < _options.CentreDwellMs) return;
        Quantize();
        _quantizeFired = true;
        _centreSince = null;
    }

    private void TrackTempoTouches(double bpm1, double bpm2, DateTime now)
    {
        if ((!double.IsNaN(_bpm1) && Math.Abs(bpm1 - _bpm1) > TempoMatchTolerance) || (!double.IsNaN(_bpm2) && Math.Abs(bpm2 - _bpm2) > TempoMatchTolerance)) _tempoTouchAt = now;
        _bpm1 = bpm1;
        _bpm2 = bpm2;
    }

    /// <summary>Snap the last-jogged deck to the reference deck — phase aligns
    /// the downbeats AND tempo-locks so the link actually holds. Without the
    /// tempo lock, a fraction-of-a-percent BPM difference (e.g. 176.5 vs 176.6)
    /// would let the decks drift apart immediately after the snap.</summary>
    private void Quantize()
    {
        var deck1 = _decks.Deck1;
        var deck2 = _decks.Deck2;
        IDeckSession adjusted, reference;
        if (_recency.LastJoggedDeck == 1 || _recency.LastJoggedDeck == 2)
        {
            adjusted  = _recency.LastJoggedDeck == 1 ? deck1 : deck2;
            reference = _recency.LastJoggedDeck == 1 ? deck2 : deck1;
        }
        else
        {
            // No jog history — pick whichever deck is further from its own downbeat
            // (the one with more error to correct).
            double e1 = Math.Abs(deck1.PlaybackSeconds - deck1.NearestDownbeatSec());
            double e2 = Math.Abs(deck2.PlaybackSeconds - deck2.NearestDownbeatSec());
            (adjusted, reference) = e1 > e2 ? (deck1, deck2) : (deck2, deck1);
        }

        SnapTo(adjusted, reference);
    }

    public bool SyncTo(int deck)
    {
        if (deck != 0 && deck != 1) return false;
        var adjusted = _decks.DeckFor(deck);
        var reference = _decks.DeckFor(1 - deck);
        if (!adjusted.HasAnalysis || !reference.HasAnalysis) return false;
        if (adjusted.IsScratching || reference.IsScratching) return false;
        if (reference.EffectiveBpm <= 0 || adjusted.EffectiveBpm <= 0) return false;
        if (_locked && ReferenceEquals(_follower, adjusted) && ReferenceEquals(_leader, reference))
        {
            // Already locked to this deck: a repeat press changes nothing.
            _quantizeFired = true;
            return true;
        }
        if (!SnapTo(adjusted, reference)) return true;  // other deck paused: tempo matched only
        // The deck is locked now: hide the green "about to snap" glow and don't let a later jog release re-fire.
        _quantizeFired = true;
        return true;
    }

    /// <summary>Tempo-match <paramref name="adjusted"/> to <paramref name="reference"/>, then seek it so its
    /// grid phase equals the reference's.</summary>
    private bool SnapTo(IDeckSession adjusted, IDeckSession reference)
    {
        // 1) Tempo-lock: pull the adjusted deck's EffectiveBpm onto the reference.
        adjusted.MatchEffectiveBpm(reference.EffectiveBpm);
        // A paused reference has no phase to match: tempo only, no seek, no lock.
        if (!reference.Loading.IsPlaying) return false;

        // 2) Phase-snap by the bar-phase error (the meter's value), wrapped to the shortest way (half a bar),
        //    in the adjusted deck's own track seconds.
        double delta;
        var pa = _positions.Read(adjusted);
        var pr = _positions.Read(reference);
        if (pa.Valid && pr.Valid)
        {
            delta = _barPhase.Beats(pa, pr) * 60.0 / adjusted.SourceBpm;
        }
        else
        {
            // No beat grid to read: fall back to the nearest-downbeat offsets.
            double refPhase = reference.PlaybackSeconds - reference.NearestDownbeatSec();
            double adjDownbeat = adjusted.NearestDownbeatSec();
            if (adjDownbeat < 0 || reference.NearestDownbeatSec() < 0) return false;
            double refRate = PlaybackRate(reference);
            double adjRate = PlaybackRate(adjusted);
            double wallPhase = refRate > 0 ? refPhase / refRate : refPhase;
            delta = (adjDownbeat + wallPhase * (adjRate > 0 ? adjRate : 1)) - adjusted.PlaybackSeconds;
        }
        if (Math.Abs(delta) > MinSeekSec) adjusted.Transport.SeekRelative(delta);
        _locked = true;
        _lockedAt = _clock.Now;
        _follower = adjusted;
        _leader = reference;
        _holdAt = _lockedAt;
        _settleUntil = _lockedAt + _options.LockSettle;
        _followerPos = adjusted.PlaybackSeconds;
        _leaderPos = reference.PlaybackSeconds;
        _faderAtLock = adjusted.PhysicalTempoPosition;
        _nudge = 0;
        _centreFired = true;
        _bpm1 = _decks.Deck1.EffectiveBpm;   // our own tempo match is not a user tempo touch
        _bpm2 = _decks.Deck2.EffectiveBpm;
        _log.Info($"snap: delta={delta:F4}s | refBpm={reference.EffectiveBpm:F3} adjBpm={adjusted.EffectiveBpm:F3}");
        return true;
    }

    private double PlaybackRate(IDeckSession deck)
    {
        double source = deck.Analysis.Basic?.Bpm ?? 0;
        return source > 0 ? deck.EffectiveBpm / source : 1;
    }
}
