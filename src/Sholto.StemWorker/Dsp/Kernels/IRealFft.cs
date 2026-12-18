namespace Sholto.StemWorker.Dsp.Kernels;

/// <summary>A real FFT of one fixed size. Instances hold only read-only tables, so one instance serves every thread,
/// each with its own scratch.</summary>
public interface IRealFft
{
    /// <summary>The transform length N (a power of two, at least 4).</summary>
    int Size { get; }

    /// <summary>The scratch length both methods need: <c>Size</c> floats.</summary>
    int ScratchLength { get; }

    /// <summary>Forward transform of <c>Size</c> real samples into the <c>Size/2 + 1</c> bins <c>re</c> and <c>im</c>
    /// (no scaling).</summary>
    void Forward(ReadOnlySpan<float> input, Span<float> re, Span<float> im, Span<float> scratch);

    /// <summary>Inverse of <see cref="Forward"/>, scaled by 1/N so the round trip returns the input. The imaginary parts
    /// of bin 0 and bin N/2 are ignored, as in a real inverse transform.</summary>
    void Inverse(ReadOnlySpan<float> re, ReadOnlySpan<float> im, Span<float> output, Span<float> scratch);
}
