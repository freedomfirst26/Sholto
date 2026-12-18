using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Gpu;

public interface IGpuBeatNetworkFactory
{
    /// <summary>The CUDA network reading its weights from the .sbm at <paramref name="weightsPath"/>, or null when the GPU pack is
    /// absent or unusable, the graph is missing or does not match the weights, or the card cannot run it.</summary>
    IBeatNetwork? Create(string weightsPath);
}
