using System.Runtime.InteropServices;
using Microsoft.ML.OnnxRuntime;

namespace Sholto.StemWorker.Inference;

public sealed class OnnxRuntimeLoader(IGpuPackLocator pack) : IOnnxRuntimeLoader
{
    private readonly IGpuPackLocator _pack = pack;
    private bool _prepared;

    public void Prepare()
    {
        if (_prepared) return;
        _prepared = true;
        var core = _pack.CoreLibrary;
        if (core is null) return;
        // ONNX Runtime registers its own resolver unless told not to, and an assembly takes only one.
        OrtEnv.DisableDllImportResolver = true;
        NativeLibrary.SetDllImportResolver(typeof(OrtEnv).Assembly, (name, assembly, path) => Resolve(name, core));
    }

    private IntPtr Resolve(string name, string core) =>
        name == "onnxruntime" && NativeLibrary.TryLoad(core, out var handle) ? handle : IntPtr.Zero;
}
