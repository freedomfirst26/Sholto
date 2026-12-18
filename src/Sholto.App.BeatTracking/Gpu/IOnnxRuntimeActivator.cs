namespace Sholto.App.BeatTracking.Gpu;

public interface IOnnxRuntimeActivator
{
    /// <summary>Once per process: points ONNX Runtime's managed assembly at the GPU pack's core library and loads the CUDA
    /// libraries. Returns false when the pack is absent. No ONNX Runtime type may be touched before this has returned true.</summary>
    bool Activate();
}
