namespace Sholto.StemWorker.Inference;

public interface IStemSessionFactory
{
    /// <summary>True when the GPU pack is installed and ONNX Runtime accepts its CUDA provider.</summary>
    bool CudaAvailable();

    /// <summary>Loads the graph on the device the preference and the machine allow; CUDA failures fall back to the CPU.</summary>
    IStemNetwork Create(string graphPath, StemDevicePreference preference);
}
