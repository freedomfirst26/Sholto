using Sholto.Data;

namespace Sholto.App.VocalClash;

/// <summary>Forecasts vocal clashes once per frame and publishes <see cref="VocalClashSpansChanged"/> and <see cref="VocalClashWarning"/> when they change.</summary>
public interface IVocalClashMonitor : IFrameTickHandler, IDisposable
{
    /// <summary>Subscribe to the frame clock at order 11: after the phase meter (10), before the interfaces (100+).</summary>
    void Start();
}
