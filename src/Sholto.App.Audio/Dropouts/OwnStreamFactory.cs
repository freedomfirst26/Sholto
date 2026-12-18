using System.Text.Json;

namespace Sholto.App.Audio.Dropouts;

public sealed class OwnStreamFactory : IOwnStreamFactory
{
    public OwnStream? Create(string pwDumpJson, int processId)
    {
        try
        {
            using var document = JsonDocument.Parse(pwDumpJson);
            if (document.RootElement.ValueKind != JsonValueKind.Array) return null;
            OwnStream? found = null;
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (!item.TryGetProperty("info", out var info) || !info.TryGetProperty("props", out var props)) continue;
                if (!props.TryGetProperty("application.process.id", out var pid) || !pid.TryGetInt32(out var owner) || owner != processId) continue;
                if (!props.TryGetProperty("media.class", out var mediaClass) || mediaClass.GetString() != "Stream/Output/Audio") continue;
                if (!item.TryGetProperty("id", out var id) || !id.TryGetInt32(out var nodeId)) continue;
                var target = props.TryGetProperty("target.object", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() : null;
                found = new OwnStream(nodeId, target);
            }
            return found;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
