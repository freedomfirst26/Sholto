using Sholto.App.ExternalTools;
using Sholto.App.Setup.Archives;
using Sholto.App.Setup.Downloads;
using Sholto.App.Setup.Output;

namespace Sholto.App.Setup.Releases;

/// <summary>Downloads the release archive beside the app folder, unpacks it into a stage folder there (the same
/// volume, so every final step is a rename), checks it holds Sholto, then puts it in place: on Windows the whole
/// <c>app</c> folder is swapped; on Linux each file is renamed over its old copy (safe for a running executable; never
/// copied over) and the scripts older releases shipped are removed. The stage and the download are always deleted.</summary>
public sealed class AppFolderInstaller(IVerifiedDownloader downloader, IZipEntryExtractor zip, ITarGzExtractor tar,
    ISetupConsole console, SetupOptions options) : IAppFolderInstaller
{
    private const string StagePrefix = "app-new-";
    private const string AsidePrefix = "app-old-";
    private const string ZipExtension = ".zip";
    private const string TarGzExtension = ".tar.gz";
    private const UnixFileMode Executable =
        UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    private readonly IVerifiedDownloader _downloader = downloader;
    private readonly IZipEntryExtractor _zip = zip;
    private readonly ITarGzExtractor _tar = tar;
    private readonly ISetupConsole _console = console;
    private readonly SetupOptions _options = options;

    public async Task<bool> InstallAsync(ReleaseAsset asset, InstallLayout layout, CancellationToken ct)
    {
        Directory.CreateDirectory(layout.Root);
        var isZip = asset.Url.AbsolutePath.EndsWith(ZipExtension, StringComparison.OrdinalIgnoreCase);
        var stage = Path.Combine(layout.Root, StagePrefix + Guid.NewGuid().ToString("N"));
        var download = stage + (isZip ? ZipExtension : TarGzExtension);

        try
        {
            if (!await _downloader.DownloadAsync(asset.Url, null, download, ct))
            {
                _console.Warn($"could not download {asset.Tag} - nothing was changed");
                return false;
            }

            if (!Unpack(download, stage, isZip)) return false;

            if (!File.Exists(Path.Combine(stage, Path.GetFileName(layout.AppExecutable))))
            {
                _console.Warn("the release archive has no Sholto at its root");
                return false;
            }

            // From here the old app changes: an interrupted update must be redone by the next run.
            File.Delete(layout.VersionFile);
            return layout.ReplaceWholeAppDir ? Swap(stage, layout) : Overlay(stage, layout);
        }
        finally
        {
            Remove(download, stage);
        }
    }

    private bool Unpack(string download, string stage, bool isZip)
    {
        try
        {
            Directory.CreateDirectory(stage);
            if (isZip) _zip.ExtractAll(download, stage);
            else _tar.ExtractAll(download, stage);
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            _console.Warn($"the release archive could not be unpacked: {ex.Message}");
            return false;
        }
    }

    /// <summary>Windows: the old app folder is renamed aside, the stage renamed in, then the old one deleted. If the
    /// stage cannot go in, the old folder is put back, so nothing is ever half-replaced.</summary>
    private bool Swap(string stage, InstallLayout layout)
    {
        var aside = Path.Combine(layout.Root, AsidePrefix + Guid.NewGuid().ToString("N"));
        var hadApp = Directory.Exists(layout.AppDir);
        try
        {
            if (hadApp) Directory.Move(layout.AppDir, aside);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _console.Warn($"could not replace {layout.AppDir}: {ex.Message} - close Sholto and run this again");
            return false;
        }

        try
        {
            Directory.Move(stage, layout.AppDir);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (hadApp) Directory.Move(aside, layout.AppDir);
            _console.Warn($"could not replace {layout.AppDir}: {ex.Message}");
            return false;
        }

        Remove(aside);
        return true;
    }

    /// <summary>Linux: every staged file is renamed onto its target (the user's own files in the folder stay), the
    /// executables get their execute bit back if the archive lost it, and retired scripts go.</summary>
    private bool Overlay(string stage, InstallLayout layout)
    {
        try
        {
            foreach (var folder in Directory.EnumerateDirectories(stage, "*", SearchOption.AllDirectories))
                Directory.CreateDirectory(Path.Combine(layout.AppDir, Path.GetRelativePath(stage, folder)));

            foreach (var file in Directory.EnumerateFiles(stage, "*", SearchOption.AllDirectories).ToList())
                File.Move(file, Path.Combine(layout.AppDir, Path.GetRelativePath(stage, file)), overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _console.Warn($"could not unpack into {layout.AppDir}: {ex.Message}");
            return false;
        }

        if (!OperatingSystem.IsWindows())
        {
            foreach (var name in new[] { Path.GetFileName(layout.AppExecutable), ExternalToolNames.StemWorker,
                         Path.GetFileName(layout.SetupExecutable) })
            {
                var path = Path.Combine(layout.AppDir, name);
                if (File.Exists(path)) File.SetUnixFileMode(path, File.GetUnixFileMode(path) | Executable);
            }
        }

        foreach (var retired in _options.RetiredLinuxFiles)
            File.Delete(Path.Combine(layout.Root, retired));

        return true;
    }

    private void Remove(params string[] paths)
    {
        foreach (var path in paths)
        {
            try
            {
                if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
                else File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _console.Info($"could not remove {path}: {ex.Message}");
            }
        }
    }
}
