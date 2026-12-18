namespace Sholto.StemWorker;

/// <summary>Every tunable of the stem worker. Defaults live here and a test pins them.</summary>
public sealed class StemWorkerOptions
{
    /// <summary>The model's output sub-folder under <c>--out</c>. Pinned: it is the cache layout the app reads
    /// (<c>StemPaths.ModelDir</c>), shared with every stem separated by demucs before.</summary>
    public string ModelDir { get; set; } = "htdemucs";

    /// <summary>The weightless graph shipped under <c>models/</c> beside the executable.</summary>
    public string GraphFileName { get; set; } = "htdemucs_core.onnx";

    /// <summary>The manifest shipped beside the graph: tensor names, shapes and offsets, and the checksums.</summary>
    public string ManifestFileName { get; set; } = "htdemucs_manifest.json";

    /// <summary>The fp32 weights file generated on the user's machine from Meta's checkpoint. It is the file the
    /// graph's external data refers to, so the name is fixed by the shipped graph.</summary>
    public string WeightsFileName { get; set; } = "htdemucs_core.weights";

    /// <summary>Meta's original htdemucs checkpoint. Downloaded on first use on the user's machine and never hosted
    /// or bundled by Sholto: the weights' licence does not allow redistribution.</summary>
    public string SourceUrl { get; set; } = "https://dl.fbaipublicfiles.com/demucs/hybrid_transformer/955717e8-8726e21a.th";

    /// <summary>The user-data sub-folder holding the generated weights (<c>&lt;userData&gt;/models/htdemucs</c>).</summary>
    public string ModelFolderName { get; set; } = "htdemucs";

    /// <summary>Threads for ONNX Runtime on CPU and for the host-side FFT work. The same cap the app gives every
    /// analysis child (<c>BackgroundWorkOptions.ThreadsPerTool</c>); <c>OMP_NUM_THREADS</c> or <c>--threads</c> override it.</summary>
    public int CpuThreads { get; set; } = 4;

    /// <summary>Demucs's random shift (0 to 0.5 s) fixed, so stems are reproducible: 0.25 s at 44.1 kHz.</summary>
    public int ShiftOffset { get; set; } = 11025;

    /// <summary>Segments in flight between the pipeline stages (prepare, network, inverse transform).</summary>
    public int PipelineDepth { get; set; } = 3;

    /// <summary>The ffmpeg that decodes the input to 44.1 kHz stereo floats. Found on PATH.</summary>
    public string FfmpegPath { get; set; } = "ffmpeg";

    /// <summary>How long the one-off checkpoint download may take.</summary>
    public TimeSpan DownloadTimeout { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>Length of the generated clip the self-test separates.</summary>
    public TimeSpan SelfTestLength { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>Overrides the GPU pack folder when set (an environment variable name, read once at start).</summary>
    public string GpuPackVariable { get; set; } = "SHOLTO_GPU_PACK";
}
