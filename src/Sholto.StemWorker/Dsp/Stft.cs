using Sholto.StemWorker.Dsp.Kernels;

namespace Sholto.StemWorker.Dsp;

/// <summary>The forward transform of htdemucs: reflect pad by 1536, centred 4096-point STFT (hop 1024, periodic Hann,
/// scaled by 1/sqrt(4096)), bins 0..2047 and frames 2..337.</summary>
public sealed class Stft : IStft
{
    private const int N = HtdemucsShape.NFft;
    private const int Hop = HtdemucsShape.Hop;
    private const int Bins = HtdemucsShape.Bins;
    private const int Frames = HtdemucsShape.Frames;

    private readonly IRealFft _fft;
    private readonly StemWorkerOptions _options;
    private readonly float[] _window = new float[N];
    private readonly float[][] _padded = [new float[HtdemucsShape.PaddedLength], new float[HtdemucsShape.PaddedLength]];

    public Stft(IRealFft fft, StemWorkerOptions options)
    {
        _fft = fft;
        _options = options;
        for (int n = 0; n < N; n++) _window[n] = (float)(0.5 - 0.5 * Math.Cos(2 * Math.PI * n / N));
    }

    public void Transform(float[] mix, float[] spectrum)
    {
        for (int c = 0; c < HtdemucsShape.Channels; c++)
            ReflectPad(mix.AsSpan(c * HtdemucsShape.Segment, HtdemucsShape.Segment), _padded[c]);

        // Frame t (of the 336 kept) starts at t * Hop in the padded signal: demucs's second (centre) reflect pad of
        // 2048 is never read, because frames 0 and 1 are dropped and the last kept frame ends inside the signal.
        float[][] padded = _padded;
        float[] window = _window;
        Parallel.For(0, HtdemucsShape.Channels * Frames,
            new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, _options.CpuThreads) },
            () => new Scratch(_fft),
            (job, _, s) =>
            {
                int c = job / Frames, t = job % Frames;
                var x = padded[c];
                int start = t * Hop;
                for (int n = 0; n < N; n++) s.Frame[n] = x[start + n] * window[n];
                _fft.Forward(s.Frame, s.Re, s.Im, s.Work);
                const float norm = 1f / 64f; // 1 / sqrt(4096)
                int re = (c * 2) * Bins * Frames + t, im = (c * 2 + 1) * Bins * Frames + t;
                for (int f = 0; f < Bins; f++)
                {
                    spectrum[re + f * Frames] = s.Re[f] * norm;
                    spectrum[im + f * Frames] = s.Im[f] * norm;
                }
                return s;
            },
            _ => { });
    }

    // torch.nn.functional.pad(mode="reflect"): the edge sample is not repeated.
    private void ReflectPad(ReadOnlySpan<float> x, float[] padded)
    {
        int len = x.Length, pad = HtdemucsShape.Pad, right = padded.Length - len - pad;
        for (int i = 0; i < pad; i++) padded[i] = x[pad - i];
        x.CopyTo(padded.AsSpan(pad, len));
        for (int k = 0; k < right; k++) padded[pad + len + k] = x[len - 2 - k];
    }

    private sealed class Scratch(IRealFft fft)
    {
        public readonly float[] Frame = new float[N];
        public readonly float[] Re = new float[N / 2 + 1];
        public readonly float[] Im = new float[N / 2 + 1];
        public readonly float[] Work = new float[fft.ScratchLength];
    }
}
