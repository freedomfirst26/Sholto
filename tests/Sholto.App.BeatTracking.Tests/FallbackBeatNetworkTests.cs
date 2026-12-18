using Sholto.App.BeatTracking.Logging;
using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Tests;

public sealed class FallbackBeatNetworkTests
{
    private sealed class FakeNetwork(float value, bool fails) : IBeatNetwork, IDisposable
    {
        public int Calls;
        public bool Disposed;
        public int MaxFrames => 1500;
        public BeatLogits Forward(float[] spectrogram, int frames, ParallelOptions options)
        {
            Calls++;
            if (fails) throw new InvalidOperationException("cuda fell over");
            return new BeatLogits(new float[frames].Select(_ => value).ToArray(), new float[frames].Select(_ => -value).ToArray());
        }
        public void TrimMemory() { }
        public void Dispose() => Disposed = true;
    }

    private sealed class RecordingLog : IBeatLog
    {
        public readonly List<string> Lines = [];
        public void Info(string message) => Lines.Add(message);
    }

    [Fact]
    public void Switches_to_the_cpu_network_after_one_gpu_exception_and_returns_its_logits()
    {
        var gpu = new FakeNetwork(1f, fails: true);
        var cpu = new FakeNetwork(2f, fails: false);
        var log = new RecordingLog();
        var built = 0;
        var network = new FallbackBeatNetwork(gpu, () => { built++; return cpu; }, log);

        Assert.Equal(BeatComputeDevice.Cuda, network.ActiveDevice);
        var first = network.Forward(new float[10 * 128], 10, new ParallelOptions());
        var second = network.Forward(new float[10 * 128], 10, new ParallelOptions());

        Assert.All(first.Beat, v => Assert.Equal(2f, v));
        Assert.All(second.Downbeat, v => Assert.Equal(-2f, v));
        Assert.Equal(1, gpu.Calls);
        Assert.True(gpu.Disposed);
        Assert.Equal(2, cpu.Calls);
        Assert.Equal(1, built);
        Assert.Single(log.Lines);
        Assert.Equal(BeatComputeDevice.Cpu, network.ActiveDevice);
    }

    [Fact]
    public void Uses_the_gpu_network_and_never_builds_the_cpu_one_while_it_works()
    {
        var gpu = new FakeNetwork(1f, fails: false);
        var built = 0;
        var network = new FallbackBeatNetwork(gpu, () => { built++; return new FakeNetwork(2f, false); }, new RecordingLog());

        var logits = network.Forward(new float[4 * 128], 4, new ParallelOptions());

        Assert.All(logits.Beat, v => Assert.Equal(1f, v));
        Assert.Equal(0, built);
    }
}
