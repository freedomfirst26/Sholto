using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.Data;

namespace Sholto.App.SystemResources;

/// <summary>Samples the GPU on a background timer at the same interval as <see cref="ResourceMonitor"/> (a thread-pool thread:
/// never the audio or UI thread) and posts a <see cref="GpuChanged"/> onto the app thread when a rounded value changes. The
/// stem worker's device probe is asked once, after the first reading, so a machine with no NVIDIA GPU never spawns the probe.</summary>
public sealed class GpuMonitor(IGpuSource source, IStemDevice stemDevice, IEventPublisher publisher, IAppThread appThread,
    TimeProvider time, IOptions<ResourceOptions> options) : IResourceMonitor
{
    private readonly IGpuSource _source = source;
    private readonly IStemDevice _stemDevice = stemDevice;
    private readonly IEventPublisher _publisher = publisher;
    private readonly IAppThread _appThread = appThread;
    private readonly TimeProvider _time = time;
    private readonly ResourceOptions _options = options.Value;
    private ITimer? _timer;
    private GpuChanged? _last;
    private Task? _probe;
    private volatile bool _stemsOnGpu;

    public void Start()
    {
        if (_timer is not null) return;
        _timer = _time.CreateTimer(_ => Tick(), null, _options.SampleInterval, _options.SampleInterval);
    }

    public void Dispose() => _timer?.Dispose();

    private void Tick()
    {
        if (!_source.TryRead(out var reading)) return;
        _probe ??= ProbeStemDevice();
        var next = new GpuChanged(reading.Name, reading.UtilizationPercent, reading.VramUsedMb, reading.VramTotalMb, _stemsOnGpu);
        if (_last == next) return;
        _last = next;
        _appThread.Post(() => _publisher.Publish(next));
    }

    private async Task ProbeStemDevice() => _stemsOnGpu = await _stemDevice.ResolveAsync().ConfigureAwait(false) == StemDevice.Cuda;
}
