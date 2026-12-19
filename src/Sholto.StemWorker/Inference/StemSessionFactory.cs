using System.Runtime.InteropServices;
using Microsoft.ML.OnnxRuntime;
using Sholto.App.GpuPack;

namespace Sholto.StemWorker.Inference;

/// <summary>One graph for both devices: with the GPU pack present and loadable the CUDA provider is appended, and any
/// <see cref="OnnxRuntimeException"/> from that means the CPU provider instead.</summary>
public sealed class StemSessionFactory(StemWorkerOptions options, IGpuPackFolder pack, IOnnxRuntimeLoader loader) : IStemSessionFactory
{
    private readonly StemWorkerOptions _options = options;
    private readonly IGpuPackFolder _pack = pack;
    private readonly IOnnxRuntimeLoader _loader = loader;

    public bool CudaAvailable()
    {
        _loader.Prepare();
        using var probe = new SessionOptions();
        return TryAppendCuda(probe);
    }

    public IStemNetwork Create(string graphPath, StemDevicePreference preference)
    {
        _loader.Prepare();
        OrtEnv.Instance().EnvLogLevel = OrtLoggingLevel.ORT_LOGGING_LEVEL_ERROR;
        if (preference != StemDevicePreference.Cpu)
        {
            var cuda = NewOptions();
            if (TryAppendCuda(cuda))
            {
                try { return new OnnxStemNetwork(new InferenceSession(graphPath, cuda), StemComputeDevice.Cuda); }
                catch (OnnxRuntimeException ex) { Console.Error.WriteLine($"CUDA unavailable, using the CPU: {ex.Message}"); }
                finally { cuda.Dispose(); }
            }
            else cuda.Dispose();
        }
        var cpu = NewOptions();
        return new OnnxStemNetwork(new InferenceSession(graphPath, cpu), StemComputeDevice.Cpu);
    }

    private SessionOptions NewOptions() => new()
    {
        GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
        IntraOpNumThreads = Math.Max(1, _options.CpuThreads),
        LogSeverityLevel = OrtLoggingLevel.ORT_LOGGING_LEVEL_ERROR,
    };

    private bool TryAppendCuda(SessionOptions sessionOptions)
    {
        if (_pack.Folder is null) return false;
        foreach (var library in _pack.RuntimeLibraries) NativeLibrary.TryLoad(library, out _);
        try
        {
            using var cuda = new OrtCUDAProviderOptions();
            cuda.UpdateOptions(new Dictionary<string, string> { ["cudnn_conv_algo_search"] = "EXHAUSTIVE" });
            sessionOptions.AppendExecutionProvider_CUDA(cuda);
            return true;
        }
        catch (OnnxRuntimeException ex)
        {
            Console.Error.WriteLine($"CUDA provider not usable: {ex.Message}");
            return false;
        }
    }
}
