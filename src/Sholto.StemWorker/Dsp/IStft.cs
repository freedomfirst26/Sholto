namespace Sholto.StemWorker.Dsp;

public interface IStft
{
    /// <summary>demucs's <c>_spec</c> for one segment: <paramref name="mix"/> is <c>[2][Segment]</c> channel-major, the result
    /// <c>[4][Bins][Frames]</c> (<c>channel * 2 + re/im</c>). One caller at a time.</summary>
    void Transform(float[] mix, float[] spectrum);
}
