namespace Sholto.App.BeatTracking.Frontend;

/// <summary>A 1024-point forward FFT in double precision.</summary>
public interface IRealFft
{
    int Size { get; }

    /// <summary>In-place forward transform. <paramref name="re"/> holds the (real) input in natural order and
    /// <paramref name="im"/> is zero; on return both hold the spectrum.</summary>
    void Transform(double[] re, double[] im);
}
