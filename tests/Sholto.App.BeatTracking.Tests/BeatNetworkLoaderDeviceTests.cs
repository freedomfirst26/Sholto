using Microsoft.Extensions.Options;

using Sholto.App.BeatTracking.Gpu;
using Sholto.App.BeatTracking.Logging;
using Sholto.App.BeatTracking.Model;
using Sholto.App.BeatTracking.Weights;

namespace Sholto.App.BeatTracking.Tests;

public sealed class BeatNetworkLoaderDeviceTests
{
    private sealed class FixedLocator : IBeatModelLocator
    {
        public string? Find() => "/models/beat-this-final0.sbm";
        public string DownloadPath => "/models/beat-this-final0.sbm";
    }

    private sealed class NoDownload : IBeatModelDownloader
    {
        public void Download(string url, string destination, string expectedSha256, CancellationToken ct) => throw new InvalidOperationException();
    }

    private sealed class EmptyReader : IBeatModelFileReader
    {
        public byte[] Read(string path) => [];
    }

    private sealed class NullWeights : IBeatModelWeightsFactory
    {
        public BeatModelWeights Create(byte[] file, string expectedSha256) => null!;
    }

    private sealed class MarkerNetwork : IBeatNetwork
    {
        public int MaxFrames => 1500;
        public BeatLogits Forward(float[] spectrogram, int frames, ParallelOptions options) => new([], []);
        public void TrimMemory() { }
    }

    private sealed class FakeNetworks : IBeatNetworkFactory
    {
        public readonly MarkerNetwork Cpu = new();
        public IBeatNetwork Create(BeatModelWeights weights) => Cpu;
    }

    private sealed class FakeGpu(IBeatNetwork? result) : IGpuBeatNetworkFactory
    {
        public int Calls;
        public IBeatNetwork? Create(string weightsPath)
        {
            Calls++;
            return result;
        }
    }

    private sealed class SilentLog : IBeatLog
    {
        public void Info(string message) { }
    }

    private static (BeatNetworkLoader Loader, FakeNetworks Networks, FakeGpu Gpu) Build(BeatComputeDevice device, IBeatNetwork? gpuResult)
    {
        var networks = new FakeNetworks();
        var gpu = new FakeGpu(gpuResult);
        var loader = new BeatNetworkLoader(new FixedLocator(), new NoDownload(), new EmptyReader(), new NullWeights(), networks, gpu,
            new SilentLog(), Options.Create(new BeatTrackerOptions { Device = device }));
        return (Loader: loader, Networks: networks, Gpu: gpu);
    }

    [Fact]
    public void Device_Cpu_never_asks_for_the_gpu_network()
    {
        var (loader, networks, gpu) = Build(BeatComputeDevice.Cpu, new MarkerNetwork());

        Assert.Same(networks.Cpu, loader.Load(CancellationToken.None));
        Assert.Equal(0, gpu.Calls);
        Assert.Equal("Beats: CPU", loader.DeviceLabel);
    }

    [Fact]
    public void A_null_gpu_network_means_the_csharp_network()
    {
        var (loader, networks, gpu) = Build(BeatComputeDevice.Auto, null);

        Assert.Same(networks.Cpu, loader.Load(CancellationToken.None));
        Assert.Equal(1, gpu.Calls);
        Assert.Equal(BeatComputeDevice.Cpu, loader.ActiveDevice);
    }

    [Fact]
    public void A_gpu_network_is_wrapped_so_it_can_fall_back_and_reported_as_cuda()
    {
        var (loader, _, _) = Build(BeatComputeDevice.Auto, new MarkerNetwork());

        Assert.IsType<FallbackBeatNetwork>(loader.Load(CancellationToken.None));
        Assert.Equal(BeatComputeDevice.Cuda, loader.ActiveDevice);
        Assert.Equal("Beats: GPU (CUDA)", loader.DeviceLabel);
    }
}
