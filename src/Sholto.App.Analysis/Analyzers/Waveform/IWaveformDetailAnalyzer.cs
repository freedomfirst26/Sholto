using Sholto.Data;

namespace Sholto.App.Analysis.Analyzers.Waveform;

/// <summary>Computes the fine <see cref="WaveformDetail"/> from decoded PCM. A port so a test or Bench
/// harness can substitute a fast fake for the real per-sample pass.</summary>
public interface IWaveformDetailAnalyzer : IAnalyzer
{
    /// <summary>Per-band envelope of interleaved float samples, one byte per band per column.</summary>
    WaveformDetail Compute(float[] samples, int channels, int sampleRate);
}
