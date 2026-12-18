using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Sholto.App.BeatTracking.Frontend;

/// <summary>Rational L/M polyphase resampler. <paramref name="bank"/> holds one windowed-sinc filter of
/// <paramref name="taps"/> coefficients per output phase (L phases), each normalised to unit DC gain.
/// Output sample n sits at input position n * M / L.</summary>
public sealed class PolyphaseResampler(int up, int down, int taps, float[] bank) : IResampler
{
    private const int Block = 32768;

    private readonly int _up = up;
    private readonly int _down = down;
    private readonly int _taps = taps;
    private readonly float[] _bank = bank;

    public float[] Process(float[] input, ParallelOptions options)
    {
        if (_up == _down) return (float[])input.Clone();
        long outCount = (long)input.Length * _up / _down;
        var output = new float[outCount];
        int half = _taps / 2;
        int blocks = (int)((outCount + Block - 1) / Block);
        Parallel.For(0, blocks, options, b =>
        {
            long end = Math.Min(outCount, (long)(b + 1) * Block);
            for (long n = (long)b * Block; n < end; n++)
            {
                long num = n * _down;
                long i0 = num / _up;
                int phase = (int)(num - i0 * _up);
                long first = i0 - half + 1;
                var h = _bank.AsSpan(phase * _taps, _taps);
                output[n] = first >= 0 && first + _taps <= input.Length
                    ? DotInside(input.AsSpan((int)first, _taps), h)
                    : DotEdge(input, first, h);
            }
        });
        return output;
    }

    private float DotInside(ReadOnlySpan<float> x, ReadOnlySpan<float> h)
    {
        ref float xr = ref MemoryMarshal.GetReference(x);
        ref float hr = ref MemoryMarshal.GetReference(h);
        var a0 = Vector256<float>.Zero;
        var a1 = Vector256<float>.Zero;
        int k = 0;
        for (; k + 16 <= h.Length; k += 16)
        {
            a0 = Vector256.FusedMultiplyAdd(Vector256.LoadUnsafe(ref xr, (nuint)k), Vector256.LoadUnsafe(ref hr, (nuint)k), a0);
            a1 = Vector256.FusedMultiplyAdd(Vector256.LoadUnsafe(ref xr, (nuint)(k + 8)), Vector256.LoadUnsafe(ref hr, (nuint)(k + 8)), a1);
        }
        float acc = Vector256.Sum(a0 + a1);
        for (; k < h.Length; k++) acc += x[k] * h[k];
        return acc;
    }

    private float DotEdge(float[] input, long first, ReadOnlySpan<float> h)
    {
        float acc = 0;
        for (int k = 0; k < h.Length; k++)
        {
            long idx = first + k;
            if (idx >= 0 && idx < input.Length) acc += input[idx] * h[k];
        }
        return acc;
    }
}
