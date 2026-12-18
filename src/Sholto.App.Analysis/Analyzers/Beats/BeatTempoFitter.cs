using Microsoft.Extensions.Options;

namespace Sholto.App.Analysis.Analyzers.Beats;

/// <summary>
/// Global tempo fit. Beat This! reports beats on a 20 ms frame grid and adds or drops beats in fills,
/// so a line whose beat numbers were chained from neighbouring gaps tilted and the grid drifted off the
/// kicks. This fitter instead (1) seeds the tempo from the steady stretches, (2) searches around the seed
/// for the tempo at which all beats line up in phase (immune to misnumbering), (3) numbers every beat
/// globally from that line and (4) refits by least squares through the beats that sit on it.
/// </summary>
public sealed class BeatTempoFitter(IOptions<BeatFitOptions> options) : IBeatTempoFitter
{
    private readonly BeatFitOptions _options = options.Value;

    /// <summary>A window tempo within this fraction of 2x or half the median is folded to the median's octave.</summary>
    private const double FoldTolerance = 0.03;

    /// <summary>Fallback seed: gaps within this fraction of the median gap are averaged.</summary>
    private const double FallbackGapBand = 0.15;

    public BeatFit? Fit(IReadOnlyList<double> beats)
    {
        if (beats.Count < _options.MinBeats) return null;

        double seed = SeedBpm(beats);
        if (seed <= 0) return null;

        var t = new double[beats.Count];
        for (int i = 0; i < t.Length; i++) t[i] = beats[i];

        var (period, phase) = SearchPeriod(t, seed);
        int[] indices = new int[t.Length];
        bool[] keep = new bool[t.Length];
        for (int pass = 0; pass < _options.Refits; pass++)
        {
            int kept = Classify(t, period, phase, indices, keep);
            if (kept < 3) return null;
            (period, phase) = LeastSquares(t, indices, keep, kept);
        }
        int final = Classify(t, period, phase, indices, keep);
        if (final < 3 || period <= 0) return null;

        var inlierIdx = new int[final];
        var inlierTimes = new double[final];
        int n = 0;
        for (int i = 0; i < t.Length; i++)
        {
            if (!keep[i]) continue;
            inlierIdx[n] = indices[i];
            inlierTimes[n] = t[i];
            n++;
        }
        return new BeatFit(period, phase, final / (double)t.Length, inlierIdx, inlierTimes);
    }

    /// <summary>Median of the local tempos of the clean windows, half/double-time windows folded. Falls back
    /// to the mean of the gaps near the median gap when no window is clean. 0 when nothing usable.</summary>
    private double SeedBpm(IReadOnlyList<double> beats)
    {
        int len = _options.WindowBeats + 1;
        var local = new List<double>();
        for (int i = 0; i + len <= beats.Count; i += _options.WindowStep)
        {
            if (GapSd(beats, i, len) >= _options.CleanWindowGapSdSec) continue;
            double slope = WindowSlope(beats, i, len);
            if (slope > 0) local.Add(60.0 / slope);
        }

        if (local.Count == 0) return FallbackSeed(beats);

        double m = Median(local);
        for (int k = 0; k < local.Count; k++)
        {
            double v = local[k];
            if (Math.Abs(v * 2 - m) / m < FoldTolerance) local[k] = v * 2;
            else if (Math.Abs(v / 2 - m) / m < FoldTolerance) local[k] = v / 2;
        }
        return Median(local);
    }

    private double FallbackSeed(IReadOnlyList<double> beats)
    {
        var gaps = new List<double>(beats.Count - 1);
        for (int i = 1; i < beats.Count; i++) gaps.Add(beats[i] - beats[i - 1]);
        double median = Median(gaps);
        if (median <= 0) return 0;
        double sum = 0;
        int count = 0;
        foreach (var g in gaps)
        {
            if (Math.Abs(g - median) > median * FallbackGapBand) continue;
            sum += g;
            count++;
        }
        return count == 0 ? 0 : 60.0 / (sum / count);
    }

    /// <summary>The BPM in the search band at which the beats line up best in phase: the largest
    /// |mean(exp(2 pi i t / P))|. Returns that period and the phase (time of a beat) it implies.</summary>
    private (double Period, double Phase) SearchPeriod(double[] t, double seed)
    {
        double lo = seed * (1 - _options.SearchSpan);
        double hi = seed * (1 + _options.SearchSpan);
        double bestBpm = seed, bestR = -1;
        for (double bpm = lo; bpm < hi; bpm += _options.SearchStepBpm)
        {
            double r = Coherence(t, 60.0 / bpm, out _, out _);
            if (r > bestR) { bestR = r; bestBpm = bpm; }
        }
        double period = 60.0 / bestBpm;
        Coherence(t, period, out var re, out var im);
        double phase = Math.Atan2(im, re) / (2 * Math.PI) * period;
        return (period, phase);
    }

    private double Coherence(double[] t, double period, out double re, out double im)
    {
        double w = 2 * Math.PI / period;
        re = 0; im = 0;
        for (int i = 0; i < t.Length; i++)
        {
            double a = w * t[i];
            re += Math.Cos(a);
            im += Math.Sin(a);
        }
        re /= t.Length; im /= t.Length;
        return Math.Sqrt(re * re + im * im);
    }

    /// <summary>Numbers every beat from the line, marks the ones within tolerance. Returns how many.</summary>
    private int Classify(double[] t, double period, double phase, int[] indices, bool[] keep)
    {
        int kept = 0;
        for (int i = 0; i < t.Length; i++)
        {
            int idx = (int)Math.Round((t[i] - phase) / period);
            indices[i] = idx;
            keep[i] = Math.Abs(t[i] - (phase + idx * period)) <= _options.InlierToleranceSec;
            if (keep[i]) kept++;
        }
        return kept;
    }

    private (double Slope, double Intercept) LeastSquares(double[] t, int[] indices, bool[] keep, int kept)
    {
        double mx = 0, my = 0;
        for (int i = 0; i < t.Length; i++)
            if (keep[i]) { mx += indices[i]; my += t[i]; }
        mx /= kept; my /= kept;
        double sxy = 0, sxx = 0;
        for (int i = 0; i < t.Length; i++)
        {
            if (!keep[i]) continue;
            sxy += (indices[i] - mx) * (t[i] - my);
            sxx += (indices[i] - mx) * (indices[i] - mx);
        }
        double slope = sxx > 0 ? sxy / sxx : 0;
        return (slope, my - slope * mx);
    }

    private double GapSd(IReadOnlyList<double> beats, int start, int len)
    {
        int n = len - 1;
        double mean = (beats[start + len - 1] - beats[start]) / n;
        double ss = 0;
        for (int i = 1; i < len; i++)
        {
            double d = beats[start + i] - beats[start + i - 1] - mean;
            ss += d * d;
        }
        return Math.Sqrt(ss / n);
    }

    private double WindowSlope(IReadOnlyList<double> beats, int start, int len)
    {
        double mx = (len - 1) / 2.0, my = 0;
        for (int i = 0; i < len; i++) my += beats[start + i];
        my /= len;
        double sxy = 0, sxx = 0;
        for (int i = 0; i < len; i++)
        {
            sxy += (i - mx) * (beats[start + i] - my);
            sxx += (i - mx) * (i - mx);
        }
        return sxy / sxx;
    }

    private double Median(List<double> values)
    {
        var s = values.ToArray();
        Array.Sort(s);
        int n = s.Length;
        return n % 2 == 1 ? s[n / 2] : (s[n / 2 - 1] + s[n / 2]) / 2;
    }
}
