using Sholto.App.ExternalTools;

namespace Sholto.App.Setup.Dependencies;

/// <summary>Finds the real <c>ffmpeg.exe</c> the way install-deps.ps1's <c>Find-SholtoFfmpeg</c> did: the first one on
/// PATH, followed through a symlink (winget's <c>WinGet\Links</c> entries are symlinks), else the first one under
/// <c>&lt;localAppData&gt;\Microsoft\WinGet\Packages\&lt;wingetId&gt;*</c>, for a fresh install whose link or PATH entry
/// this process cannot see yet. Pure file-system work, so it runs (and is tested) on any OS.</summary>
public sealed class WindowsFfmpegLocator(string localAppData, SetupOptions options) : IFfmpegLocator
{
    private const char PathListSeparator = ';';

    private readonly string _localAppData = localAppData;
    private readonly SetupOptions _options = options;

    private string FileName => ExternalToolNames.Ffmpeg + ".exe";

    public string? Find(string path)
    {
        foreach (var entry in path.Split(PathListSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var candidate = Path.Combine(entry.Trim('"'), FileName);
            if (File.Exists(candidate)) return RealPath(candidate);
        }
        return InWingetPackages();
    }

    private string? InWingetPackages()
    {
        var packages = Path.Combine(_localAppData, "Microsoft", "WinGet", "Packages");
        if (!Directory.Exists(packages)) return null;
        try
        {
            return Directory.EnumerateDirectories(packages, _options.FfmpegWingetId + "*")
                .Order(StringComparer.OrdinalIgnoreCase)
                .SelectMany(package => Directory.EnumerateFiles(package, FileName, SearchOption.AllDirectories)
                    .Order(StringComparer.OrdinalIgnoreCase))
                .FirstOrDefault();
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private string RealPath(string candidate)
    {
        try
        {
            return new FileInfo(candidate).ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? candidate;
        }
        catch (IOException)
        {
            return candidate;
        }
        catch (UnauthorizedAccessException)
        {
            return candidate;
        }
    }
}
