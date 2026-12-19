using Sholto.App.GpuPack;
using Sholto.StemWorker.Dsp;
using Sholto.StemWorker.Dsp.Kernels;
using Sholto.StemWorker.Inference;
using Sholto.StemWorker.Input;
using Sholto.StemWorker.Output;
using Sholto.StemWorker.Separation;
using Sholto.StemWorker.Weights;

namespace Sholto.StemWorker.Cli;

/// <summary>The composition root of the worker: wires every collaborator once.</summary>
public sealed class StemWorkerCliFactory : IStemWorkerCliFactory
{
    public IStemWorkerCli Create()
    {
        var options = new StemWorkerOptions();
        var userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "sholto");
        var locator = new StemModelLocator(options, AppContext.BaseDirectory, userData);
        var http = new HttpClient { Timeout = options.DownloadTimeout };
        var model = new StemModelPreparer(options, locator, new StemManifestFactory(), new StemModelDownloader(http), new StemWeightsWriter());
        // The pack folder is the one sholto-setup installs to and the beat tracker reads (SHOLTO_GPU_DIR overrides it).
        var pack = new GpuPackFolderFactory().Create(new GpuPackManifestFactory().Create(new GpuPackManifestResource().Read()));
        var sessions = new StemSessionFactory(options, pack, new OnnxRuntimeLoader(pack));
        var fft = new RealFft(HtdemucsShape.NFft);
        var planner = new SegmentPlanner();
        var separator = new StemSeparator(
            planner, new OverlapAdderFactory(planner), new NormalisationFactory(),
            new Stft(fft, options), new InverseStft(fft, options), options);
        return new StemWorkerCli(
            options, new CliArgumentsFactory(), model, sessions, new FfmpegAudioInputReader(options), separator,
            new StemWavWriter(), new ConsoleSeparationProgress(), new SelfTestSignalFactory());
    }
}
