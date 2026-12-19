namespace Sholto.App.GpuPack;

public interface IGpuPackFolderFactory
{
    /// <summary>This OS's pack folder: <c>SHOLTO_GPU_DIR</c> when set, else <c>&lt;LocalApplicationData&gt;/sholto/gpu</c>.</summary>
    IGpuPackFolder Create(GpuPackManifest manifest);
}
