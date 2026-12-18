using Microsoft.Extensions.Options;
using Sholto.Data;

namespace Sholto.App.VocalClash;

/// <summary>See <see cref="IVocalClashForecaster"/>. Works in real seconds from now (tau). Region intervals are kept unclipped at the near edge (tau may be negative) so a span in track seconds does not move while both decks play steadily.</summary>
public sealed class VocalClashForecaster(IOptions<VocalClashOptions> options) : IVocalClashForecaster
{
    private const int IntervalCapacity = 2048;
    private const double MinSpeed = 0.01;
    private const double Eps = 1e-9;
    private const double SecondsPerMinute = 60.0;
    private const int BeatsPerBar = 4;
    private const double NowTolSec = 0.02;

    private readonly VocalClashOptions _options = options.Value;
    private readonly ClashSpanBuffer _a = new(IntervalCapacity);
    private readonly ClashSpanBuffer _b = new(IntervalCapacity);
    private readonly ClashSpanBuffer _clash = new(IntervalCapacity);
    private readonly VocalClashForecast _result = new();

    public VocalClashForecast Forecast(in DeckVocalSnapshot deck1, in DeckVocalSnapshot deck2, double bpm)
    {
        if (deck1.Regions is null || deck2.Regions is null)
        {
            _result.Reset(VocalClashState.Unknown);
            _result.UnknownDeck = deck1.Regions is null ? 1 : 2;
            return _result;
        }

        var horizon = _options.MaxHorizonSec;
        if (bpm > 0) horizon = Math.Min(horizon, _options.HorizonBars * BeatsPerBar * SecondsPerMinute / bpm);

        Project(deck1, horizon, _a);
        Project(deck2, horizon, _b);
        Intersect(horizon);

        if (_clash.Count == 0)
        {
            _result.Reset(VocalClashState.None);
            return _result;
        }

        var live = deck1.Audible && deck2.Audible;
        var first0 = _clash.Start(0);
        var first1 = _clash.End(0);
        var start = Math.Max(first0, 0);
        var length = first1 - start;
        var barSec = bpm > 0 ? BeatsPerBar * SecondsPerMinute / bpm : 0;

        VocalClashState state;
        if (!live) state = VocalClashState.Potential;
        else if (start <= NowTolSec) state = VocalClashState.Now;
        else if (barSec > 0 && start <= _options.SoonBars * barSec + Eps) state = VocalClashState.Soon;
        else state = VocalClashState.Ahead;

        _result.Reset(state);
        _result.Live = live;
        _result.StartSec = start;
        _result.LengthSec = length;
        if (barSec > 0)
        {
            var beatSec = barSec / BeatsPerBar;
            _result.ClashBars = Math.Max(1, CeilBars(length, barSec));
            if (state != VocalClashState.Now)
            {
                _result.BarsToClash = CeilBars(start, barSec);
                if (start < barSec - Eps) _result.BeatsToClash = Math.Max(1, CeilBars(start, beatSec));
            }
        }

        MapSpans(deck1, _result.Deck1);
        MapSpans(deck2, _result.Deck2);
        return _result;
    }

    private int CeilBars(double sec, double unitSec) => (int)Math.Ceiling(sec / unitSec - 1e-6);

    /// <summary>Fills <paramref name="into"/> with the deck's vocal intervals in tau (unclipped at the near edge), up to the horizon.</summary>
    private void Project(in DeckVocalSnapshot d, double horizon, ClashSpanBuffer into)
    {
        into.Clear();
        var regions = d.Regions!;
        var speed = Math.Max(d.Speed, MinSpeed);
        var x0 = d.PositionSec;
        if (d.LoopStartSec is { } l0 && d.LoopEndSec is { } l1 && l1 > l0 && x0 >= l0 && x0 < l1)
        {
            var passLen = (l1 - l0) / speed;
            var baseTau = -(x0 - l0) / speed;
            for (var pass = 0; pass < _options.MaxLoopPasses && baseTau <= horizon; pass++, baseTau += passLen)
            {
                if (!AddWindow(regions, l0, l1, l0, l0, baseTau, speed, horizon, into)) return;
            }
            return;
        }

        var end = d.DurationSec > 0 ? d.DurationSec : double.PositiveInfinity;
        AddWindow(regions, 0, end, x0, x0, 0, speed, horizon, into);
    }

    /// <summary>Adds the regions inside the track window [w0, w1) as tau intervals. Tau is baseTau at track time <paramref name="origin"/>; regions ending before <paramref name="near"/> are skipped.</summary>
    private bool AddWindow(IReadOnlyList<VocalRegion> regions, double w0, double w1, double near, double origin, double baseTau, double speed, double horizon, ClashSpanBuffer into)
    {
        int lo = 0, hi = regions.Count;
        while (lo < hi)
        {
            var mid = (lo + hi) >> 1;
            if (regions[mid].EndSec > near) hi = mid; else lo = mid + 1;
        }

        for (var i = lo; i < regions.Count; i++)
        {
            var r = regions[i];
            var rs = Math.Max(r.StartSec, w0);
            var re = Math.Min(r.EndSec, w1);
            if (re <= rs) continue;
            var t0 = baseTau + (rs - origin) / speed;
            var t1 = baseTau + (re - origin) / speed;
            if (t0 > horizon) break;
            if (!into.Add(t0, t1)) return false;
        }
        return true;
    }

    /// <summary>Maps each clash (tau) back into the deck's own track seconds, folding through an active loop; identical spans (a looping deck repeating one) are kept once.</summary>
    private void MapSpans(in DeckVocalSnapshot d, ClashSpanBuffer into)
    {
        var speed = Math.Max(d.Speed, MinSpeed);
        var x0 = d.PositionSec;
        var looping = d.LoopStartSec is { } l0 && d.LoopEndSec is { } l1 && l1 > l0 && x0 >= l0 && x0 < l1;
        for (var i = 0; i < _clash.Count; i++)
        {
            double s, e;
            if (!looping)
            {
                s = x0 + speed * _clash.Start(i);
                e = x0 + speed * _clash.End(i);
            }
            else
            {
                var a = d.LoopStartSec!.Value;
                var b = d.LoopEndSec!.Value;
                var passLen = (b - a) / speed;
                var shift = (x0 - a) / speed;
                var ts = _clash.Start(i) + shift;
                var te = _clash.End(i) + shift;
                var passS = Math.Floor(ts / passLen + Eps);
                var passE = Math.Ceiling(te / passLen - Eps) - 1;
                s = a + speed * (ts - passS * passLen);
                e = passE > passS ? b : a + speed * (te - passS * passLen);
            }

            var dup = false;
            for (var k = 0; k < into.Count && !dup; k++)
                dup = Math.Abs(into.Start(k) - s) < 0.01 && Math.Abs(into.End(k) - e) < 0.01;
            if (!dup) into.Add(s, e);
        }
    }

    private void Intersect(double horizon)
    {
        _clash.Clear();
        int i = 0, j = 0;
        while (i < _a.Count && j < _b.Count)
        {
            var s = Math.Max(_a.Start(i), _b.Start(j));
            var e = Math.Min(_a.End(i), _b.End(j));
            if (e > s && e > 0 && Math.Max(s, 0) <= horizon)
            {
                if (_clash.Count > 0 && s - _clash.End(_clash.Count - 1) < Eps) _clash.SetLastEnd(e);
                else if (!_clash.Add(s, e)) break;
            }
            if (_a.End(i) < _b.End(j)) i++; else j++;
        }

        // Drop short clashes by compacting in place.
        var keep = 0;
        for (var k = 0; k < _clash.Count; k++)
        {
            if (_clash.End(k) - _clash.Start(k) < _options.MinClashSec) continue;
            _clash.Set(keep++, _clash.Start(k), _clash.End(k));
        }
        _clash.Truncate(keep);
    }
}
