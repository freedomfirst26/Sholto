namespace Sholto.App.GpuPack;

/// <summary>The GPU pack for one OS: what the installer downloads and unpacks, and the file names the readers load.</summary>
/// <param name="OnnxRuntime">The ONNX Runtime GPU nupkg.</param>
/// <param name="OnnxRuntimeEntries">The entries of that nupkg copied flat into the pack folder.</param>
/// <param name="Wheels">The NVIDIA wheels, one per component, in the manifest's component order.</param>
/// <param name="WheelLibraryPattern">The glob (with <c>**</c>) of the libraries taken from each wheel.</param>
/// <param name="CoreLibrary">The ONNX Runtime core library file name; it must sit beside the provider.</param>
/// <param name="ProviderLibrary">The CUDA provider file name; its presence means the pack is installed.</param>
/// <param name="LoadOrder">File patterns of the CUDA and cuDNN libraries, each needing only ones before it.</param>
public sealed record GpuPackPlatform(
    GpuPackDownload OnnxRuntime,
    IReadOnlyList<string> OnnxRuntimeEntries,
    IReadOnlyList<GpuPackDownload> Wheels,
    string WheelLibraryPattern,
    string CoreLibrary,
    string ProviderLibrary,
    IReadOnlyList<string> LoadOrder);
