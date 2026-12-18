using Microsoft.Extensions.Options;
using Sholto.Data;

namespace Sholto.App.SystemResources;

/// <summary>Samples on a background timer (a thread-pool thread: never the audio thread, never the UI thread), keeps
/// the last few readings, and posts a <see cref="ResourcesChanged"/> onto the app thread when the averaged,
/// rounded picture changes. The bus is single-threaded, so only the post crosses threads.</summary>
public sealed class ResourceMonitor : IResourceMonitor
{
    private readonly IResourceSampler _sampler;
    private readonly IResourceLevelClassifier _classifier;
    private readonly IEventPublisher _publisher;
    private readonly IAppThread _appThread;
    private readonly TimeProvider _time;
    private readonly ResourceOptions _options;
    private readonly Queue<ResourceSample> _window = new();
    private readonly object _gate = new();
    private ITimer? _timer;
    private ResourcesChanged? _last;

    public ResourceMonitor(IResourceSampler sampler, IResourceLevelClassifier classifier, IEventPublisher publisher,
        IAppThread appThread, TimeProvider time, IOptions<ResourceOptions> options)
    {
        _sampler = sampler;
        _classifier = classifier;
        _publisher = publisher;
        _appThread = appThread;
        _time = time;
        _options = options.Value;
    }

    public void Start()
    {
        if (_timer is not null) return;
        // The first tick primes the CPU delta (no reading), so the dot appears one interval after start.
        _timer = _time.CreateTimer(_ => Tick(), null, _options.SampleInterval, _options.SampleInterval);
    }

    public void Dispose() => _timer?.Dispose();

    private void Tick()
    {        ResourcesChanged next;
        lock (_gate)
        {
            if (_sampler.Sample() is not { } sample) return;
            _window.Enqueue(sample);
            while (_window.Count > Math.Max(1, _options.AverageSamples)) _window.Dequeue();
            double cpu = _window.Average(s => s.CpuPercent);
            double mem = _window.Average(s => s.MemoryUsedPercent);
            next = new ResourcesChanged(_classifier.Classify(cpu, mem), (int)Math.Round(cpu), (int)Math.Round(mem));
            if (_last == next) return;
            _last = next;
        }
        _appThread.Post(() => _publisher.Publish(next));
    }
}
