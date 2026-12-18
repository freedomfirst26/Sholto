using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Tracking;

public interface IWindowedInference
{
    /// <summary>Start frame of every window for a spectrogram of <paramref name="frames"/> frames.</summary>
    IReadOnlyList<int> WindowStarts(int frames);

    /// <summary>Runs the network over overlapping 1,500-frame windows and stitches the logits.</summary>
    BeatLogits Run(IBeatNetwork network, float[] spectrogram, int frames, ParallelOptions options);
}
