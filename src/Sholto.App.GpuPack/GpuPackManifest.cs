namespace Sholto.App.GpuPack;

/// <summary>The optional GPU pack's pins, read from the embedded <c>gpu-pack.json</c>: one source for the installer,
/// the stem worker and the beat tracker.</summary>
/// <param name="Id">The pack id written to <c>PACK-ID</c>, built from the versions.</param>
/// <param name="MinDriverMajor">The oldest NVIDIA driver (major version) that runs the pack's CUDA.</param>
/// <param name="OnnxRuntimeVersion">The ONNX Runtime version; the app's package references must equal it.</param>
public sealed record GpuPackManifest(
    string Id,
    int MinDriverMajor,
    string OnnxRuntimeVersion,
    IReadOnlyList<GpuPackComponent> Components,
    GpuPackPlatform Linux,
    GpuPackPlatform Windows)
{
    public GpuPackPlatform For(GpuPackOs os) => os == GpuPackOs.Windows ? Windows : Linux;
}
