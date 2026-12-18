using Microsoft.Extensions.Options;

using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.BeatTracking.Frontend;
using Sholto.App.BeatTracking.Gpu;
using Sholto.App.BeatTracking.Kernels;
using Sholto.App.BeatTracking.Logging;
using Sholto.App.BeatTracking.Model;
using Sholto.App.BeatTracking.Tracking;
using Sholto.App.BeatTracking.Weights;

namespace Sholto.App.BeatTracking;

/// <summary>The one place the beat tracker's object graph is built, shared by the app and the Bench tool. The
/// model file is looked up in <c>&lt;app folder&gt;/models</c>, then in the user data folder
/// (<c>~/.local/share/sholto</c> on Linux, <c>%LOCALAPPDATA%\sholto</c> on Windows).</summary>
public sealed class BeatAnalyzerFactory(HttpClient http) : IBeatAnalyzerFactory
{
    private readonly HttpClient _http = http;

    public BeatTrackingStack Create(IOptions<BeatTrackerOptions> options, IDetectedBeatsFactory detected, IBatchRunContext batch, IBackgroundWork background)
    {
        var math = new VectorMath();
        var locator = new BeatModelLocator(options, AppContext.BaseDirectory,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "sholto"));
        var networks = new BeatNetworkFactory(new Gemm(), math, new AttentionKernel(math), new RotaryTableFactory());
        var log = new ConsoleBeatLog();
        // The GPU pack folder is the one the stems worker uses (SHOLTO_GPU_DIR overrides it).
        var pack = new BeatGpuPack(Environment.GetEnvironmentVariable("SHOLTO_GPU_DIR"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "sholto", "gpu"));
        var gpu = new GpuBeatNetworkFactory(new OnnxRuntimeActivator(pack), options, log, AppContext.BaseDirectory);
        var loader = new BeatNetworkLoader(
            locator, new BeatModelDownloader(_http), new BeatModelFileReader(),
            new BeatModelWeightsFactory(new PackedLinearFactory()), networks, gpu, log, options);
        var analyzer = new NeuralBeatAnalyzer(
            loader, new ResamplerFactory(), new LogMelSpectrogram(new RealFft(), new MelFilterBankFactory()),
            new WindowedInference(), new PeakPicker(), new DownbeatSnapper(), detected,
            new BeatRunOptionsFactory(options), batch, background, options);
        return new BeatTrackingStack(analyzer, locator);
    }
}
