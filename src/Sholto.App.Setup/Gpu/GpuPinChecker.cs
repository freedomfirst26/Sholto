using Sholto.App.GpuPack;
using Sholto.App.Setup.Archives;
using Sholto.App.Setup.Downloads;
using Sholto.App.Setup.Output;

namespace Sholto.App.Setup.Gpu;

/// <summary>The real <see cref="IGpuPinChecker"/>: downloads every GPU pack file for one OS, checks its SHA-256 and
/// extracts what the installer would take (every nupkg entry; the wheel pattern) into a scratch folder, one file at a
/// time, deleting each afterwards. This is how the Windows pins and patterns are checked from Linux. It goes on after a
/// failure, so one run reports every file.</summary>
public sealed class GpuPinChecker(
    GpuPackManifest manifest,
    IVerifiedDownloader downloader,
    IZipEntryExtractor zip,
    ISetupConsole console) : IGpuPinChecker
{
    private const string TempPrefix = "sholto-pins-";

    private readonly GpuPackManifest _manifest = manifest;
    private readonly IVerifiedDownloader _downloader = downloader;
    private readonly IZipEntryExtractor _zip = zip;
    private readonly ISetupConsole _console = console;

    public async Task<bool> CheckAsync(GpuPackOs os, CancellationToken ct)
    {
        var platform = _manifest.For(os);
        _console.Info($"GPU pack {_manifest.Id} for {os.ToString().ToLowerInvariant()}: {platform.Wheels.Count + 1} files");
        var temp = Path.Combine(Path.GetTempPath(), TempPrefix + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(temp);
            var ok = await CheckAsync(platform.OnnxRuntime, platform.OnnxRuntimeEntries, platform.OnnxRuntimeEntries.Count, temp, ct)
                .ConfigureAwait(false);
            foreach (var wheel in platform.Wheels)
                ok &= await CheckAsync(wheel, [platform.WheelLibraryPattern], 1, temp, ct).ConfigureAwait(false);
            return ok;
        }
        finally
        {
            Delete(temp);
        }
    }

    private async Task<bool> CheckAsync(GpuPackDownload download, IReadOnlyList<string> patterns, int needed, string temp,
        CancellationToken ct)
    {
        var file = Path.Combine(temp, download.Name);
        var scratch = Path.Combine(temp, download.Name + "-libraries");
        try
        {
            if (!await _downloader.DownloadAsync(download.Url, download.Sha256, file, ct).ConfigureAwait(false))
            {
                _console.Warn($"{download.Name}: download or checksum failed ({download.Url})");
                return false;
            }

            int count;
            try
            {
                count = _zip.ExtractFlat(file, patterns, scratch);
            }
            catch (InvalidDataException e)
            {
                _console.Warn($"{download.Name}: not a valid zip: {e.Message}");
                return false;
            }

            if (count < needed)
            {
                _console.Warn($"{download.Name}: {count} libraries match {string.Join(", ", patterns)}, need {needed}");
                return false;
            }

            _console.Ok($"{download.Name}: ok, {count} libraries");
            return true;
        }
        finally
        {
            if (File.Exists(file)) File.Delete(file);
            Delete(scratch);
        }
    }

    private void Delete(string path)
    {
        try
        {
            if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
