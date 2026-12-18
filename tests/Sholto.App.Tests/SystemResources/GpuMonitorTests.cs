using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.SystemResources;
using Sholto.Data;

namespace Sholto.App.Tests.SystemResources;

public class GpuMonitorTests
{
    private sealed class FakeSource : IGpuSource
    {
        public GpuReading? Next { get; set; }
        public bool TryRead(out GpuReading reading) { reading = Next ?? default; return Next is not null; }
    }

    private sealed class FakeDevice(StemDevice device) : IStemDevice
    {
        public int Asked { get; private set; }
        public Task<StemDevice> ResolveAsync(CancellationToken ct = default) { Asked++; return Task.FromResult(device); }
    }

    private sealed class ManualTime : TimeProvider
    {
        private sealed class Timer(Action callback) : ITimer
        {
            public void Fire() => callback();
            public bool Change(TimeSpan dueTime, TimeSpan period) => true;
            public void Dispose() { }
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
        private Timer? _timer;
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
            _timer = new Timer(() => callback(state));
        public void Tick() => _timer!.Fire();
    }

    private sealed class Capture : IEventPublisher
    {
        public List<GpuChanged> Events { get; } = [];
        public void Publish<T>(in T e) where T : struct, IEvent { if (e is GpuChanged g) Events.Add(g); }
    }

    private static (GpuMonitor Monitor, ManualTime Time, Capture Out, FakeSource Source, FakeDevice Device) Make(StemDevice device)
    {
        var time = new ManualTime();
        var source = new FakeSource();
        var dev = new FakeDevice(device);
        var cap = new Capture();
        var monitor = new GpuMonitor(source, dev, cap, new ImmediateAppThread(), time, Options.Create(new ResourceOptions()));
        monitor.Start();
        return (monitor, time, cap, source, dev);
    }

    [Fact]
    public void Publishes_a_reading_with_the_stem_device_and_only_when_it_changes()
    {
        var (_, time, cap, source, _) = Make(StemDevice.Cuda);
        source.Next = new GpuReading("RTX", 10, 1000, 8192);
        time.Tick();
        time.Tick();
        source.Next = new GpuReading("RTX", 55, 1000, 8192);
        time.Tick();
        Assert.Equal(2, cap.Events.Count);
        Assert.Equal(55, cap.Events[1].UtilizationPercent);
        Assert.True(cap.Events[1].StemsOnGpu);
    }

    [Fact]
    public void No_gpu_publishes_nothing_and_never_asks_the_stem_probe()
    {
        var (_, time, cap, _, device) = Make(StemDevice.Cuda);
        time.Tick();
        Assert.Empty(cap.Events);
        Assert.Equal(0, device.Asked);
    }
}
