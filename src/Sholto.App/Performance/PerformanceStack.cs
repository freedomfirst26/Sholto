using Sholto.App.VocalClash;

namespace Sholto.App.Performance;

/// <summary>The performance buckets, built together over one jog-recency instance.</summary>
public sealed class PerformanceStack(
    IPlatter platter, IScratchEngine scratch, IMagnetSnap magnet, IPerformanceTick tick, IPhaseMeter phaseMeter, IVocalClashMonitor vocalClash)
{
    public IPlatter Platter { get; } = platter;
    public IScratchEngine Scratch { get; } = scratch;
    public IMagnetSnap Magnet { get; } = magnet;
    /// <summary>The frame run; call <see cref="IPerformanceTick.Start"/> once the app is wired.</summary>
    public IPerformanceTick Tick { get; } = tick;
    /// <summary>The phase meter's frame; call <see cref="IPhaseMeter.Start"/> next to <see cref="Tick"/>.</summary>
    public IPhaseMeter PhaseMeter { get; } = phaseMeter;
    /// <summary>The vocal-clash forecast; call <see cref="IVocalClashMonitor.Start"/> next to <see cref="PhaseMeter"/>.</summary>
    public IVocalClashMonitor VocalClash { get; } = vocalClash;
}
