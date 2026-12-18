using System.Diagnostics;

namespace Sholto.StemWorker.Separation;

/// <summary>Busy time of each pipeline stage, summed over segments (the stages overlap, so the parts exceed the wall time).</summary>
public sealed class SeparationTimings
{
    private long _stft, _network, _inverse;

    public TimeSpan Stft => TimeSpan.FromSeconds((double)Interlocked.Read(ref _stft) / Stopwatch.Frequency);
    public TimeSpan Network => TimeSpan.FromSeconds((double)Interlocked.Read(ref _network) / Stopwatch.Frequency);
    public TimeSpan Inverse => TimeSpan.FromSeconds((double)Interlocked.Read(ref _inverse) / Stopwatch.Frequency);

    public void AddStft(long ticks) => Interlocked.Add(ref _stft, ticks);
    public void AddNetwork(long ticks) => Interlocked.Add(ref _network, ticks);
    public void AddInverse(long ticks) => Interlocked.Add(ref _inverse, ticks);
}
