using System.Text.Json;

namespace Sholto.StemWorker.Weights;

public sealed class StemManifestFactory : IStemManifestFactory
{
    private readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

    public StemManifest Create(string json) =>
        JsonSerializer.Deserialize<StemManifest>(json, _json) ?? throw new InvalidDataException("The stem model manifest is empty.");
}
