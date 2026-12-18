namespace Sholto.StemWorker.Dsp;

public sealed class NormalisationFactory : INormalisationFactory
{
    public Normalisation Create(ReadOnlySpan<float> left, ReadOnlySpan<float> right)
    {
        int n = left.Length;
        if (n < 2) return new Normalisation(0, 1);
        double sum = 0;
        for (int i = 0; i < n; i++) sum += 0.5 * (left[i] + right[i]);
        double mean = sum / n, squares = 0;
        for (int i = 0; i < n; i++)
        {
            double d = 0.5 * (left[i] + right[i]) - mean;
            squares += d * d;
        }
        return new Normalisation(mean, Math.Sqrt(squares / (n - 1)) + 1e-8);
    }
}
