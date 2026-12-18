namespace Sholto.StemWorker.Input;

/// <summary>44.1 kHz stereo audio as two float arrays of equal length.</summary>
public sealed record StereoAudio(float[] Left, float[] Right)
{
    public int Length => Left.Length;
}
