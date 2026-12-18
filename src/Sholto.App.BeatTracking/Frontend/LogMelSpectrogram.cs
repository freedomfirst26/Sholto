namespace Sholto.App.BeatTracking.Frontend;

/// <summary>The network's training front end: 1024-point periodic Hann STFT, hop 441, centred frames with
/// reflect padding, magnitude scaled by 1/sqrt(1024), 128 Slaney mel triangles from 30 to 11,000 Hz, then
/// log1p(1000 x).</summary>
public sealed class LogMelSpectrogram : ILogMelSpectrogram
{
    public const int Hop = 441;
    public const int Mels = 128;
    private const int NFft = 1024;
    private const int Bins = NFft / 2 + 1;
    private const double MagnitudeScale = 1.0 / 32.0;

    private readonly IRealFft _fft;
    private readonly MelFilterBank _bank;
    private readonly double[] _window = new double[NFft];

    public LogMelSpectrogram(IRealFft fft, IMelFilterBankFactory banks)
    {
        _fft = fft;
        _bank = banks.Create(Mels, NFft, ResamplerFactory.TargetRate, 30, 11000);
        for (int n = 0; n < NFft; n++) _window[n] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * n / NFft);
    }

    public float[] Compute(float[] audio, ParallelOptions options, out int frames)
    {
        int n = audio.Length;
        if (n < 2) throw new ArgumentException("Audio is too short to analyse.", nameof(audio));
        frames = 1 + n / Hop;
        var spectrogram = new float[(long)frames * Mels];
        int frameCount = frames;
        Parallel.For(0, frameCount, options, () => (re: new double[NFft], im: new double[NFft], mag: new double[Bins]), (t, _, s) =>
        {
            int start = t * Hop - NFft / 2;
            for (int i = 0; i < NFft; i++)
            {
                int idx = start + i;
                if (idx < 0) idx = -idx;
                else if (idx >= n) idx = 2 * (n - 1) - idx;
                s.re[i] = audio[idx] * _window[i];
                s.im[i] = 0;
            }
            _fft.Transform(s.re, s.im);
            for (int k = 0; k < Bins; k++) s.mag[k] = Math.Sqrt(s.re[k] * s.re[k] + s.im[k] * s.im[k]) * MagnitudeScale;
            for (int m = 0; m < Mels; m++)
            {
                double acc = 0;
                var w = _bank.Weights[m];
                int b0 = _bank.Starts[m];
                for (int j = 0; j < w.Length; j++) acc += w[j] * s.mag[b0 + j];
                spectrogram[(long)t * Mels + m] = (float)Math.Log(1 + 1000 * acc);
            }
            return s;
        }, _ => { });
        return spectrogram;
    }
}
