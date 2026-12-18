using System.Runtime.Intrinsics;

using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Kernels;

/// <summary>Packed-panel GEMM: 16-column weight panels, a 4 x 16 FMA register tile, and a work item per
/// (panel, 64-row chunk). Each output is summed by one thread in a fixed order, so results are deterministic.</summary>
public sealed unsafe class Gemm : IGemm
{
    private const int RowChunk = 64;

    public void Linear(PackedLinear weights, float[] a, int aOffset, int lda, int m, float[] c, int cOffset, int ldc,
        bool accumulate, ParallelOptions options)
    {
        if (m <= 0) return;
        int panels = weights.Panels;
        int rowChunks = (m + RowChunk - 1) / RowChunk;
        Parallel.For(0, rowChunks * panels, options, item =>
        {
            int panelIndex = item % panels;
            int r0 = (item / panels) * RowChunk;
            int r1 = Math.Min(m, r0 + RowChunk);
            int columns = Math.Min(16, weights.Out - panelIndex * 16);
            fixed (float* ap = a, cp = c, wp = weights.Data)
            {
                float* panel = wp + (long)panelIndex * weights.In * 16;
                float* bias = null;
                float* biasTile = stackalloc float[16];
                if (weights.Bias is { } b)
                {
                    for (int j = 0; j < 16; j++) biasTile[j] = panelIndex * 16 + j < weights.Out ? b[panelIndex * 16 + j] : 0f;
                    bias = biasTile;
                }
                int r = r0;
                for (; r + 4 <= r1; r += 4)
                    Tile4(ap + aOffset + (long)r * lda, lda, panel, weights.In, cp + cOffset + (long)r * ldc + panelIndex * 16, ldc, columns, bias, accumulate);
                for (; r < r1; r++)
                    Tile1(ap + aOffset + (long)r * lda, panel, weights.In, cp + cOffset + (long)r * ldc + panelIndex * 16, columns, bias, accumulate);
            }
        });
    }

    private void Tile4(float* a, int lda, float* panel, int k, float* c, int ldc, int columns, float* bias, bool accumulate)
    {
        Vector256<float> c00 = default, c01 = default, c10 = default, c11 = default;
        Vector256<float> c20 = default, c21 = default, c30 = default, c31 = default;
        float* a0 = a, a1 = a + lda, a2 = a + 2 * lda, a3 = a + 3 * lda;
        for (int i = 0; i < k; i++)
        {
            var b0 = Vector256.Load(panel + i * 16);
            var b1 = Vector256.Load(panel + i * 16 + 8);
            var x = Vector256.Create(a0[i]); c00 = Vector256.FusedMultiplyAdd(x, b0, c00); c01 = Vector256.FusedMultiplyAdd(x, b1, c01);
            x = Vector256.Create(a1[i]); c10 = Vector256.FusedMultiplyAdd(x, b0, c10); c11 = Vector256.FusedMultiplyAdd(x, b1, c11);
            x = Vector256.Create(a2[i]); c20 = Vector256.FusedMultiplyAdd(x, b0, c20); c21 = Vector256.FusedMultiplyAdd(x, b1, c21);
            x = Vector256.Create(a3[i]); c30 = Vector256.FusedMultiplyAdd(x, b0, c30); c31 = Vector256.FusedMultiplyAdd(x, b1, c31);
        }
        Store(c, c00, c01, columns, bias, accumulate);
        Store(c + ldc, c10, c11, columns, bias, accumulate);
        Store(c + 2 * ldc, c20, c21, columns, bias, accumulate);
        Store(c + 3 * ldc, c30, c31, columns, bias, accumulate);
    }

    private void Tile1(float* a, float* panel, int k, float* c, int columns, float* bias, bool accumulate)
    {
        Vector256<float> c0 = default, c1 = default;
        for (int i = 0; i < k; i++)
        {
            var x = Vector256.Create(a[i]);
            c0 = Vector256.FusedMultiplyAdd(x, Vector256.Load(panel + i * 16), c0);
            c1 = Vector256.FusedMultiplyAdd(x, Vector256.Load(panel + i * 16 + 8), c1);
        }
        Store(c, c0, c1, columns, bias, accumulate);
    }

    private void Store(float* c, Vector256<float> v0, Vector256<float> v1, int columns, float* bias, bool accumulate)
    {
        if (bias != null)
        {
            v0 += Vector256.Load(bias);
            v1 += Vector256.Load(bias + 8);
        }
        if (columns == 16)
        {
            if (accumulate)
            {
                v0 += Vector256.Load(c);
                v1 += Vector256.Load(c + 8);
            }
            v0.Store(c);
            v1.Store(c + 8);
            return;
        }
        float* tile = stackalloc float[16];
        v0.Store(tile);
        v1.Store(tile + 8);
        for (int j = 0; j < columns; j++) c[j] = accumulate ? c[j] + tile[j] : tile[j];
    }
}
