using Microsoft.Extensions.Options;

using Sholto.App.BeatTracking.Gpu;
using Sholto.App.BeatTracking.Logging;
using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Weights;

public sealed class BeatNetworkLoader(
    IBeatModelLocator locator, IBeatModelDownloader downloader, IBeatModelFileReader reader,
    IBeatModelWeightsFactory weights, IBeatNetworkFactory networks, IGpuBeatNetworkFactory gpu, IBeatLog log,
    IOptions<BeatTrackerOptions> options) : IBeatNetworkLoader
{
    private readonly IBeatModelLocator _locator = locator;
    private readonly IBeatModelDownloader _downloader = downloader;
    private readonly IBeatModelFileReader _reader = reader;
    private readonly IBeatModelWeightsFactory _weights = weights;
    private readonly IBeatNetworkFactory _networks = networks;
    private readonly IGpuBeatNetworkFactory _gpu = gpu;
    private readonly IBeatLog _log = log;
    private readonly BeatTrackerOptions _options = options.Value;
    private readonly object _gate = new();
    private IBeatNetwork? _network;

    public BeatComputeDevice ActiveDevice
    {
        get { lock (_gate) return _network is FallbackBeatNetwork gpuNetwork ? gpuNetwork.ActiveDevice : BeatComputeDevice.Cpu; }
    }

    public string DeviceLabel => ActiveDevice == BeatComputeDevice.Cuda ? "Beats: GPU (CUDA)" : "Beats: CPU";

    public IBeatNetwork Load(CancellationToken ct)
    {
        lock (_gate)
        {
            if (_network is not null) return _network;
            var path = _locator.Find();
            if (path is null)
            {
                _downloader.Download(_options.ModelUrl, _locator.DownloadPath, _options.ModelSha256, ct);
                path = _locator.DownloadPath;
            }
            var onGpu = _options.Device == BeatComputeDevice.Cpu ? null : _gpu.Create(path);
            _network = onGpu is null ? BuildCpu(path) : new FallbackBeatNetwork(onGpu, () => BuildCpu(path), _log);
            return _network;
        }
    }

    private IBeatNetwork BuildCpu(string path) => _networks.Create(_weights.Create(_reader.Read(path), _options.ModelSha256));
}
