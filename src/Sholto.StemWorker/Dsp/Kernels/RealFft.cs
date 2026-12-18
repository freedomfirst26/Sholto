namespace Sholto.StemWorker.Dsp.Kernels;

/// <summary>A float real FFT built on a complex transform of half the length (even samples as the real part, odd as the
/// imaginary part), with the bit-reversal and twiddle tables computed once.</summary>
public sealed class RealFft : IRealFft
{
    private readonly int _n;
    private readonly int _m;
    private readonly int[] _bitReverse;
    private readonly float[] _stageCos;
    private readonly float[] _stageSin;
    private readonly float[] _splitCos;
    private readonly float[] _splitSin;

    public RealFft(int size)
    {
        if (size < 4 || (size & (size - 1)) != 0) throw new ArgumentException("The FFT size must be a power of two, at least 4.", nameof(size));
        _n = size;
        _m = size / 2;
        _bitReverse = new int[_m];
        int bits = System.Numerics.BitOperations.Log2((uint)_m);
        for (int i = 0; i < _m; i++)
        {
            int r = 0;
            for (int b = 0; b < bits; b++) if ((i & (1 << b)) != 0) r |= 1 << (bits - 1 - b);
            _bitReverse[i] = r;
        }
        _stageCos = new float[_m / 2];
        _stageSin = new float[_m / 2];
        for (int k = 0; k < _m / 2; k++)
        {
            double a = -2 * Math.PI * k / _m;
            _stageCos[k] = (float)Math.Cos(a);
            _stageSin[k] = (float)Math.Sin(a);
        }
        _splitCos = new float[_m + 1];
        _splitSin = new float[_m + 1];
        for (int k = 0; k <= _m; k++)
        {
            double a = -2 * Math.PI * k / _n;
            _splitCos[k] = (float)Math.Cos(a);
            _splitSin[k] = (float)Math.Sin(a);
        }
    }

    public int Size => _n;

    public int ScratchLength => _n;

    public void Forward(ReadOnlySpan<float> input, Span<float> re, Span<float> im, Span<float> scratch)
    {
        int m = _m;
        var zr = scratch[..m];
        var zi = scratch.Slice(m, m);
        for (int i = 0; i < m; i++)
        {
            int j = _bitReverse[i];
            zr[j] = input[2 * i];
            zi[j] = input[2 * i + 1];
        }
        Butterflies(zr, zi);
        // X[k] = E[k] + W^k O[k], with E = (Z[k] + conj Z[M-k]) / 2 and O = (Z[k] - conj Z[M-k]) / 2i.
        for (int k = 0; k <= m; k++)
        {
            int a = k == m ? 0 : k;
            int b = k == 0 ? 0 : m - k;
            float ar = zr[a], ai = zi[a], br = zr[b], bi = zi[b];
            float er = 0.5f * (ar + br), ei = 0.5f * (ai - bi);
            float or = 0.5f * (ai + bi), oi = -0.5f * (ar - br);
            float c = _splitCos[k], s = _splitSin[k];
            re[k] = er + c * or - s * oi;
            im[k] = ei + c * oi + s * or;
        }
    }

    public void Inverse(ReadOnlySpan<float> re, ReadOnlySpan<float> im, Span<float> output, Span<float> scratch)
    {
        int m = _m;
        var zr = scratch[..m];
        var zi = scratch.Slice(m, m);
        // Z[k] = E[k] + i O[k], E = (X[k] + conj X[M-k]) / 2, O = (X[k] - conj X[M-k]) / (2 W^k).
        for (int k = 0; k < m; k++)
        {
            float xr = re[k], xi = k == 0 ? 0f : im[k];
            int p = m - k;
            float yr = re[p], yi = p == m ? 0f : -im[p];
            float er = 0.5f * (xr + yr), ei = 0.5f * (xi + yi);
            float dr = 0.5f * (xr - yr), di = 0.5f * (xi - yi);
            // O = d / W^k = d * conj(W^k) (|W| = 1)
            float c = _splitCos[k], s = _splitSin[k];
            float or = dr * c + di * s, oi = di * c - dr * s;
            int j = _bitReverse[k];
            // conjugate trick: an inverse transform is a forward transform of the conjugate, conjugated back.
            zr[j] = er - oi;
            zi[j] = -(ei + or);
        }
        Butterflies(zr, zi);
        float scale = 1f / m;
        for (int i = 0; i < m; i++)
        {
            output[2 * i] = zr[i] * scale;
            output[2 * i + 1] = -zi[i] * scale;
        }
    }

    // In-place iterative radix-2 transform of bit-reversed input.
    private void Butterflies(Span<float> zr, Span<float> zi)
    {
        int m = _m;
        for (int len = 2; len <= m; len <<= 1)
        {
            int half = len >> 1, step = m / len;
            for (int i = 0; i < m; i += len)
            {
                for (int k = 0, t = 0; k < half; k++, t += step)
                {
                    float c = _stageCos[t], s = _stageSin[t];
                    int p = i + k, q = p + half;
                    float vr = zr[q] * c - zi[q] * s, vi = zr[q] * s + zi[q] * c;
                    zr[q] = zr[p] - vr; zi[q] = zi[p] - vi;
                    zr[p] += vr; zi[p] += vi;
                }
            }
        }
    }
}
