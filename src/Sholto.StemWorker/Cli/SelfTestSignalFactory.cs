using Sholto.StemWorker.Dsp;
using Sholto.StemWorker.Input;

namespace Sholto.StemWorker.Cli;

/// <summary>A small deterministic "song": a bass line, a chord and noise-burst drums.</summary>
public sealed class SelfTestSignalFactory : ISelfTestSignalFactory
{
    public StereoAudio Create(TimeSpan length)
    {
        int n = (int)(length.TotalSeconds * HtdemucsShape.SampleRate);
        var left = new float[n];
        var right = new float[n];
        var random = new Random(1);
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)HtdemucsShape.SampleRate;
            double bass = 0.3 * Math.Sin(2 * Math.PI * 55 * t);
            double chord = 0.1 * (Math.Sin(2 * Math.PI * 440 * t) + Math.Sin(2 * Math.PI * 554.37 * t));
            double beat = t % 0.5;
            double drum = beat < 0.05 ? (random.NextDouble() * 2 - 1) * 0.4 * (1 - beat / 0.05) : 0;
            left[i] = (float)(bass + chord + drum);
            right[i] = (float)(bass + 0.8 * chord + drum);
        }
        return new StereoAudio(left, right);
    }
}
