using Sholto.App.GpuPack;
using Sholto.App.Setup.Archives;
using Sholto.App.Setup.Downloads;
using Sholto.App.Setup.Output;

namespace Sholto.App.Setup.Gpu;

/// <summary>The real <see cref="IGpuPackInstaller"/>: the old scripts' <c>install_gpu_pack</c>, on both OSes.
/// Downloads the pinned nupkg and wheels into folders beside the pack's target (same volume, so the final step is a
/// rename), takes the ONNX Runtime entries and the wheels' libraries flat into a stage, writes <c>PACK-ID</c> and swaps
/// the stage in. A nupkg missing an entry or a wheel yielding no library fails the install, so a <c>PACK-ID</c> is never
/// written over a pack without its libraries. On any failure the old pack is untouched, and nothing is left behind.</summary>
public sealed class GpuPackInstaller(
    GpuPackManifest manifest,
    GpuPackPlatform platform,
    IGpuPackFolder folder,
    IGpuDriverProbe driver,
    IVerifiedDownloader downloader,
    IZipEntryExtractor zip,
    ISetupConsole console) : IGpuPackInstaller
{
    private const string MarkerFileName = "PACK-ID";
    private const string DownloadPrefix = "gpu-download-";
    private const string StagePrefix = "gpu-stage-";
    private const string OldPrefix = "gpu-old-";

    private readonly GpuPackManifest _manifest = manifest;
    private readonly GpuPackPlatform _platform = platform;
    private readonly IGpuPackFolder _folder = folder;
    private readonly IGpuDriverProbe _driver = driver;
    private readonly IVerifiedDownloader _downloader = downloader;
    private readonly IZipEntryExtractor _zip = zip;
    private readonly ISetupConsole _console = console;

    public async Task<GpuPackOutcome> InstallAsync(bool skip, CancellationToken ct)
    {
        if (skip)
        {
            _console.Info("GPU pack skipped (--no-gpu)");
            return GpuPackOutcome.Skipped;
        }

        var version = _driver.MajorVersion();
        if (version is null)
        {
            _console.Info("No NVIDIA GPU driver found — stems will be separated on the CPU (the GPU pack is optional).");
            return GpuPackOutcome.Skipped;
        }
        if (version < _manifest.MinDriverMajor)
        {
            _console.Info($"NVIDIA driver {version} is older than {_manifest.MinDriverMajor} (CUDA 13) — stems will be separated on the CPU.");
            return GpuPackOutcome.Skipped;
        }

        var target = Path.GetFullPath(_folder.Target);
        if (_folder.InstalledId == _manifest.Id)
        {
            _console.Ok($"GPU pack already installed ({target})");
            return GpuPackOutcome.AlreadyInstalled;
        }

        _console.Info("Installing the GPU pack (about 2 GB: ONNX Runtime CUDA provider, CUDA 13 and cuDNN 9, fetched from NVIDIA's and Microsoft's own feeds)...");
        var parent = Path.GetDirectoryName(target) ?? target;
        var unique = Guid.NewGuid().ToString("N");
        var downloads = Path.Combine(parent, DownloadPrefix + unique);
        var stage = Path.Combine(parent, StagePrefix + unique);
        try
        {
            Directory.CreateDirectory(downloads);
            Directory.CreateDirectory(stage);

            if (!await FetchOnnxRuntimeAsync(downloads, stage, ct).ConfigureAwait(false))
                return Failed(_platform.OnnxRuntime.Name);

            foreach (var wheel in _platform.Wheels)
            {
                _console.Info(wheel.Name);
                if (!await FetchWheelAsync(wheel, downloads, stage, ct).ConfigureAwait(false)) return Failed(wheel.Name);
            }

            await File.WriteAllTextAsync(Path.Combine(stage, MarkerFileName), _manifest.Id + "\n", ct).ConfigureAwait(false);
            if (!SwapIn(stage, target, Path.Combine(parent, OldPrefix + unique))) return Failed(target);

            _console.Ok($"GPU pack installed at {target}");
            return GpuPackOutcome.Installed;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Failed(e.Message);
        }
        finally
        {
            Delete(downloads);
            Delete(stage);
        }
    }

    public string Status()
    {
        var version = _driver.MajorVersion();
        if (version is null) return "no NVIDIA GPU driver";
        if (version < _manifest.MinDriverMajor) return $"NVIDIA driver {version} is older than {_manifest.MinDriverMajor}";
        return _folder.InstalledId == _manifest.Id ? $"GPU pack installed ({_manifest.Id})" : "GPU pack not installed";
    }

    private async Task<bool> FetchOnnxRuntimeAsync(string downloads, string stage, CancellationToken ct)
    {
        var nupkg = _platform.OnnxRuntime;
        var file = Path.Combine(downloads, nupkg.Name + ".nupkg");
        if (!await _downloader.DownloadAsync(nupkg.Url, nupkg.Sha256, file, ct).ConfigureAwait(false)) return false;
        if (!TryExtract(file, _platform.OnnxRuntimeEntries, stage, out _)) return false;
        File.Delete(file);
        return _platform.OnnxRuntimeEntries.All(entry => File.Exists(Path.Combine(stage, Path.GetFileName(entry))));
    }

    private async Task<bool> FetchWheelAsync(GpuPackDownload wheel, string downloads, string stage, CancellationToken ct)
    {
        var file = Path.Combine(downloads, wheel.Name + ".whl");
        if (!await _downloader.DownloadAsync(wheel.Url, wheel.Sha256, file, ct).ConfigureAwait(false)) return false;
        if (!TryExtract(file, [_platform.WheelLibraryPattern], stage, out var written)) return false;
        File.Delete(file);
        if (written > 0) return true;

        _console.Warn($"{wheel.Name}: no library matches {_platform.WheelLibraryPattern}");
        return false;
    }

    private bool TryExtract(string archive, IReadOnlyList<string> patterns, string stage, out int written)
    {
        try
        {
            written = _zip.ExtractFlat(archive, patterns, stage);
            return true;
        }
        catch (InvalidDataException e)
        {
            _console.Warn($"{Path.GetFileName(archive)} is not a valid zip: {e.Message}");
            written = 0;
            return false;
        }
    }

    /// <summary>Moves the old pack aside, the stage in, then deletes the old pack. If the stage cannot be moved in, the
    /// old pack goes back, so a failure never leaves the target half-replaced.</summary>
    private bool SwapIn(string stage, string target, string aside)
    {
        var hadOld = Directory.Exists(target);
        if (hadOld) Directory.Move(target, aside);
        try
        {
            Directory.Move(stage, target);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            if (hadOld) Directory.Move(aside, target);
            return false;
        }
        if (hadOld) Delete(aside);
        return true;
    }

    private GpuPackOutcome Failed(string name)
    {
        _console.Warn($"GPU pack: {name} failed — stems stay on the CPU");
        return GpuPackOutcome.Failed;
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
