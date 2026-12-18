namespace Sholto.Data;

/// <summary>
/// The fine waveform the deck's RGB style draws from: three bands per column at a high column rate
/// (150 a second by default, Rekordbox's own), measured with a fast-attack envelope and no symmetric
/// smoothing so a kick keeps a vertical leading edge. Each byte is that band's level against the band's
/// own maximum over the track (0..255). Kept apart from <see cref="WaveformPeaks"/>' smoothed columns,
/// which section labelling and the vocal lane read.
/// </summary>
public sealed record WaveformDetail(
    byte[] Low,
    byte[] Mid,
    byte[] High,
    int SamplesPerColumn,
    int SampleRate)
{
    /// <summary>Columns in the detail (every band has the same count).</summary>
    public int Columns => Low.Length;

    /// <summary>Seconds of audio one column covers.</summary>
    public double SecondsPerColumn => SamplesPerColumn / (double)SampleRate;

    /// <summary>Columns per second of audio.</summary>
    public double ColumnsPerSecond => SampleRate / (double)SamplesPerColumn;
}
