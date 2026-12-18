namespace Sholto.App.BeatTracking.Gpu;

/// <summary>Finds the optional GPU pack (installed by <c>sholto-deps</c>): the CUDA provider, the CUDA and cuDNN libraries and
/// a matching ONNX Runtime core library. Same rules as the stem worker's locator; the worker is an exe so the code is not shared.</summary>
public interface IBeatGpuPack
{
    /// <summary>The pack folder, or null when it is not installed (no CUDA provider in it).</summary>
    string? Folder { get; }

    /// <summary>The ONNX Runtime core library inside the pack, or null.</summary>
    string? CoreLibrary { get; }

    /// <summary>The CUDA and cuDNN libraries to load before the provider, in dependency order.</summary>
    IReadOnlyList<string> RuntimeLibraries { get; }
}
