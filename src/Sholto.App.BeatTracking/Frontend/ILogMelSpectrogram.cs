namespace Sholto.App.BeatTracking.Frontend;

public interface ILogMelSpectrogram
{
    /// <summary>Log-magnitude mel spectrogram of 22,050 Hz mono audio at 50 frames a second: returns
    /// [frames][128] with frames = 1 + length / 441.</summary>
    float[] Compute(float[] audio, ParallelOptions options, out int frames);
}
