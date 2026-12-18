using System.Runtime.Intrinsics;

using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Kernels;

/// <summary>Portable <see cref="Vector256{T}"/> implementation of <see cref="IVectorMath"/>.</summary>
public sealed unsafe class VectorMath : IVectorMath
{
    private const int RowBlock = 256;
    private const int GeluBlock = 65536;

    public void Exp(ReadOnlySpan<float> x, Span<float> y)
    {
        if (y.Length < x.Length) throw new ArgumentException("Output is shorter than the input.", nameof(y));
        fixed (float* xp = x, yp = y)
        {
            int i = 0;
            for (; i + 8 <= x.Length; i += 8) Vector256.Exp(Vector256.Load(xp + i)).Store(yp + i);
            for (; i < x.Length; i++) yp[i] = MathF.Exp(xp[i]);
        }
    }

    public void Gelu(Span<float> x)
    {
        fixed (float* p = x) GeluRange(p, x.Length);
    }

    public void GeluParallel(float[] data, int count, ParallelOptions options)
    {
        int chunks = (count + GeluBlock - 1) / GeluBlock;
        Parallel.For(0, chunks, options, c =>
        {
            int start = c * GeluBlock;
            int end = Math.Min(count, start + GeluBlock);
            fixed (float* p = data) GeluRange(p + start, end - start);
        });
    }

    public void Sigmoid(Span<float> x)
    {
        fixed (float* p = x)
        {
            int i = 0;
            var one = Vector256.Create(1f);
            for (; i + 8 <= x.Length; i += 8) (one / (one + Vector256.Exp(-Vector256.Load(p + i)))).Store(p + i);
            for (; i < x.Length; i++) p[i] = 1f / (1f + MathF.Exp(-p[i]));
        }
    }

    public float ExpMinusMax(Span<float> row, int valid)
    {
        fixed (float* p = row)
        {
            var mv = Vector256.Create(float.NegativeInfinity);
            int j = 0;
            for (; j + 8 <= valid; j += 8) mv = Vector256.Max(mv, Vector256.Load(p + j));
            float max = float.NegativeInfinity;
            for (int e = 0; e < 8; e++) max = MathF.Max(max, mv.GetElement(e));
            for (; j < valid; j++) max = MathF.Max(max, p[j]);

            var maxVec = Vector256.Create(max);
            var sum = Vector256<float>.Zero;
            j = 0;
            for (; j + 8 <= valid; j += 8)
            {
                var e = Vector256.Exp(Vector256.Load(p + j) - maxVec);
                e.Store(p + j);
                sum += e;
            }
            float total = Vector256.Sum(sum);
            for (; j < valid; j++)
            {
                p[j] = MathF.Exp(p[j] - max);
                total += p[j];
            }
            for (j = valid; j < row.Length; j++) p[j] = 0;
            return total;
        }
    }

    public void RmsNorm(float[] x, float[] y, int rows, int dim, float[] gamma, ParallelOptions options)
    {
        float scale = MathF.Sqrt(dim);
        Parallel.For(0, (rows + RowBlock - 1) / RowBlock, options, block =>
        {
            fixed (float* xp = x, yp = y, g = gamma)
            {
                int end = Math.Min(rows, block * RowBlock + RowBlock);
                for (int r = block * RowBlock; r < end; r++)
                {
                    float* xr = xp + (long)r * dim;
                    float* yr = yp + (long)r * dim;
                    var acc = Vector256<float>.Zero;
                    int i = 0;
                    for (; i + 8 <= dim; i += 8)
                    {
                        var v = Vector256.Load(xr + i);
                        acc = Vector256.FusedMultiplyAdd(v, v, acc);
                    }
                    float sumSquares = Vector256.Sum(acc);
                    for (; i < dim; i++) sumSquares += xr[i] * xr[i];
                    float s = scale / MathF.Max(MathF.Sqrt(sumSquares), 1e-12f);
                    var sv = Vector256.Create(s);
                    i = 0;
                    for (; i + 8 <= dim; i += 8) (Vector256.Load(xr + i) * sv * Vector256.Load(g + i)).Store(yr + i);
                    for (; i < dim; i++) yr[i] = xr[i] * s * g[i];
                }
            }
        });
    }

    public void ApplyAffine(float[] x, int rows, int channels, ChannelAffine affine, bool gelu, ParallelOptions options)
    {
        if (channels % 8 != 0) throw new ArgumentException("Channel count must be a multiple of 8.", nameof(channels));
        Parallel.For(0, (rows + RowBlock - 1) / RowBlock, options, block =>
        {
            fixed (float* xp = x, s = affine.Scale, h = affine.Shift)
            {
                int end = Math.Min(rows, block * RowBlock + RowBlock);
                for (int r = block * RowBlock; r < end; r++)
                {
                    float* xr = xp + (long)r * channels;
                    for (int i = 0; i < channels; i += 8)
                    {
                        var v = Vector256.FusedMultiplyAdd(Vector256.Load(xr + i), Vector256.Load(s + i), Vector256.Load(h + i));
                        (gelu ? GeluVector(v) : v).Store(xr + i);
                    }
                }
            }
        });
    }

    private void GeluRange(float* p, int count)
    {
        int i = 0;
        for (; i + 8 <= count; i += 8) GeluVector(Vector256.Load(p + i)).Store(p + i);
        if (i < count)
        {
            var tail = stackalloc float[8];
            for (int k = 0; k < 8; k++) tail[k] = i + k < count ? p[i + k] : 0f;
            GeluVector(Vector256.Load(tail)).Store(tail);
            for (int k = 0; i + k < count; k++) p[i + k] = tail[k];
        }
    }

    /// <summary>Exact erf GELU: erf by Abramowitz-Stegun 7.1.26 (absolute error under 1.5e-7).</summary>
    private Vector256<float> GeluVector(Vector256<float> x)
    {
        var u = x * Vector256.Create(0.70710678118654752f);
        var au = Vector256.Abs(u);
        var t = Vector256.Create(1f) / Vector256.FusedMultiplyAdd(au, Vector256.Create(0.3275911f), Vector256.Create(1f));
        var poly = Vector256.Create(1.061405429f);
        poly = Vector256.FusedMultiplyAdd(poly, t, Vector256.Create(-1.453152027f));
        poly = Vector256.FusedMultiplyAdd(poly, t, Vector256.Create(1.421413741f));
        poly = Vector256.FusedMultiplyAdd(poly, t, Vector256.Create(-0.284496736f));
        poly = Vector256.FusedMultiplyAdd(poly, t, Vector256.Create(0.254829592f));
        poly *= t;
        var e = Vector256.Create(1f) - poly * Vector256.Exp(-(au * au));
        var erf = Vector256.ConditionalSelect(Vector256.LessThan(u, Vector256<float>.Zero), -e, e);
        return Vector256.Create(0.5f) * x * (Vector256.Create(1f) + erf);
    }
}
