using Sholto.App.BeatTracking.Kernels;

namespace Sholto.App.BeatTracking.Model;

/// <summary>Gated multi-head self-attention residual with rotary positions, over the sequences of a
/// <see cref="SequenceLayout"/>: x += to_out(gate * attention(rotary(q), rotary(k), v)).</summary>
public sealed class PartialAttention(AttentionWeights weights, int dim, RotaryTable rotary, IGemm gemm, IVectorMath math, IAttentionKernel kernel)
{
    private const int HeadDim = 32;
    private const int RotateBlock = 64;

    private readonly AttentionWeights _weights = weights;
    private readonly int _dim = dim;
    private readonly RotaryTable _rotary = rotary;
    private readonly IGemm _gemm = gemm;
    private readonly IVectorMath _math = math;
    private readonly IAttentionKernel _kernel = kernel;

    public void AddTo(float[] x, int rows, SequenceLayout sequences, ActivationArena arena, ParallelOptions options)
    {
        int heads = _dim / HeadDim, qkvDim = 3 * _dim;
        var normed = arena.Rent((long)rows * _dim);
        var qkv = arena.Rent((long)rows * qkvDim);
        var gates = arena.Rent((long)rows * heads);
        var attended = arena.Rent((long)rows * _dim);
        try
        {
            _math.RmsNorm(x, normed, rows, _dim, _weights.Gamma, options);
            _gemm.Linear(_weights.Qkv, normed, 0, _dim, rows, qkv, 0, qkvDim, false, options);
            _gemm.Linear(_weights.Gates, normed, 0, _dim, rows, gates, 0, heads, false, options);
            _math.Sigmoid(gates.AsSpan(0, rows * heads));
            ApplyRotary(qkv, sequences, heads, qkvDim, options);
            _kernel.Attend(qkv, gates, attended, sequences, _dim, arena, options);
            _gemm.Linear(_weights.Out, attended, 0, _dim, rows, x, 0, _dim, true, options);
        }
        finally
        {
            arena.Return(normed);
            arena.Return(qkv);
            arena.Return(gates);
            arena.Return(attended);
        }
    }

    /// <summary>Rotates q and k by their position in the sequence (interleaved pairs) and folds 1/sqrt(32) into q.</summary>
    private void ApplyRotary(float[] qkv, SequenceLayout seq, int heads, int qkvDim, ParallelOptions options)
    {
        float queryScale = 1f / MathF.Sqrt(HeadDim);
        int total = seq.Count * seq.Length;
        Parallel.For(0, (total + RotateBlock - 1) / RotateBlock, options, block =>
        {
            int end = Math.Min(total, block * RotateBlock + RotateBlock);
            for (int t = block * RotateBlock; t < end; t++)
            {
                int s = t / seq.Length, i = t % seq.Length;
                long row = (long)seq.Row(s, i) * qkvDim;
                for (int h = 0; h < heads; h++)
                {
                    Rotate(qkv, row + h * HeadDim, i, queryScale);
                    Rotate(qkv, row + _dim + h * HeadDim, i, 1f);
                }
            }
        });
    }

    private void Rotate(float[] a, long offset, int position, float scale)
    {
        if (position >= _rotary.MaxPosition) throw new InvalidOperationException("Sequence is longer than the rotary table.");
        for (int p = 0; p < RotaryTable.Pairs; p++)
        {
            float c = _rotary.Cos[position * RotaryTable.Pairs + p], s = _rotary.Sin[position * RotaryTable.Pairs + p];
            float x0 = a[offset + 2 * p], x1 = a[offset + 2 * p + 1];
            a[offset + 2 * p] = (x0 * c - x1 * s) * scale;
            a[offset + 2 * p + 1] = (x1 * c + x0 * s) * scale;
        }
    }
}
