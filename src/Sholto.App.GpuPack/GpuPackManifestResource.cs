namespace Sholto.App.GpuPack;

public sealed class GpuPackManifestResource : IGpuPackManifestResource
{
    private const string ResourceName = "gpu-pack.json";

    public string Read()
    {
        using var stream = typeof(GpuPackManifestResource).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidDataException($"The embedded resource {ResourceName} is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
