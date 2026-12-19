namespace Sholto.App.GpuPack;

/// <summary>The optional GPU pack on this machine: the CUDA provider, the CUDA and cuDNN runtime libraries and a matching
/// ONNX Runtime core library, installed by <c>sholto-setup</c> on machines with an NVIDIA GPU.</summary>
public interface IGpuPackFolder
{
    /// <summary>Where the pack lives, or would go once installed.</summary>
    string Target { get; }

    /// <summary>The pack folder, or null when it is not installed (no CUDA provider in it).</summary>
    string? Folder { get; }

    /// <summary>The ONNX Runtime core library inside the pack (it must sit beside the provider), or null.</summary>
    string? CoreLibrary { get; }

    /// <summary>The CUDA and cuDNN libraries to load before the provider, in dependency order.</summary>
    IReadOnlyList<string> RuntimeLibraries { get; }

    /// <summary>The id in the pack's <c>PACK-ID</c> marker, trimmed of whitespace (LF or CRLF), or null when there is none.</summary>
    string? InstalledId { get; }
}
