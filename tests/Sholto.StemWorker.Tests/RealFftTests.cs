using Sholto.StemWorker.Dsp.Kernels;

namespace Sholto.StemWorker.Tests;

public sealed class RealFftTests
{
    [Fact]
    public void The_forward_transform_matches_a_naive_DFT()
    {
        const int n = 64;
        var fft = new RealFft(n);
        var random = new Random(3);
        var x = Enumerable.Range(0, n).Select(_ => (float)(random.NextDouble() * 2 - 1)).ToArray();
        var re = new float[n / 2 + 1];
        var im = new float[n / 2 + 1];

        fft.Forward(x, re, im, new float[fft.ScratchLength]);

        for (int k = 0; k <= n / 2; k++)
        {
            double sr = 0, si = 0;
            for (int t = 0; t < n; t++)
            {
                sr += x[t] * Math.Cos(2 * Math.PI * k * t / n);
                si -= x[t] * Math.Sin(2 * Math.PI * k * t / n);
            }
            Assert.Equal(sr, re[k], 4);
            Assert.Equal(si, im[k], 4);
        }
    }

    [Fact]
    public void Forward_then_inverse_returns_the_input_within_1e_5()
    {
        var fft = new RealFft(4096);
        var random = new Random(5);
        var x = Enumerable.Range(0, 4096).Select(_ => (float)(random.NextDouble() * 2 - 1)).ToArray();
        var re = new float[2049];
        var im = new float[2049];
        var back = new float[4096];
        var scratch = new float[fft.ScratchLength];

        fft.Forward(x, re, im, scratch);
        fft.Inverse(re, im, back, scratch);

        for (int i = 0; i < x.Length; i++) Assert.InRange(Math.Abs(x[i] - back[i]), 0, 1e-5);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(2)]
    [InlineData(100)]
    public void A_size_that_is_not_a_power_of_two_is_refused(int size)
    {
        Assert.Throws<ArgumentException>(() => new RealFft(size));
    }
}
