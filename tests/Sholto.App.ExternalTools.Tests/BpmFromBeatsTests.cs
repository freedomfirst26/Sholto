using Sholto.App.Analysis.Analyzers.Beats;
using System.Globalization;
using Xunit;
using Sholto.App.Analysis.ToolBoundary;
using Sholto.App.Analysis.Reporting;

namespace Sholto.App.ExternalTools.Tests;

public class BpmFromBeatsTests
{
    // BpmFromBeats lives on DetectedBeatsFactory, the one parser for beat lines. It is reached the way production reaches it: the
    // beat lines ("TIME\tBEAT_NUMBER") are parsed and the tempo comes back as Bpm.
    private Task<double> BpmFromBeats(double[] beats)
    {
        var lines = string.Join('\n', beats.Select(b => b.ToString("R", CultureInfo.InvariantCulture) + "\t1"));
        return Task.FromResult(new DetectedBeatsFactory(new BeatTempoFitter(Microsoft.Extensions.Options.Options.Create(new BeatFitOptions()))).FromBeatLines(lines).Bpm);
    }

    private static double[] BeatsFromGaps(IEnumerable<double> gaps)
    {
        var times = new List<double> { 0.0 };
        double t = 0;
        foreach (var g in gaps) { t += g; times.Add(t); }
        return times.ToArray();
    }

    private static IEnumerable<double> Repeat(double[] pattern, int times)
    {
        for (int i = 0; i < times; i++)
            foreach (var p in pattern) yield return p;
    }

    [Fact]
    public async Task QuantizedGaps_UseMean_SoA174TrackDoesNotReadAs176()
    {
        // 174.7 BPM quantized to a ~10ms grid → alternating 0.34/0.35 with
        // 0.34 slightly more common (as in the real DnB track). Median → 176.5.
        var beats = BeatsFromGaps(Repeat([0.34, 0.34, 0.35], 40));
        double bpm = await BpmFromBeats(beats);
        Assert.InRange(bpm, 174.0, 175.5);            // mean → ~174.8
        Assert.True(bpm < 176.0, $"median would give ~176.5; got {bpm}");
    }

    [Fact]
    public async Task CleanTempo_IsExact()
    {
        var beats = BeatsFromGaps(Repeat([0.5], 50)); // 120 BPM
        Assert.Equal(120.0, await BpmFromBeats(beats));
    }

    [Fact]
    public async Task MissedBeat_IsTrimmed_NotDraggingTempo()
    {
        var gaps = Repeat([0.34, 0.34, 0.35], 40).ToList();
        gaps[20] = 0.68; // one dropped beat → a doubled gap
        double bpm = await BpmFromBeats(BeatsFromGaps(gaps));
        Assert.InRange(bpm, 174.0, 175.5);
    }

    [Fact]
    public async Task ExtraDetections_DoNotBiasTheTempo()
    {
        // 175.000 BPM, +-10 ms deterministic jitter, plus 5 extra detections 0.6 beats after
        // a real beat. The old gap mean read about 175.3.
        double period = 60.0 / 175.0;
        var beats = Enumerable.Range(0, 400).Select(i => i * period + ((i * 7919) % 21 - 10) / 1000.0).ToList();
        foreach (var k in new[] { 20, 80, 150, 200, 300 }) beats.Add(k * period + 0.6 * period);
        beats.Sort();
        double bpm = await BpmFromBeats(beats.ToArray());
        Assert.InRange(bpm, 174.99, 175.01);
    }

    [Fact]
    public async Task TooFewBeats_ReturnsZero()
    {
        Assert.Equal(0.0, await BpmFromBeats([0.0, 0.5]));
        // Below the fitter's minimum of 8 beats there is no grid: no median-gap fallback any more.
        Assert.Equal(0.0, await BpmFromBeats([0.0, 0.5, 1.0, 1.5, 2.0, 2.5, 3.0]));
    }
}
