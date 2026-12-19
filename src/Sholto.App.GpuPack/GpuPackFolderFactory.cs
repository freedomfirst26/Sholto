namespace Sholto.App.GpuPack;

public sealed class GpuPackFolderFactory : IGpuPackFolderFactory
{
    /// <summary>The one variable that moves the pack folder, read by the installer, the stem worker and the beat tracker.</summary>
    public const string FolderVariable = "SHOLTO_GPU_DIR";

    public IGpuPackFolder Create(GpuPackManifest manifest)
    {
        var os = OperatingSystem.IsWindows() ? GpuPackOs.Windows : GpuPackOs.Linux;
        var overrideFolder = Environment.GetEnvironmentVariable(FolderVariable);
        var target = string.IsNullOrEmpty(overrideFolder)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "sholto", "gpu")
            : overrideFolder;
        return new GpuPackFolder(manifest.For(os), target);
    }
}
