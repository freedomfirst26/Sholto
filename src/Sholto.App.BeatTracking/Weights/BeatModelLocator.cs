using Microsoft.Extensions.Options;

namespace Sholto.App.BeatTracking.Weights;

public sealed class BeatModelLocator(IOptions<BeatTrackerOptions> options, string appFolder, string userDataFolder) : IBeatModelLocator
{
    private readonly string _name = options.Value.ModelFileName;
    private readonly string _appFolder = appFolder;
    private readonly string _userDataFolder = userDataFolder;

    public string DownloadPath => Path.Combine(_userDataFolder, "models", _name);

    public string? Find()
    {
        var bundled = Path.Combine(_appFolder, "models", _name);
        if (File.Exists(bundled)) return bundled;
        return File.Exists(DownloadPath) ? DownloadPath : null;
    }
}
