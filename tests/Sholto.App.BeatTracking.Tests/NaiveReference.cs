namespace Sholto.App.BeatTracking.Tests;

/// <summary>Plain, slow reference maths the kernels are checked against.</summary>
public sealed class NaiveReference
{
    public float[] Linear(float[] a, int rows, int inputs, float[] weight, int outputs, float[]? bias)
    {
        var c = new float[rows * outputs];
        for (int r = 0; r < rows; r++)
            for (int o = 0; o < outputs; o++)
            {
                double acc = bias?[o] ?? 0;
                for (int k = 0; k < inputs; k++) acc += (double)a[r * inputs + k] * weight[o * inputs + k];
                c[r * outputs + o] = (float)acc;
            }
        return c;
    }

    public double Gelu(double x) => 0.5 * x * (1 + Erf(x / Math.Sqrt(2)));

    /// <summary>erf by its Taylor series (converges for the |x| used here).</summary>
    public double Erf(double x)
    {
        if (Math.Abs(x) > 4) return Math.Sign(x);
        double sum = x, term = x;
        for (int n = 1; n < 200; n++)
        {
            term *= -x * x / n;
            sum += term / (2 * n + 1);
        }
        return 2 / Math.Sqrt(Math.PI) * sum;
    }

    public float[] Random(int count, int seed, float scale = 1f)
    {
        var rng = new Random(seed);
        var a = new float[count];
        for (int i = 0; i < a.Length; i++) a[i] = (float)(rng.NextDouble() * 2 - 1) * scale;
        return a;
    }
}
