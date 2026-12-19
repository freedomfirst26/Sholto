using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Data;

namespace Sholto.Interface.MainUI.Harness.Showcase;

/// <summary>Default <see cref="IShowcaseAnalysisFactory"/>. Repeats the Layout Wizard's demo track (a
/// 256-beat arrangement at the demo tempo, see <see cref="IDemoWaveformFactory"/>) end to end until it
/// covers the requested length, and lays a grid at the demo tempo from 0 s so the kicks sit on the beats.
/// The demo is a whole number of bars, so the repeats join on a downbeat. Asked for another tempo, it
/// reads the demo faster or slower (nearest-peak resampling), so one demo beat still spans one grid beat.</summary>
/// <param name="demo">The demo peaks and their tempo.</param>
public sealed class ShowcaseAnalysisFactory(IDemoWaveformFactory demo) : IShowcaseAnalysisFactory
{
    private const int BeatsPerBar = 4;

    private readonly IDemoWaveformFactory _demo = demo;

    public BasicAnalysis Create(double seconds, double? bpm = null)
    {
        double tempo = bpm ?? _demo.Bpm;
        // How many seconds of the demo one second of the made-up track covers.
        double stretch = tempo / _demo.Bpm;
        var source = _demo.Peaks;
        int spp = source.SamplesPerPeak;
        int n = (int)Math.Round(seconds * source.SampleRate / spp);
        var peaks = new WaveformPeaks(
            Tile(source.Min, n, stretch), Tile(source.Max, n, stretch),
            Tile(source.Low, n, stretch), Tile(source.Mid, n, stretch), Tile(source.High, n, stretch), spp, source.SampleRate)
        {
            Detail = TileDetail(source.Detail, seconds, stretch),
        };

        double beat = 60.0 / tempo;
        int beats = (int)Math.Floor(seconds / beat);
        var beatTimes = new double[beats];
        var downbeats = new double[(beats + BeatsPerBar - 1) / BeatsPerBar];
        for (int i = 0; i < beats; i++)
        {
            beatTimes[i] = i * beat;
            if (i % BeatsPerBar == 0) downbeats[i / BeatsPerBar] = i * beat;
        }
        return new BasicAnalysis(peaks, tempo, beatTimes, downbeats);
    }

    private WaveformDetail? TileDetail(WaveformDetail? source, double seconds, double stretch)
    {
        if (source is null || source.Columns == 0) return null;
        int n = (int)Math.Round(seconds * source.ColumnsPerSecond);
        return new WaveformDetail(
            TileBytes(source.Low, n, stretch), TileBytes(source.Mid, n, stretch), TileBytes(source.High, n, stretch),
            source.SamplesPerColumn, source.SampleRate);
    }

    private byte[] TileBytes(byte[] source, int n, double stretch)
    {
        var result = new byte[n];
        for (int i = 0; i < n; i++) result[i] = source[SourceIndex(i, stretch, source.Length)];
        return result;
    }

    private float[] Tile(float[]? source, int n, double stretch)
    {
        var result = new float[n];
        if (source is null || source.Length == 0) return result;
        for (int i = 0; i < n; i++) result[i] = source[SourceIndex(i, stretch, source.Length)];
        return result;
    }

    /// <summary>The demo index that output index <paramref name="i"/> reads, wrapping round the demo.</summary>
    private int SourceIndex(int i, double stretch, int length) => (int)((long)Math.Floor(i * stretch) % length);
}
