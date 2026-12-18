using System.Collections.Concurrent;

namespace Sholto.App.BeatTracking.Frontend;

/// <summary>Designs the Kaiser-windowed sinc low-pass for each input rate. The cutoff (10,540 Hz, 110 dB, 384
/// taps per phase at 48 kHz) was fitted to the roll-off of the sox HQ resampler the Beat This! network was
/// trained behind, so band-limiting matches in the top mel bands.</summary>
public sealed class ResamplerFactory : IResamplerFactory
{
    public const int TargetRate = 22050;
    private const double CutoffHz = 10540;
    private const double AttenuationDb = 110;
    private const int HalfAt48k = 192;

    private readonly ConcurrentDictionary<int, IResampler> _cache = new();

    public IResampler Create(int inputRate)
    {
        if (inputRate <= 0) throw new ArgumentOutOfRangeException(nameof(inputRate));
        return _cache.GetOrAdd(inputRate, Build);
    }

    private IResampler Build(int inputRate)
    {
        int g = Gcd(inputRate, TargetRate);
        int up = TargetRate / g, down = inputRate / g;
        if (up == down) return new PolyphaseResampler(1, 1, 16, new float[16]);

        // Half-length scales with the rate (a multiple of 8, so the tap count is a multiple of 16).
        int half = Math.Max(8, (int)Math.Round(HalfAt48k * inputRate / 48000.0 / 8) * 8);
        int taps = 2 * half;
        double fc = Math.Min(CutoffHz, 0.49 * Math.Min(inputRate, TargetRate)) / inputRate;
        double beta = 0.1102 * (AttenuationDb - 8.7);
        double i0Beta = BesselI0(beta);
        var bank = new float[up * taps];
        var tmp = new double[taps];
        for (int phase = 0; phase < up; phase++)
        {
            double frac = phase / (double)up, sum = 0;
            for (int k = 0; k < taps; k++)
            {
                double u = (k - half + 1) - frac;
                double x = u / half;
                double w = Math.Abs(x) >= 1 ? 0 : BesselI0(beta * Math.Sqrt(1 - x * x)) / i0Beta;
                double arg = 2 * fc * u;
                double s = arg == 0 ? 2 * fc : 2 * fc * Math.Sin(Math.PI * arg) / (Math.PI * arg);
                tmp[k] = s * w;
                sum += tmp[k];
            }
            for (int k = 0; k < taps; k++) bank[phase * taps + k] = (float)(tmp[k] / sum);
        }
        return new PolyphaseResampler(up, down, taps, bank);
    }

    private int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);

    private double BesselI0(double x)
    {
        double sum = 1, term = 1;
        for (int k = 1; k < 60; k++)
        {
            term *= (x / (2 * k)) * (x / (2 * k));
            sum += term;
            if (term < 1e-17 * sum) break;
        }
        return sum;
    }
}
