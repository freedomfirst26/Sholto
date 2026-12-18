using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Analysis.Tests;

public class BeatTempoFitterTests
{
    private readonly IBeatTempoFitter _fitter = new BeatTempoFitter(Options.Create(new BeatFitOptions()));

    private static double[] Fixture(string name) =>
        File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Beats", name))
            .Where(l => l.Length > 0)
            .Select(l => double.Parse(l, System.Globalization.CultureInfo.InvariantCulture))
            .ToArray();

    // Real Beat This! output (20 ms frames) for tracks whose fills and breaks used to tilt the old chained fit.
    [Fact]
    public void Storm_is_175_not_175_73()
    {
        var fit = _fitter.Fit(Fixture("storm.beats.txt"));

        Assert.NotNull(fit);
        Assert.Equal(175.00, Math.Round(fit!.Bpm, 2));
        Assert.True(fit.InlierFraction >= 0.85, $"inliers {fit.InlierFraction}");
    }

    [Fact]
    public void Dustbowl_is_174_not_176_6()
    {
        var fit = _fitter.Fit(Fixture("dustbowl.beats.txt"));

        Assert.NotNull(fit);
        Assert.Equal(174.00, Math.Round(fit!.Bpm, 2));
        Assert.True(fit.InlierFraction >= 0.85, $"inliers {fit.InlierFraction}");
    }

    [Fact]
    public void Synthetic_track_with_an_extra_beat_and_a_six_second_gap_still_reads_175()
    {
        double period = 60.0 / 175.0;
        var beats = new List<double>();
        for (int i = 0; i < 600; i++)
        {
            double t = i * period;
            if (t > 30 && t < 36) continue;   // a 6 s breakdown with no detections
            beats.Add(t + ((i * 7919) % 13 - 6) / 1000.0);
        }
        beats.Add(200 * period + 0.4 * period);   // an off-beat detection in a fill
        beats.Sort();

        var fit = _fitter.Fit(beats);

        Assert.NotNull(fit);
        Assert.InRange(fit!.Bpm, 174.98, 175.02);
        Assert.True(fit.InlierFraction >= 0.95, $"inliers {fit.InlierFraction}");
    }

    [Fact]
    public void Fewer_than_eight_beats_gives_no_fit()
    {
        Assert.Null(_fitter.Fit(Enumerable.Range(0, 7).Select(i => i * 0.5).ToArray()));
    }
}
