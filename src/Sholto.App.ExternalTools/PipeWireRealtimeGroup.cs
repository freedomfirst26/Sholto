namespace Sholto.App.ExternalTools;

/// <summary>
/// Reads the PipeWire limits files (<c>/etc/security/limits.d/*pw*rlimits*</c>) for the group granted real-time
/// priority: pipewire on Ubuntu/Debian, audio or realtime elsewhere. The group is read from the file, never assumed.
/// Reads files only; the folder is a parameter so a test can point it at a fake tree.
/// </summary>
public sealed class PipeWireRealtimeGroup(string limitsDir) : IPipeWireRealtimeGroup
{
    private const string LimitsPattern = "*pw*rlimits*";

    private readonly string _limitsDir = limitsDir;

    public string? Find()
    {
        try
        {
            if (!Directory.Exists(_limitsDir)) return null;
            foreach (var file in Directory.EnumerateFiles(_limitsDir, LimitsPattern).Order(StringComparer.Ordinal))
            foreach (var line in SafeLines(file))
            {
                var parts = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 4 && parts[0].StartsWith('@') && parts[2] == "rtprio" && parts[0].Length > 1)
                    return parts[0][1..];
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
        return null;
    }

    public string FixCommand(string group) => $"sudo usermod -aG {group} $USER";

    private IEnumerable<string> SafeLines(string path)
    {
        try { return File.ReadAllLines(path); }
        catch (IOException) { return []; }
        catch (UnauthorizedAccessException) { return []; }
    }
}
