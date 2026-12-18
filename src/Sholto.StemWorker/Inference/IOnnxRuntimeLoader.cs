namespace Sholto.StemWorker.Inference;

public interface IOnnxRuntimeLoader
{
    /// <summary>Chooses the ONNX Runtime core library before its first use: the GPU pack's when installed (the CUDA provider is
    /// loaded from the core library's own folder), else the one beside the executable. Safe to call repeatedly.</summary>
    void Prepare();
}
