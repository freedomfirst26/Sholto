namespace Sholto.App.Analysis.Analyzers.Beats;

/// <summary>Turns a beat tracker's <c>TIME\tBEAT_NUMBER</c> lines into <see cref="DetectedBeats"/>.
/// Also builds it straight from beat and downbeat times, as the built-in tracker has them.</summary>
public interface IDetectedBeatsFactory
{
    /// <summary>Every parsable line's time is a beat; lines whose beat number is 1 are also
    /// downbeats; the tempo is <see cref="BpmFromBeats"/>. Lines that do not start with a
    /// number are skipped, so no beats at all comes back as empty arrays, never a throw.</summary>
    /// <summary>Beats and downbeats already found by a tracker; the tempo is <see cref="BpmFromBeats"/>.</summary>
    DetectedBeats Create(IReadOnlyList<double> beats, IReadOnlyList<double> downbeats);

    DetectedBeats FromBeatLines(string text);

    /// <summary>Tempo (BPM, 0.01 resolution) from beat times by the global tempo fit; 0 when there is no fit.</summary>
    double BpmFromBeats(IReadOnlyList<double> beats);
}
