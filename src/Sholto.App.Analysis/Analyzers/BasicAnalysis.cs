using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.Data;

namespace Sholto.App.Analysis.Analyzers;

/// <summary>
/// First-pass track analysis: waveform peaks (with per-band amplitudes), BPM,
/// beat timestamps, and real downbeats. Everything needed to render the track
/// + beat-grid in one record.
/// </summary>
/// <param name="RawBeatTimes">The tracker's own beat detections, kept so a later change to the fitter does not mean
/// re-running the tracker, and so the grid can be measured against them. Null for blobs older than v8.</param>
/// <param name="RawDownbeatTimes">The tracker's downbeat detections; null for blobs older than v8.</param>
/// <param name="GridHealth">How the grid sat on the raw beats when it was made; null for blobs older than v8.</param>
public sealed record BasicAnalysis(
    WaveformPeaks Peaks,
    double Bpm,
    double[] BeatTimes,
    double[] DownbeatTimes,
    double[]? RawBeatTimes = null,
    double[]? RawDownbeatTimes = null,
    GridHealth? GridHealth = null);
