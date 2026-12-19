namespace Sholto.App.GpuPack;

public interface IGpuPackManifestFactory
{
    /// <summary>Reads a pins file; throws <see cref="InvalidDataException"/> when a key is missing.</summary>
    GpuPackManifest Create(string json);
}
