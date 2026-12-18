namespace Sholto.StemWorker.Dsp;

/// <summary>The working arrays one inverse-transform task needs; each thread keeps its own.</summary>
public sealed class InverseStftScratch
{
    public InverseStftScratch(int fftScratch)
    {
        Re = new float[HtdemucsShape.NFft / 2 + 1];
        Im = new float[HtdemucsShape.NFft / 2 + 1];
        Frame = new float[HtdemucsShape.NFft];
        Work = new float[fftScratch];
        Accumulator = new float[InverseStft.FullLength];
        Output = new float[HtdemucsShape.Segment];
    }

    public float[] Re { get; }
    public float[] Im { get; }
    public float[] Frame { get; }
    public float[] Work { get; }
    public float[] Accumulator { get; }

    /// <summary>The finished segment of one source and channel (<see cref="HtdemucsShape.Segment"/> samples).</summary>
    public float[] Output { get; }
}
