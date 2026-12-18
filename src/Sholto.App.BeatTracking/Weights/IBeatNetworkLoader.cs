using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Weights;

public interface IBeatNetworkLoader
{
    /// <summary>The network, loaded on first use and kept. Downloads the model file when it is not on disk.
    /// Throws <see cref="BeatModelUnavailableException"/> (missing or offline) or <see cref="InvalidDataException"/> (corrupt); a failure is retried on the next call.</summary>
    IBeatNetwork Load(CancellationToken ct);

    /// <summary>Where the loaded network runs: Cuda, or Cpu (also before the first load and after a GPU failure).</summary>
    BeatComputeDevice ActiveDevice { get; }

    /// <summary>For the System Report: "Beats: GPU (CUDA)" or "Beats: CPU".</summary>
    string DeviceLabel { get; }
}
