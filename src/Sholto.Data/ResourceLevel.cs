namespace Sholto.Data;

/// <summary>How much headroom the computer has: the worse of the CPU and memory readings.</summary>
public enum ResourceLevel
{
    /// <summary>Plenty of headroom.</summary>
    Ok,

    /// <summary>CPU is busy or free memory is getting low.</summary>
    Warning,

    /// <summary>CPU is nearly saturated or free memory is nearly gone: audio may glitch.</summary>
    Critical,
}
