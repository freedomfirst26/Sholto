using System.Globalization;

namespace Sholto.App.Analysis.Analyzers.Beats;

/// <summary>
/// Builds <see cref="DetectedBeats"/> from the built-in beat tracker's beat and downbeat times, or
/// from text with one line per beat, <c>TIME\tBEAT_NUMBER</c>, where BEAT_NUMBER is 1 for a downbeat
/// and 2..N for the rest of the bar (the Beat This! <c>.beats</c> format).
/// </summary>
public sealed class DetectedBeatsFactory(IBeatTempoFitter fitter) : IDetectedBeatsFactory
{
    private readonly IBeatTempoFitter _fitter = fitter;

    public DetectedBeats Create(IReadOnlyList<double> beats, IReadOnlyList<double> downbeats) =>
        new(BpmFromBeats(beats), beats.ToArray(), downbeats.ToArray());

    public DetectedBeats FromBeatLines(string text)
    {
        var beats = new List<double>();
        var downbeats = new List<double>();
        foreach (var line in text.Split('\n'))
        {
            var parts = line.Trim().Split('\t');
            if (parts[0].Length == 0) continue;
            if (!double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var t)) continue;
            beats.Add(t);
            if (parts.Length >= 2 && parts[1].Trim() == "1") downbeats.Add(t);
        }
        return new DetectedBeats(BpmFromBeats(beats), beats.ToArray(), downbeats.ToArray());
    }

    /// <summary>Tempo (BPM, 0.01 resolution) from the global tempo fit (<see cref="IBeatTempoFitter"/>):
    /// every beat is numbered from the fitted line, so extra or missing detections in fills and breaks cannot
    /// tilt the tempo (the old chained numbering did, and the grid drifted off the kicks). 0.01 resolution
    /// because 0.1 alone can cost 24 ms a minute. With fewer than the fitter's minimum beats, or no line, the
    /// BPM is 0 and the track has no grid.</summary>
    public double BpmFromBeats(IReadOnlyList<double> beats)
    {
        var fit = _fitter.Fit(beats);
        return fit is null ? 0 : Math.Round(fit.Bpm * 100) / 100.0;
    }
}
