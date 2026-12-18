using Microsoft.Extensions.Options;

namespace Sholto.App.Analysis.Analyzers.Beats;

public sealed class GridHealthFactory(IOptions<GridHealthOptions> options) : IGridHealthFactory
{
    private readonly GridHealthOptions _options = options.Value;

    public GridHealth? Create(Beatgrid grid, IReadOnlyList<double> rawBeats)
    {
        if (grid.IsEmpty || rawBeats.Count == 0) return null;

        double period = grid.BeatPeriodSec;
        double anchor = grid.FirstDownbeatSec;
        var residuals = new double[rawBeats.Count];
        for (int i = 0; i < residuals.Length; i++)
        {
            double n = Math.Round((rawBeats[i] - anchor) / period);
            residuals[i] = rawBeats[i] - (anchor + n * period);
        }

        // Inliers: fraction, RMS, and the slope of residual against time.
        int inliers = 0;
        double sumSq = 0, mt = 0, mr = 0;
        for (int i = 0; i < residuals.Length; i++)
        {
            if (Math.Abs(residuals[i]) > _options.InlierToleranceSec) continue;
            inliers++;
            sumSq += residuals[i] * residuals[i];
            mt += rawBeats[i];
            mr += residuals[i];
        }
        double fraction = inliers / (double)residuals.Length;
        double rmsMs = inliers > 0 ? Math.Sqrt(sumSq / inliers) * 1000 : 0;
        double slopeMsPerMin = 0;
        if (inliers >= 2)
        {
            mt /= inliers; mr /= inliers;
            double sxy = 0, sxx = 0;
            for (int i = 0; i < residuals.Length; i++)
            {
                if (Math.Abs(residuals[i]) > _options.InlierToleranceSec) continue;
                sxy += (rawBeats[i] - mt) * (residuals[i] - mr);
                sxx += (rawBeats[i] - mt) * (rawBeats[i] - mt);
            }
            // residual seconds per second -> milliseconds per minute
            slopeMsPerMin = sxx > 0 ? sxy / sxx * 1000 * 60 : 0;
        }

        var (worstStart, worstMedianMs) = WorstSegment(rawBeats, residuals, grid);

        return new GridHealth(fraction, rmsMs, slopeMsPerMin, worstStart, worstMedianMs,
            Verdict(fraction, slopeMsPerMin, worstMedianMs));
    }

    /// <summary>The stretch (SegmentBars long, moved along SegmentStepBars at a time) with the largest |median residual|.</summary>
    private (double Start, double MedianMs) WorstSegment(IReadOnlyList<double> beats, double[] residuals, Beatgrid grid)
    {
        double length = _options.SegmentBars * grid.BarPeriodSec;
        double step = Math.Max(1, _options.SegmentStepBars) * grid.BarPeriodSec;
        double worstStart = 0, worstMs = 0;
        int lo = 0;
        for (double start = 0; start < grid.DurationSec; start += step)
        {
            while (lo < beats.Count && beats[lo] < start) lo++;
            int hi = lo;
            while (hi < beats.Count && beats[hi] < start + length) hi++;
            if (hi - lo < _options.MinSegmentBeats) continue;

            var seg = new double[hi - lo];
            Array.Copy(residuals, lo, seg, 0, seg.Length);
            Array.Sort(seg);
            double medianMs = seg[seg.Length / 2] * 1000;
            if (Math.Abs(medianMs) > Math.Abs(worstMs)) { worstMs = medianMs; worstStart = start; }
        }
        return (worstStart, worstMs);
    }

    private GridVerdict Verdict(double inlierFraction, double slopeMsPerMin, double worstMedianMs)
    {
        if (inlierFraction < _options.PoorInlierFraction) return GridVerdict.Poor;
        if (Math.Abs(slopeMsPerMin) > _options.MaxSlopeMsPerMin) return GridVerdict.Drifting;
        if (Math.Abs(worstMedianMs) > _options.MaxWorstSegmentMs || inlierFraction < _options.GoodInlierFraction)
            return GridVerdict.Wandering;
        return GridVerdict.Good;
    }
}
