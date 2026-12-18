namespace Sholto.App.BeatTracking.Tracking;

public interface IPeakPicker
{
    /// <summary>Frame positions of the peaks: a frame is a peak when its logit is above 0 and the maximum of
    /// the frames within 3 either side; runs of peaks at most one frame apart merge into their running mean.</summary>
    IReadOnlyList<double> Pick(float[] logits);
}
