namespace Sholto.StemWorker.Dsp;

public interface INormalisationFactory
{
    /// <summary><c>ref = (L + R) / 2</c>, <c>mean = mean(ref)</c>, <c>std = sqrt(sum((ref - mean)^2) / (N - 1)) + 1e-8</c>.</summary>
    Normalisation Create(ReadOnlySpan<float> left, ReadOnlySpan<float> right);
}
