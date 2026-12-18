using Sholto.App.BeatTracking.Kernels;
using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Tests;

public sealed class GemmTests
{
    private readonly NaiveReference _naive = new();

    [Theory]
    [InlineData(1, 8, 5)]
    [InlineData(7, 32, 16)]
    [InlineData(130, 96, 37)]
    [InlineData(70, 512, 2)]
    public void Linear_matches_the_naive_product_with_bias(int rows, int inputs, int outputs)
    {
        var w = _naive.Random(outputs * inputs, 1);
        var bias = _naive.Random(outputs, 2);
        var a = _naive.Random(rows * inputs, 3);
        var packed = new PackedLinearFactory().Create(w, outputs, inputs, bias);
        var c = new float[rows * outputs];

        new Gemm().Linear(packed, a, 0, inputs, rows, c, 0, outputs, false, new ParallelOptions());

        var expected = _naive.Linear(a, rows, inputs, w, outputs, bias);
        for (int i = 0; i < c.Length; i++) Assert.Equal(expected[i], c[i], 1e-3f);
    }

    [Fact]
    public void Accumulate_adds_to_the_existing_output()
    {
        var w = _naive.Random(20 * 16, 4);
        var a = _naive.Random(5 * 16, 5);
        var packed = new PackedLinearFactory().Create(w, 20, 16, default);
        var c = Enumerable.Repeat(1f, 5 * 20).ToArray();

        new Gemm().Linear(packed, a, 0, 16, 5, c, 0, 20, true, new ParallelOptions());

        var expected = _naive.Linear(a, 5, 16, w, 20, null);
        for (int i = 0; i < c.Length; i++) Assert.Equal(expected[i] + 1, c[i], 1e-3f);
    }
}
