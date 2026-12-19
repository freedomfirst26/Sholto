namespace Sholto.App.GpuPack.Tests;

public sealed class GpuPackFolderTests : IDisposable
{
    private readonly GpuPackManifest _manifest = new GpuPackManifestFactory().Create(new GpuPackManifestResource().Read());
    private readonly string _root = Directory.CreateTempSubdirectory("sholto-gpu-pack-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void No_provider_means_not_installed()
    {
        File.WriteAllText(Path.Combine(_root, "libonnxruntime.so"), "");
        var folder = new GpuPackFolder(_manifest.Linux, _root);

        Assert.Equal(_root, folder.Target);
        Assert.Null(folder.Folder);
        Assert.Null(folder.CoreLibrary);
        Assert.Empty(folder.RuntimeLibraries);
    }

    [Fact]
    public void A_missing_folder_is_not_installed()
    {
        var folder = new GpuPackFolder(_manifest.Linux, Path.Combine(_root, "absent"));

        Assert.Null(folder.Folder);
        Assert.Null(folder.InstalledId);
    }

    [Theory]
    [InlineData(GpuPackOs.Linux,
        new[] { "libcudnn.so.9", "libcurand.so.10", "libcufft.so.12", "libcublas.so.13", "libcublasLt.so.13", "libnvJitLink.so.13", "libcudart.so.13" })]
    [InlineData(GpuPackOs.Windows,
        new[] { "cudnn64_9.dll", "curand64_10.dll", "cufft64_12.dll", "cublas64_13.dll", "cublasLt64_13.dll", "nvJitLink_130_0.dll", "cudart64_13.dll" })]
    public void With_the_provider_it_finds_the_core_and_the_libraries_in_load_order(GpuPackOs os, string[] libraries)
    {
        var platform = _manifest.For(os);
        File.WriteAllText(Path.Combine(_root, platform.ProviderLibrary), "");
        File.WriteAllText(Path.Combine(_root, platform.CoreLibrary), "");
        foreach (var library in libraries) File.WriteAllText(Path.Combine(_root, library), "");
        var folder = new GpuPackFolder(platform, _root);

        Assert.Equal(_root, folder.Folder);
        Assert.Equal(Path.Combine(_root, platform.CoreLibrary), folder.CoreLibrary);
        Assert.Equal(libraries.Reverse().Select(l => Path.Combine(_root, l)), folder.RuntimeLibraries);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    [InlineData("")]
    public void An_old_script_marker_reads_as_installed(string ending)
    {
        File.WriteAllText(Path.Combine(_root, "PACK-ID"), _manifest.Id + ending);

        Assert.Equal(_manifest.Id, new GpuPackFolder(_manifest.Linux, _root).InstalledId);
    }

    [Fact]
    public void No_marker_means_no_installed_id()
    {
        Assert.Null(new GpuPackFolder(_manifest.Windows, _root).InstalledId);
    }
}
