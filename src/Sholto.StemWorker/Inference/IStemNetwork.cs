namespace Sholto.StemWorker.Inference;

/// <summary>The htdemucs core graph, loaded on one device.</summary>
public interface IStemNetwork : IDisposable
{
    StemComputeDevice Device { get; }

    /// <summary>One segment: <paramref name="spectrum"/> <c>[1,4,2048,336]</c> and <paramref name="mix"/> <c>[1,2,343980]</c> in,
    /// <paramref name="spectrumOut"/> <c>[1,4,4,2048,336]</c> and <paramref name="waveOut"/> <c>[1,4,2,343980]</c> out.</summary>
    void Run(float[] spectrum, float[] mix, float[] spectrumOut, float[] waveOut);
}
