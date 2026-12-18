using Sholto.App.BeatTracking.Frontend;

namespace Sholto.App.BeatTracking.Tests;

public sealed class ResamplerFactoryTests
{
    private readonly ResamplerFactory _factory = new();

    private double Gain(double hz)
    {
        var input = new float[48000 * 2];
        for (int i = 0; i < input.Length; i++) input[i] = (float)Math.Sin(2 * Math.PI * hz * i / 48000);
        var output = _factory.Create(48000).Process(input, new ParallelOptions());
        var middle = output.AsSpan(output.Length / 4, output.Length / 2);
        double rms = Math.Sqrt(middle.ToArray().Sum(x => (double)x * x) / middle.Length);
        return rms / Math.Sqrt(0.5);
    }

    [Fact]
    public void Low_frequencies_pass_with_unit_gain()
    {
        Assert.Equal(1.0, Gain(200), 0.002);
        Assert.Equal(1.0, Gain(5000), 0.002);
    }

    [Fact]
    public void The_minus_3_dB_point_sits_near_10457_Hz()
    {
        double half = 1 / Math.Sqrt(2), corner = 0;
        for (double hz = 10000; hz < 11000; hz += 10)
            if (Gain(hz) < half) { corner = hz; break; }
        Assert.InRange(corner, 10420, 10500);
    }

    [Fact]
    public void Output_length_follows_the_rate_ratio()
    {
        var output = _factory.Create(48000).Process(new float[48000], new ParallelOptions());
        Assert.Equal(22050, output.Length);
    }

    [Fact]
    public void Resamplers_are_cached_per_rate()
    {
        Assert.Same(_factory.Create(44100), _factory.Create(44100));
        Assert.NotSame(_factory.Create(44100), _factory.Create(48000));
    }

    [Fact]
    public void The_target_rate_passes_through_unchanged()
    {
        var input = new float[] { 1, 2, 3 };
        Assert.Equal(input, _factory.Create(22050).Process(input, new ParallelOptions()));
    }
}
