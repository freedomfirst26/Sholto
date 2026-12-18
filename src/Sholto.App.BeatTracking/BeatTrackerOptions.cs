namespace Sholto.App.BeatTracking;

/// <summary>Settings of the built-in beat tracker.</summary>
public sealed class BeatTrackerOptions
{
    /// <summary>File name of the converted Beat This! weights, looked up under <c>models/</c> next to the app and in the user data folder.</summary>
    public string ModelFileName { get; set; } = "beat-this-final0.sbm";

    /// <summary>SHA-256 (hex) of the converted model file (<c>tools/beat-model/convert.py</c> on Beat This! 1.1.0 final0). Empty skips the check.</summary>
    public string ModelSha256 { get; set; } = "a26f6d9bf7c1269062eaafc7b37515f6eae7923e09647a0c991696bdd951cf5e";

    /// <summary>Where the model is downloaded from on first run when it is not already on disk.</summary>
    public string ModelUrl { get; set; } = "https://github.com/freedomfirst26/sholto/releases/download/models-v1/beat-this-final0.sbm";

    /// <summary>Threads for a deck-load run; 0 means cores minus one.</summary>
    public int MaxThreads { get; set; }

    /// <summary>Threads for a whole-library run; 0 means all the idle background scheduler's threads.</summary>
    public int BatchThreads { get; set; }

    /// <summary>Runs allowed at once. One run already uses every core.</summary>
    public int MaxConcurrentRuns { get; set; } = 1;

    /// <summary>Auto uses the graphics card when the GPU pack loads, else the C# network; Cpu forces the C# network.</summary>
    public BeatComputeDevice Device { get; set; } = BeatComputeDevice.Auto;

    /// <summary>Video memory the beat session may use (1 GiB; 512 MiB is too little for the attention buffers).</summary>
    public long GpuMemoryLimitBytes { get; set; } = 1_073_741_824;

    /// <summary>File name of the ONNX graph under <c>models/</c> next to the app (its weights are read from the .sbm file).</summary>
    public string GraphFileName { get; set; } = "beat-this-final0.onnx";
}
