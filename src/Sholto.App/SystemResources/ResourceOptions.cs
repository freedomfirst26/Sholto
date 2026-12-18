namespace Sholto.App.SystemResources;

/// <summary>Tunable thresholds and timing for the top bar's resources dot, supplied via <c>IOptions&lt;ResourceOptions&gt;</c>.</summary>
public sealed class ResourceOptions
{
    /// <summary>How often the CPU and memory are read.</summary>
    public TimeSpan SampleInterval { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>How many of the latest samples are averaged, so a short spike does not flicker the dot
    /// (3 samples at 2 s is about 6 s).</summary>
    public int AverageSamples { get; set; } = 3;

    /// <summary>Averaged CPU use above this, in percent, turns the dot yellow.</summary>
    public double CpuWarnPercent { get; set; } = 70;

    /// <summary>Averaged CPU use above this, in percent, turns the dot red.</summary>
    public double CpuCriticalPercent { get; set; } = 90;

    /// <summary>Averaged available memory below this, in percent of the total, turns the dot yellow.</summary>
    public double MemoryAvailableWarnPercent { get; set; } = 20;

    /// <summary>Averaged available memory below this, in percent of the total, turns the dot red.</summary>
    public double MemoryAvailableCriticalPercent { get; set; } = 10;
}
