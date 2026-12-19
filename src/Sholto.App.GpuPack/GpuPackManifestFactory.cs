using System.Text.Json;

namespace Sholto.App.GpuPack;

/// <summary>Reads <c>gpu-pack.json</c>: camelCase keys, matched case-insensitively; every key is required.</summary>
public sealed class GpuPackManifestFactory : IGpuPackManifestFactory
{
    public GpuPackManifest Create(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        return new GpuPackManifest(
            Text(root, "id"),
            Required(root, "minDriverMajor").GetInt32(),
            Text(root, "onnxRuntimeVersion"),
            Required(root, "components").EnumerateArray()
                .Select(c => new GpuPackComponent(Text(c, "name"), Text(c, "version"))).ToList(),
            Platform(Required(root, "linux")),
            Platform(Required(root, "windows")));
    }

    private GpuPackPlatform Platform(JsonElement element) => new(
        Download(Required(element, "onnxRuntime")),
        Texts(element, "onnxRuntimeEntries"),
        Required(element, "wheels").EnumerateArray().Select(Download).ToList(),
        Text(element, "wheelLibraryPattern"),
        Text(element, "coreLibrary"),
        Text(element, "providerLibrary"),
        Texts(element, "loadOrder"));

    private GpuPackDownload Download(JsonElement element) =>
        new(Text(element, "name"), new Uri(Text(element, "url"), UriKind.Absolute), Text(element, "sha256"));

    private IReadOnlyList<string> Texts(JsonElement element, string key) =>
        Required(element, key).EnumerateArray().Select(e => e.GetString() ?? throw Missing(key)).ToList();

    private string Text(JsonElement element, string key) => Required(element, key).GetString() ?? throw Missing(key);

    private JsonElement Required(JsonElement element, string key)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, key, StringComparison.OrdinalIgnoreCase)
                    && property.Value.ValueKind != JsonValueKind.Null)
                    return property.Value;
            }
        }

        throw Missing(key);
    }

    private InvalidDataException Missing(string key) => new($"gpu-pack.json: the key \"{key}\" is missing.");
}
