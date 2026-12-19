using Sholto.App.GpuPack;
using Sholto.App.Setup.Archives;
using Sholto.App.Setup.Gpu;
using Sholto.App.Setup.Tests.Fakes;

namespace Sholto.App.Setup.Tests.Gpu;

/// <summary>The pins check against the real pins, a downloader that serves zips built here, and the real extractor.</summary>
public sealed class GpuPinCheckerTests
{
    private readonly GpuPackManifest _manifest =
        new GpuPackManifestFactory().Create(new GpuPackManifestResource().Read());
    private readonly ScriptedDownloader _downloader = new();
    private readonly RecordingConsole _console = new();

    private GpuPinChecker Checker() =>
        new(_manifest, _downloader, new ZipEntryExtractor(new GlobRegexFactory()), _console);

    private void ServeAll(GpuPackOs os)
    {
        var platform = _manifest.For(os);
        _downloader.Serve(platform.OnnxRuntime.Url, [.. platform.OnnxRuntimeEntries.Select(e => (e, "ort"))]);
        foreach (var wheel in platform.Wheels)
        {
            var library = os == GpuPackOs.Windows ? $"nvidia/cu13/bin/x86_64/{wheel.Name}.dll" : $"nvidia/cu13/lib/lib{wheel.Name}.so.13";
            var second = os == GpuPackOs.Windows ? $"nvidia/cu13/bin/{wheel.Name}-2.dll" : $"nvidia/cu13/lib/lib{wheel.Name}-2.so.13";
            _downloader.Serve(wheel.Url, (library, "lib"), (second, "lib"), ("nvidia/cu13/include/x.h", "header"));
        }
    }

    private void AssertNothingLeft()
    {
        Assert.NotEmpty(_downloader.Destinations);
        Assert.All(_downloader.Destinations, d =>
        {
            Assert.False(File.Exists(d));
            Assert.False(Directory.Exists(Path.GetDirectoryName(d)));
        });
    }

    [Theory]
    [InlineData(GpuPackOs.Linux)]
    [InlineData(GpuPackOs.Windows)]
    public async Task Every_file_matching_passes_with_one_ok_line_per_file(GpuPackOs os)
    {
        ServeAll(os);
        var platform = _manifest.For(os);

        Assert.True(await Checker().CheckAsync(os, CancellationToken.None));

        var expected = new[] { $"ok: {platform.OnnxRuntime.Name}: ok, 3 libraries" }
            .Concat(platform.Wheels.Select(w => $"ok: {w.Name}: ok, 2 libraries"));
        Assert.Equal(expected, _console.Lines.Where(l => l.StartsWith("ok: ", StringComparison.Ordinal)));
        Assert.DoesNotContain(_console.Lines, l => l.StartsWith("warn: ", StringComparison.Ordinal));
        AssertNothingLeft();
    }

    [Fact]
    public async Task One_mismatch_fails_and_names_the_file_but_checks_the_rest()
    {
        ServeAll(GpuPackOs.Linux);
        var cublas = _manifest.Linux.Wheels[2];
        _downloader.Fail(cublas.Url);

        Assert.False(await Checker().CheckAsync(GpuPackOs.Linux, CancellationToken.None));

        Assert.Contains(_console.Lines, l => l.StartsWith($"warn: {cublas.Name}: ", StringComparison.Ordinal));
        Assert.Equal(1 + _manifest.Linux.Wheels.Count, _downloader.Destinations.Count);
        Assert.Equal(_manifest.Linux.Wheels.Count, _console.Lines.Count(l => l.StartsWith("ok: ", StringComparison.Ordinal)));
        AssertNothingLeft();
    }

    [Fact]
    public async Task A_wheel_with_no_matching_library_fails()
    {
        ServeAll(GpuPackOs.Windows);
        var cudnn = _manifest.Windows.Wheels[^1];
        _downloader.Serve(cudnn.Url, ("nvidia/cudnn/lib/cudnn64_9.dll", "in the wrong folder"));

        Assert.False(await Checker().CheckAsync(GpuPackOs.Windows, CancellationToken.None));

        Assert.Contains($"warn: {cudnn.Name}: 0 libraries match {_manifest.Windows.WheelLibraryPattern}, need 1", _console.Lines);
        AssertNothingLeft();
    }

    [Fact]
    public async Task A_nupkg_missing_an_entry_fails()
    {
        ServeAll(GpuPackOs.Linux);
        _downloader.Serve(_manifest.Linux.OnnxRuntime.Url, (_manifest.Linux.OnnxRuntimeEntries[0], "core only"));

        Assert.False(await Checker().CheckAsync(GpuPackOs.Linux, CancellationToken.None));

        Assert.Contains(_console.Lines, l => l.StartsWith($"warn: {_manifest.Linux.OnnxRuntime.Name}: 1 libraries", StringComparison.Ordinal));
        AssertNothingLeft();
    }
}
