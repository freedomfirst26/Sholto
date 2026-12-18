using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.Data;

namespace Sholto.App.Analysis.Tests;

/// <summary>A detail analyzer that returns a tiny fixed detail without any filtering.</summary>
public sealed class FakeDetailAnalyzer : IWaveformDetailAnalyzer
{
    public WaveformDetail Compute(float[] samples, int channels, int sampleRate) =>
        new([1], [1], [1], 320, sampleRate);
}
