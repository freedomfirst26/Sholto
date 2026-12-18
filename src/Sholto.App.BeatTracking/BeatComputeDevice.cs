namespace Sholto.App.BeatTracking;

/// <summary>Where the beat network runs.</summary>
public enum BeatComputeDevice
{
    /// <summary>The graphics card when the GPU pack loads, else the processor.</summary>
    Auto,

    /// <summary>The C# network on the processor only.</summary>
    Cpu,

    /// <summary>ONNX Runtime CUDA; falls back to the processor when it cannot load.</summary>
    Cuda,
}
