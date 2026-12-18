using Sholto.App.BeatTracking.Kernels;
using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Tests;

public sealed class VectorMathTests
{
    private readonly NaiveReference _naive = new();
    private readonly VectorMath _math = new();

    [Fact]
    public void Exp_matches_Math_Exp()
    {
        var x = _naive.Random(37, 1, 20f);
        var y = new float[x.Length];
        _math.Exp(x, y);
        for (int i = 0; i < x.Length; i++) Assert.Equal(Math.Exp(x[i]), y[i], Math.Exp(x[i]) * 1e-5);
    }

    [Fact]
    public void Gelu_matches_the_exact_erf_form()
    {
        var x = _naive.Random(43, 2, 6f);
        var y = (float[])x.Clone();
        _math.Gelu(y);
        for (int i = 0; i < x.Length; i++) Assert.Equal(_naive.Gelu(x[i]), y[i], 1e-5);
    }

    [Fact]
    public void RmsNorm_divides_by_the_norm_and_scales_by_sqrt_dim_and_gamma()
    {
        const int rows = 5, dim = 40;
        var x = _naive.Random(rows * dim, 3);
        var gamma = _naive.Random(dim, 4);
        var y = new float[x.Length];
        _math.RmsNorm(x, y, rows, dim, gamma, new ParallelOptions());
        for (int r = 0; r < rows; r++)
        {
            double norm = Math.Sqrt(Enumerable.Range(0, dim).Sum(i => (double)x[r * dim + i] * x[r * dim + i]));
            for (int i = 0; i < dim; i++)
                Assert.Equal(x[r * dim + i] / Math.Max(norm, 1e-12) * Math.Sqrt(dim) * gamma[i], y[r * dim + i], 1e-5);
        }
    }

    [Fact]
    public void Sigmoid_matches_the_definition()
    {
        var x = _naive.Random(21, 5, 8f);
        var y = (float[])x.Clone();
        _math.Sigmoid(y);
        for (int i = 0; i < x.Length; i++) Assert.Equal(1 / (1 + Math.Exp(-x[i])), y[i], 1e-6);
    }

    [Fact]
    public void ExpMinusMax_sums_only_the_valid_part_and_zeroes_the_rest()
    {
        var row = new float[16];
        for (int i = 0; i < 16; i++) row[i] = i < 11 ? i * 0.3f : 99f;
        var sum = _math.ExpMinusMax(row, 11);
        double expected = Enumerable.Range(0, 11).Sum(i => Math.Exp(i * 0.3 - 10 * 0.3));
        Assert.Equal(expected, sum, 1e-4);
        for (int i = 11; i < 16; i++) Assert.Equal(0f, row[i]);
    }

    [Fact]
    public void ApplyAffine_scales_shifts_and_optionally_applies_gelu()
    {
        var affine = new ChannelAffine(Enumerable.Repeat(2f, 8).ToArray(), Enumerable.Repeat(0.5f, 8).ToArray());
        var x = new float[16];
        Array.Fill(x, 1f);
        _math.ApplyAffine(x, 2, 8, affine, false, new ParallelOptions());
        Assert.All(x, v => Assert.Equal(2.5f, v, 1e-6f));
        _math.ApplyAffine(x, 2, 8, affine, true, new ParallelOptions());
        Assert.All(x, v => Assert.Equal(_naive.Gelu(5.5), v, 1e-5));
    }
}
