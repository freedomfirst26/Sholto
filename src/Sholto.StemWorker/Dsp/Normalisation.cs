namespace Sholto.StemWorker.Dsp;

/// <summary>The mean and standard deviation demucs normalises the mix by (and restores the stems with).</summary>
public sealed record Normalisation(double Mean, double Std)
{
    public float Apply(float sample) => (float)((sample - Mean) / Std);

    public float Restore(float value) => (float)(value * Std + Mean);
}
