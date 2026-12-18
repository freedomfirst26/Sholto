using Sholto.App.BeatTracking.Frontend;
using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Tracking;

/// <summary>Splits a long spectrogram into 1,500-frame windows that overlap by 2 x 6 border frames, drops the
/// border of each prediction, and keeps the earlier window where two overlap. The last window is aligned to
/// the end of the track.</summary>
public sealed class WindowedInference : IWindowedInference
{
    private const int Chunk = 1500;
    private const int Border = 6;
    private const float Unpredicted = -1000f;

    public IReadOnlyList<int> WindowStarts(int frames)
    {
        var starts = new List<int>();
        for (int s = -Border; s < frames - Border; s += Chunk - 2 * Border) starts.Add(s);
        if (frames > Chunk - 2 * Border) starts[^1] = frames - (Chunk - Border);
        return starts;
    }

    public BeatLogits Run(IBeatNetwork network, float[] spectrogram, int frames, ParallelOptions options)
    {
        var beat = new float[frames];
        var down = new float[frames];
        Array.Fill(beat, Unpredicted);
        Array.Fill(down, Unpredicted);
        var starts = WindowStarts(frames);
        const int mels = LogMelSpectrogram.Mels;
        // Later windows are written first so that earlier ones win in an overlap.
        for (int ci = starts.Count - 1; ci >= 0; ci--)
        {
            options.CancellationToken.ThrowIfCancellationRequested();
            int s = starts[ci];
            int lo = Math.Max(s, 0), hi = Math.Min(s + Chunk, frames);
            int padLeft = Math.Max(0, -s);
            int padRight = Math.Max(0, Math.Min(Border, s + Chunk - frames));
            int len = padLeft + (hi - lo) + padRight;
            var window = new float[len * mels];
            Array.Copy(spectrogram, lo * mels, window, padLeft * mels, (hi - lo) * mels);
            var logits = network.Forward(window, len, options);
            for (int i = Border; i < len - Border; i++)
            {
                int t = s + i;
                if (t < 0 || t >= frames) continue;
                beat[t] = logits.Beat[i];
                down[t] = logits.Downbeat[i];
            }
        }
        return new BeatLogits(beat, down);
    }
}
