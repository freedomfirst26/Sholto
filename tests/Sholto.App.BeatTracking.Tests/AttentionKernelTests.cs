using Sholto.App.BeatTracking.Kernels;
using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Tests;

public sealed class AttentionKernelTests
{
    private readonly NaiveReference _naive = new();

    [Theory]
    [InlineData(3, 8, 32, 1, 3)]     // short path, [position][sequence] layout like the frequency direction
    [InlineData(2, 150, 64, 150, 1)] // long path, two heads, contiguous sequences
    [InlineData(1, 67, 32, 0, 1)]    // long path just over the limit
    public void Attend_matches_the_naive_softmax_attention(int count, int length, int dim, int seqStride, int posStride)
    {
        var layout = new SequenceLayout(count, length, seqStride, posStride);
        int rows = count * length, heads = dim / 32;
        var qkv = _naive.Random(rows * 3 * dim, 1);
        var gates = _naive.Random(rows * heads, 2).Select(g => (g + 1) / 2).ToArray();
        var output = new float[rows * dim];

        new AttentionKernel(new VectorMath()).Attend(qkv, gates, output, layout, dim, new ActivationArena(), new ParallelOptions());

        for (int s = 0; s < count; s++)
            for (int h = 0; h < heads; h++)
                for (int i = 0; i < length; i += 7)
                {
                    int ri = layout.Row(s, i);
                    var scores = new double[length];
                    for (int j = 0; j < length; j++)
                    {
                        int rj = layout.Row(s, j);
                        for (int d = 0; d < 32; d++) scores[j] += (double)qkv[ri * 3 * dim + h * 32 + d] * qkv[rj * 3 * dim + dim + h * 32 + d];
                    }
                    double max = scores.Max();
                    var p = scores.Select(x => Math.Exp(x - max)).ToArray();
                    double sum = p.Sum();
                    for (int d = 0; d < 32; d++)
                    {
                        double acc = 0;
                        for (int j = 0; j < length; j++) acc += p[j] / sum * qkv[layout.Row(s, j) * 3 * dim + 2 * dim + h * 32 + d];
                        Assert.Equal(acc * gates[ri * heads + h], output[ri * dim + h * 32 + d], 1e-4);
                    }
                }
    }
}
