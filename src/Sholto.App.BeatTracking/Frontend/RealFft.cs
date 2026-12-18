namespace Sholto.App.BeatTracking.Frontend;

/// <summary>Radix-2 decimation-in-time FFT of size 1024 with precomputed twiddles; safe to share between threads.</summary>
public sealed class RealFft : IRealFft
{
    private const int N = 1024;
    private const int Bits = 10;

    private readonly double[] _cos = new double[N / 2];
    private readonly double[] _sin = new double[N / 2];
    private readonly int[] _reverse = new int[N];

    public RealFft()
    {
        for (int k = 0; k < N / 2; k++)
        {
            _cos[k] = Math.Cos(-2 * Math.PI * k / N);
            _sin[k] = Math.Sin(-2 * Math.PI * k / N);
        }
        for (int i = 0; i < N; i++)
        {
            int r = 0;
            for (int b = 0; b < Bits; b++)
                if ((i & (1 << b)) != 0) r |= 1 << (Bits - 1 - b);
            _reverse[i] = r;
        }
    }

    public int Size => N;

    public void Transform(double[] re, double[] im)
    {
        for (int i = 0; i < N; i++)
        {
            int j = _reverse[i];
            if (j <= i) continue;
            (re[i], re[j]) = (re[j], re[i]);
            (im[i], im[j]) = (im[j], im[i]);
        }
        for (int size = 2; size <= N; size <<= 1)
        {
            int halfSize = size >> 1, step = N / size;
            for (int i = 0; i < N; i += size)
            {
                for (int j = 0; j < halfSize; j++)
                {
                    double wr = _cos[j * step], wi = _sin[j * step];
                    int a = i + j, b = a + halfSize;
                    double tr = re[b] * wr - im[b] * wi, ti = re[b] * wi + im[b] * wr;
                    re[b] = re[a] - tr;
                    im[b] = im[a] - ti;
                    re[a] += tr;
                    im[a] += ti;
                }
            }
        }
    }
}
