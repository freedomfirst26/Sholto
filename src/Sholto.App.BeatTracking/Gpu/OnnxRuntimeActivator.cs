using System.Runtime.InteropServices;
using Sholto.App.GpuPack;

namespace Sholto.App.BeatTracking.Gpu;

public sealed class OnnxRuntimeActivator(IGpuPackFolder pack) : IOnnxRuntimeActivator
{
    private readonly IGpuPackFolder _pack = pack;
    private readonly object _gate = new();
    private bool? _active;

    public bool Activate()
    {
        lock (_gate) return _active ??= Prepare();
    }

    private bool Prepare()
    {
        var core = _pack.CoreLibrary;
        if (core is null) return false;
        foreach (var library in _pack.RuntimeLibraries) NativeLibrary.TryLoad(library, out _);
        return Redirect(core);
    }

    // The ONNX Runtime types are named only in this method, so nothing of them is touched while the pack is absent.
    // OrtEnv.DisableDllImportResolver and NativeLibrary.SetDllImportResolver are framework statics we call (forced), as the stems worker does.
    private bool Redirect(string core)
    {
        // ONNX Runtime registers its own resolver unless told not to, and an assembly takes only one.
        Microsoft.ML.OnnxRuntime.OrtEnv.DisableDllImportResolver = true;
        NativeLibrary.SetDllImportResolver(typeof(Microsoft.ML.OnnxRuntime.OrtEnv).Assembly,
            (name, assembly, path) => name == "onnxruntime" && NativeLibrary.TryLoad(core, out var handle) ? handle : IntPtr.Zero);
        return true;
    }
}
