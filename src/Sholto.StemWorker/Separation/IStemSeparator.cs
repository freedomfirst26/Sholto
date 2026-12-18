using Sholto.StemWorker.Inference;
using Sholto.StemWorker.Input;

namespace Sholto.StemWorker.Separation;

public interface IStemSeparator
{
    /// <summary>Separates a 44.1 kHz stereo track into drums, bass, other and vocals with <paramref name="network"/>.</summary>
    SeparatedStems Separate(IStemNetwork network, StereoAudio audio, int shiftOffset, ISeparationProgress progress,
        SeparationTimings timings, CancellationToken ct);
}
