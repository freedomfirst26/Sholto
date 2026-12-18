namespace Sholto.App.SystemResources;

/// <summary>Reads the GPU's load. Called from a background timer, never the audio or UI thread, and allocation-free per call.</summary>
public interface IGpuSource
{
    /// <summary>The current reading; false when there is no readable NVIDIA GPU (no driver, no card, a failed call).</summary>
    bool TryRead(out GpuReading reading);
}
