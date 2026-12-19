namespace Sholto.App.GpuPack;

public sealed class GpuPackFolder(GpuPackPlatform platform, string target) : IGpuPackFolder
{
    private const string MarkerFileName = "PACK-ID";

    private readonly GpuPackPlatform _platform = platform;
    private readonly string _target = target;

    public string Target => _target;

    public string? Folder =>
        Directory.Exists(_target) && File.Exists(Path.Combine(_target, _platform.ProviderLibrary)) ? _target : null;

    public string? CoreLibrary
    {
        get
        {
            var path = Folder is null ? null : Path.Combine(Folder, _platform.CoreLibrary);
            return path is not null && File.Exists(path) ? path : null;
        }
    }

    public IReadOnlyList<string> RuntimeLibraries
    {
        get
        {
            var folder = Folder;
            if (folder is null) return [];
            var found = new List<string>();
            foreach (var pattern in _platform.LoadOrder)
                found.AddRange(Directory.GetFiles(folder, pattern).OrderBy(p => p, StringComparer.Ordinal).Take(1));
            return found;
        }
    }

    public string? InstalledId
    {
        get
        {
            var marker = Path.Combine(_target, MarkerFileName);
            if (!File.Exists(marker)) return null;
            var id = File.ReadAllText(marker).Trim();
            return id.Length == 0 ? null : id;
        }
    }
}
