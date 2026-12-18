namespace Sholto.App.SystemResources;

/// <summary>Reads the computer's CPU and memory load. Called from a background timer, never the audio thread.</summary>
public interface IResourceSampler
{
    /// <summary>The current reading, or null when there is none yet (the first call only primes the CPU delta) or
    /// this platform cannot be read.</summary>
    ResourceSample? Sample();
}
