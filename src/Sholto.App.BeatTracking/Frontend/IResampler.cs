namespace Sholto.App.BeatTracking.Frontend;

/// <summary>Converts mono audio to the network's 22,050 Hz.</summary>
public interface IResampler
{
    float[] Process(float[] input, ParallelOptions options);
}
