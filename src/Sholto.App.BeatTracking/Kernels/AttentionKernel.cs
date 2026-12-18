using System.Runtime.Intrinsics;

using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Kernels;

/// <summary>Attention in two shapes. Sequences of up to 64 tokens (the frequency direction) take a direct
/// path. Longer ones (the time direction) take a blocked path: eight queries against eight-key panels, a
/// vector softmax, then P x V two rows at a time.</summary>
public sealed unsafe class AttentionKernel(IVectorMath math) : IAttentionKernel
{
    private const int HeadDim = 32;
    private const int ShortLimit = 64;
    private const int QueryChunk = 64;

    private readonly IVectorMath _math = math;

    public void Attend(float[] qkv, float[] gates, float[] output, SequenceLayout sequences, int dim,
        ActivationArena arena, ParallelOptions options)
    {
        if (sequences.Length <= ShortLimit) Short(qkv, gates, output, sequences, dim, options);
        else Long(qkv, gates, output, sequences, dim, arena, options);
    }

    private void Short(float[] qkv, float[] gates, float[] output, SequenceLayout seq, int dim, ParallelOptions options)
    {
        int heads = dim / HeadDim, stride = 3 * dim, length = seq.Length;
        Parallel.For(0, seq.Count, options, s =>
        {
            float* scores = stackalloc float[ShortLimit];
            fixed (float* qp = qkv, op = output, gp = gates)
            {
                for (int h = 0; h < heads; h++)
                {
                    for (int i = 0; i < length; i++)
                    {
                        long row = seq.Row(s, i);
                        float* q = qp + row * stride + h * HeadDim;
                        for (int j = 0; j < length; j++)
                        {
                            float* k = qp + (long)seq.Row(s, j) * stride + dim + h * HeadDim;
                            var acc = Vector256.Load(q) * Vector256.Load(k);
                            acc = Vector256.FusedMultiplyAdd(Vector256.Load(q + 8), Vector256.Load(k + 8), acc);
                            acc = Vector256.FusedMultiplyAdd(Vector256.Load(q + 16), Vector256.Load(k + 16), acc);
                            acc = Vector256.FusedMultiplyAdd(Vector256.Load(q + 24), Vector256.Load(k + 24), acc);
                            scores[j] = Vector256.Sum(acc);
                        }
                        float sum = _math.ExpMinusMax(new Span<float>(scores, length), length);
                        Vector256<float> o0 = default, o1 = default, o2 = default, o3 = default;
                        for (int j = 0; j < length; j++)
                        {
                            float* v = qp + (long)seq.Row(s, j) * stride + 2 * dim + h * HeadDim;
                            var pj = Vector256.Create(scores[j]);
                            o0 = Vector256.FusedMultiplyAdd(pj, Vector256.Load(v), o0);
                            o1 = Vector256.FusedMultiplyAdd(pj, Vector256.Load(v + 8), o1);
                            o2 = Vector256.FusedMultiplyAdd(pj, Vector256.Load(v + 16), o2);
                            o3 = Vector256.FusedMultiplyAdd(pj, Vector256.Load(v + 24), o3);
                        }
                        var f = Vector256.Create(gp[row * heads + h] / sum);
                        float* dst = op + row * dim + h * HeadDim;
                        (o0 * f).Store(dst);
                        (o1 * f).Store(dst + 8);
                        (o2 * f).Store(dst + 16);
                        (o3 * f).Store(dst + 24);
                    }
                }
            }
        });
    }

    private void Long(float[] qkv, float[] gates, float[] output, SequenceLayout seq, int dim, ActivationArena arena, ParallelOptions options)
    {
        int heads = dim / HeadDim, stride = 3 * dim, length = seq.Length;
        int padded = (length + 7) / 8 * 8, panels = padded / 8;
        int pairs = seq.Count * heads;
        long per = (long)padded * HeadDim;
        var qBuf = arena.Rent(pairs * per);
        var kBuf = arena.Rent(pairs * per);
        var vBuf = arena.Rent(pairs * per);
        try
        {
            // Per (sequence, head): Q and V as [token][32], K as 8-key panels [panel][d][8]. Padding keys are zero.
            Parallel.For(0, pairs, options, pair =>
            {
                int s = pair / heads, h = pair % heads;
                long b = pair * per;
                Array.Clear(kBuf, (int)b, (int)per);
                Array.Clear(qBuf, (int)b, (int)per);
                Array.Clear(vBuf, (int)b, (int)per);
                for (int i = 0; i < length; i++)
                {
                    long row = (long)seq.Row(s, i) * stride;
                    for (int d = 0; d < HeadDim; d++)
                    {
                        qBuf[b + i * HeadDim + d] = qkv[row + h * HeadDim + d];
                        kBuf[b + ((i / 8) * HeadDim + d) * 8 + (i % 8)] = qkv[row + dim + h * HeadDim + d];
                        vBuf[b + i * HeadDim + d] = qkv[row + 2 * dim + h * HeadDim + d];
                    }
                }
            });

            int queryChunks = (length + QueryChunk - 1) / QueryChunk;
            Parallel.For(0, pairs * queryChunks, options, () => new float[8 * padded], (item, _, scoreBuf) =>
            {
                int pair = item / queryChunks, chunk = item % queryChunks;
                int s = pair / heads, h = pair % heads;
                long b = pair * per;
                float* inverse = stackalloc float[8];
                fixed (float* qb = &qBuf[b], kb = &kBuf[b], vb = &vBuf[b], sp = scoreBuf, op = output, gp = gates)
                {
                    int chunkEnd = Math.Min(length, chunk * QueryChunk + QueryChunk);
                    for (int q0 = chunk * QueryChunk; q0 < chunkEnd; q0 += 8)
                    {
                        int nq = Math.Min(8, length - q0);
                        float* qr = qb + (long)q0 * HeadDim;
                        for (int panel = 0; panel < panels; panel++)
                        {
                            float* kp = kb + (long)panel * HeadDim * 8;
                            Vector256<float> a0 = default, a1 = default, a2 = default, a3 = default, a4 = default, a5 = default, a6 = default, a7 = default;
                            for (int d = 0; d < HeadDim; d++)
                            {
                                var kv = Vector256.Load(kp + d * 8);
                                a0 = Vector256.FusedMultiplyAdd(Vector256.Create(qr[d]), kv, a0);
                                a1 = Vector256.FusedMultiplyAdd(Vector256.Create(qr[HeadDim + d]), kv, a1);
                                a2 = Vector256.FusedMultiplyAdd(Vector256.Create(qr[2 * HeadDim + d]), kv, a2);
                                a3 = Vector256.FusedMultiplyAdd(Vector256.Create(qr[3 * HeadDim + d]), kv, a3);
                                a4 = Vector256.FusedMultiplyAdd(Vector256.Create(qr[4 * HeadDim + d]), kv, a4);
                                a5 = Vector256.FusedMultiplyAdd(Vector256.Create(qr[5 * HeadDim + d]), kv, a5);
                                a6 = Vector256.FusedMultiplyAdd(Vector256.Create(qr[6 * HeadDim + d]), kv, a6);
                                a7 = Vector256.FusedMultiplyAdd(Vector256.Create(qr[7 * HeadDim + d]), kv, a7);
                            }
                            float* dst = sp + panel * 8;
                            a0.Store(dst); a1.Store(dst + padded); a2.Store(dst + 2 * padded); a3.Store(dst + 3 * padded);
                            a4.Store(dst + 4 * padded); a5.Store(dst + 5 * padded); a6.Store(dst + 6 * padded); a7.Store(dst + 7 * padded);
                        }
                        for (int r = 0; r < nq; r++)
                            inverse[r] = 1f / _math.ExpMinusMax(new Span<float>(sp + r * padded, padded), length);
                        for (int r = 0; r < nq; r += 2)
                        {
                            bool two = r + 1 < nq;
                            float* p0 = sp + r * padded;
                            float* p1 = sp + (two ? r + 1 : r) * padded;
                            Vector256<float> x0 = default, x1 = default, x2 = default, x3 = default, y0 = default, y1 = default, y2 = default, y3 = default;
                            for (int j = 0; j < length; j++)
                            {
                                float* v = vb + (long)j * HeadDim;
                                var v0 = Vector256.Load(v); var v1 = Vector256.Load(v + 8);
                                var v2 = Vector256.Load(v + 16); var v3 = Vector256.Load(v + 24);
                                var w0 = Vector256.Create(p0[j]); var w1 = Vector256.Create(p1[j]);
                                x0 = Vector256.FusedMultiplyAdd(w0, v0, x0); x1 = Vector256.FusedMultiplyAdd(w0, v1, x1);
                                x2 = Vector256.FusedMultiplyAdd(w0, v2, x2); x3 = Vector256.FusedMultiplyAdd(w0, v3, x3);
                                y0 = Vector256.FusedMultiplyAdd(w1, v0, y0); y1 = Vector256.FusedMultiplyAdd(w1, v1, y1);
                                y2 = Vector256.FusedMultiplyAdd(w1, v2, y2); y3 = Vector256.FusedMultiplyAdd(w1, v3, y3);
                            }
                            long row = seq.Row(s, q0 + r);
                            var f = Vector256.Create(inverse[r] * gp[row * heads + h]);
                            float* dst = op + row * dim + h * HeadDim;
                            (x0 * f).Store(dst); (x1 * f).Store(dst + 8); (x2 * f).Store(dst + 16); (x3 * f).Store(dst + 24);
                            if (two)
                            {
                                long row2 = seq.Row(s, q0 + r + 1);
                                var f2 = Vector256.Create(inverse[r + 1] * gp[row2 * heads + h]);
                                float* dst2 = op + row2 * dim + h * HeadDim;
                                (y0 * f2).Store(dst2); (y1 * f2).Store(dst2 + 8); (y2 * f2).Store(dst2 + 16); (y3 * f2).Store(dst2 + 24);
                            }
                        }
                    }
                }
                return scoreBuf;
            }, _ => { });
        }
        finally
        {
            arena.Return(qBuf);
            arena.Return(kBuf);
            arena.Return(vBuf);
        }
    }
}
