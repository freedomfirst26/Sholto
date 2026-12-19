namespace Sholto.App.GpuPack;

/// <summary>The pins file embedded in this assembly.</summary>
public interface IGpuPackManifestResource
{
    /// <summary>The embedded <c>gpu-pack.json</c> text.</summary>
    string Read();
}
