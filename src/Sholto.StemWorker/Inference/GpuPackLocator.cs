namespace Sholto.StemWorker.Inference;

public sealed class GpuPackLocator(string? overrideFolder, string defaultFolder) : IGpuPackLocator
{
    // Load order: each library only needs ones earlier in the list.
    private readonly string[] _linux =
        ["libcudart.so.*", "libnvJitLink.so.*", "libcublasLt.so.*", "libcublas.so.*", "libcufft.so.*", "libcurand.so.*", "libcudnn.so.*"];
    private readonly string[] _windows =
        ["cudart64_*.dll", "nvJitLink_*.dll", "cublasLt64_*.dll", "cublas64_*.dll", "cufft64_*.dll", "curand64_*.dll", "cudnn64_*.dll"];

    private readonly string _folder = string.IsNullOrEmpty(overrideFolder) ? defaultFolder : overrideFolder;

    public string? Folder => Directory.Exists(_folder) && File.Exists(Path.Combine(_folder, ProviderName)) ? _folder : null;

    public string? CoreLibrary
    {
        get
        {
            var path = Folder is null ? null : Path.Combine(Folder, CoreName);
            return path is not null && File.Exists(path) ? path : null;
        }
    }

    public IReadOnlyList<string> RuntimeLibraries
    {
        get
        {
            if (Folder is null) return [];
            var found = new List<string>();
            foreach (var pattern in OperatingSystem.IsWindows() ? _windows : _linux)
                found.AddRange(Directory.GetFiles(Folder, pattern).OrderBy(p => p, StringComparer.Ordinal).Take(1));
            return found;
        }
    }

    private string ProviderName => OperatingSystem.IsWindows() ? "onnxruntime_providers_cuda.dll" : "libonnxruntime_providers_cuda.so";

    private string CoreName => OperatingSystem.IsWindows() ? "onnxruntime.dll" : "libonnxruntime.so";
}
