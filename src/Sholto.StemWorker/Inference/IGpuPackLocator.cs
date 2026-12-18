namespace Sholto.StemWorker.Inference;

/// <summary>Finds the optional GPU pack: the CUDA provider, the CUDA and cuDNN runtime libraries and a matching ONNX Runtime
/// core library, installed by <c>sholto-deps</c> on machines with an NVIDIA GPU.</summary>
public interface IGpuPackLocator
{
    /// <summary>The pack folder, or null when it is not installed (no CUDA provider in it).</summary>
    string? Folder { get; }

    /// <summary>The ONNX Runtime core library inside the pack (it must sit beside the provider), or null.</summary>
    string? CoreLibrary { get; }

    /// <summary>The CUDA and cuDNN libraries to load before the provider, in dependency order.</summary>
    IReadOnlyList<string> RuntimeLibraries { get; }
}
