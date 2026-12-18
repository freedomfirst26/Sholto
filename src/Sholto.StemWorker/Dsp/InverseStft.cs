using Sholto.StemWorker.Dsp.Kernels;

namespace Sholto.StemWorker.Dsp;

/// <summary>The inverse transform of htdemucs: bin 2048 = 0, two empty frames either side (340), inverse real FFT scaled by
/// sqrt(4096), Hann window, overlap-add at hop 1024, division by the summed squared window, then the 2048 centre and
/// 1536 pad samples dropped and the waveform branch added.</summary>
public sealed class InverseStft : IInverseStft
{
    private const int N = HtdemucsShape.NFft;
    private const int Hop = HtdemucsShape.Hop;
    private const int Bins = HtdemucsShape.Bins;
    private const int Frames = HtdemucsShape.Frames;
    private const int EmptyFrames = 2;
    private const int TotalFrames = Frames + 2 * EmptyFrames;

    /// <summary>Length of the overlap-added signal before the centre and pad are dropped.</summary>
    public const int FullLength = N + Hop * (TotalFrames - 1);

    private readonly IRealFft _fft;
    private readonly StemWorkerOptions _options;
    private readonly float[] _window = new float[N];
    private readonly float[] _envelope = new float[FullLength];

    public InverseStft(IRealFft fft, StemWorkerOptions options)
    {
        _fft = fft;
        _options = options;
        for (int n = 0; n < N; n++) _window[n] = (float)(0.5 - 0.5 * Math.Cos(2 * Math.PI * n / N));
        // The envelope counts all 340 frames, the empty ones too: they still shape the window sum at the edges.
        for (int t = 0; t < TotalFrames; t++)
            for (int n = 0; n < N; n++) _envelope[t * Hop + n] += _window[n] * _window[n];
    }

    public InverseStftScratch CreateScratch() => new(_fft.ScratchLength);

    public void Compute(float[] spectrum, float[] wave, int source, int channel, InverseStftScratch scratch)
    {
        var acc = scratch.Accumulator;
        Array.Clear(acc);
        int reBase = (source * HtdemucsShape.SpectrumChannels + channel * 2) * Bins * Frames;
        int imBase = reBase + Bins * Frames;
        var re = scratch.Re;
        var im = scratch.Im;
        const float scale = 64f; // sqrt(4096): the transform is "normalized"
        for (int t = 0; t < Frames; t++)
        {
            for (int f = 0; f < Bins; f++)
            {
                re[f] = spectrum[reBase + f * Frames + t];
                im[f] = spectrum[imBase + f * Frames + t];
            }
            re[Bins] = 0; im[Bins] = 0; im[0] = 0;
            _fft.Inverse(re, im, scratch.Frame, scratch.Work);
            int at = (t + EmptyFrames) * Hop;
            var frame = scratch.Frame;
            for (int n = 0; n < N; n++) acc[at + n] += frame[n] * scale * _window[n];
        }
        int start = N / 2 + HtdemucsShape.Pad;
        int waveBase = (source * HtdemucsShape.Channels + channel) * HtdemucsShape.Segment;
        var output = scratch.Output;
        for (int i = 0; i < HtdemucsShape.Segment; i++)
            output[i] = acc[start + i] / _envelope[start + i] + wave[waveBase + i];
    }
}
