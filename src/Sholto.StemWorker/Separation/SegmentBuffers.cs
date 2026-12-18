using Sholto.StemWorker.Dsp;

namespace Sholto.StemWorker.Separation;

/// <summary>The arrays of one segment travelling through the pipeline; a few are pooled and reused.</summary>
public sealed class SegmentBuffers
{
    public float[] Mix { get; } = new float[HtdemucsShape.Channels * HtdemucsShape.Segment];
    public float[] Spectrum { get; } = new float[HtdemucsShape.SpectrumChannels * HtdemucsShape.Bins * HtdemucsShape.Frames];
    public float[] SpectrumOut { get; } = new float[HtdemucsShape.Sources * HtdemucsShape.SpectrumChannels * HtdemucsShape.Bins * HtdemucsShape.Frames];
    public float[] WaveOut { get; } = new float[HtdemucsShape.Sources * HtdemucsShape.Channels * HtdemucsShape.Segment];

    public SegmentPlan Plan { get; set; } = new(0, 0, 0, 0);
}
