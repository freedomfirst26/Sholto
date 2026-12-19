using Microsoft.Extensions.Options;

using Sholto.App.BeatTracking.Model;
using Sholto.App.BeatTracking.Weights;

namespace Sholto.App.BeatTracking.Tests;

public sealed class BeatNetworkLoaderTests
{
    private sealed class MissingLocator : IBeatModelLocator
    {
        public string? Find() => null;
        public string DownloadPath => "/nowhere/beat-this-final0.sbm";
    }

    private sealed class OfflineDownloader : IBeatModelDownloader
    {
        public string? Url;
        public string? Destination;

        public void Download(string url, string destination, string expectedSha256, CancellationToken ct)
        {
            Url = url;
            Destination = destination;
            throw new BeatModelUnavailableException("offline");
        }
    }

    [Fact]
    public void A_missing_model_is_downloaded_from_the_configured_url_and_an_offline_failure_surfaces()
    {
        var downloader = new OfflineDownloader();
        var loader = new BeatNetworkLoader(new MissingLocator(), downloader, new BeatModelFileReader(),
            new BeatModelWeightsFactory(new PackedLinearFactory()), new BeatNetworkFactory(new Kernels.Gemm(), new Kernels.VectorMath(),
                new Kernels.AttentionKernel(new Kernels.VectorMath()), new RotaryTableFactory()),
            new Gpu.GpuBeatNetworkFactory(new Gpu.OnnxRuntimeActivator(new Sholto.App.GpuPack.GpuPackFolder(new Sholto.App.GpuPack.GpuPackManifestFactory().Create(new Sholto.App.GpuPack.GpuPackManifestResource().Read()).Linux, "/nowhere/gpu")), Options.Create(new BeatTrackerOptions()), new Logging.ConsoleBeatLog(), "/nowhere"),
            new Logging.ConsoleBeatLog(), Options.Create(new BeatTrackerOptions()));

        Assert.Throws<BeatModelUnavailableException>(() => loader.Load(CancellationToken.None));

        Assert.Equal(new BeatTrackerOptions().ModelUrl, downloader.Url);
        Assert.Equal("/nowhere/beat-this-final0.sbm", downloader.Destination);
    }
}
