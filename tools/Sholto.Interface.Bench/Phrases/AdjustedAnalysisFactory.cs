using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Storage.Labelled;

namespace Sholto.Interface.Bench.Phrases;

/// <inheritdoc cref="IAdjustedAnalysisFactory"/>
/// <remarks>Mirrors <c>DeckBeatgrid.RegenerateGrid</c>: detected grid, optional BPM override, shift by the saved offset, bounded
/// by the track length, then materialised back into the analysis arrays that <c>SectionLayoutFactory</c> reads.</remarks>
public sealed class AdjustedAnalysisFactory : IAdjustedAnalysisFactory
{
    public BasicAnalysis? Create(LabelledTrack track)
    {
        var basic = track.Analysis;
        if (basic is null || basic.Bpm <= 0) return basic;

        var detected = new Beatgrid(basic.BeatTimes, basic.DownbeatTimes, basic.Bpm, 0.0);
        bool adjusted = track.AdjustmentGridVersion == BeatgridAnalyzer.GridVersion;
        double? bpmOverride = adjusted ? track.BpmOverride : null;
        double offsetSec = adjusted ? track.OffsetSec : 0.0;

        double durationSec = track.DurationSec;
        if (durationSec <= 0) durationSec = basic.BeatTimes.Length > 0 ? basic.BeatTimes[^1] + 1 : 1;

        var baseline = bpmOverride is { } bpm ? detected.AtBpm(bpm) : detected;
        var effective = (baseline with { DurationSec = durationSec }).ShiftedBy(offsetSec);
        var (beats, downbeats) = effective.Materialise();
        if (downbeats.Length == 0) return basic;
        return basic with { Bpm = bpmOverride ?? detected.Bpm, BeatTimes = beats, DownbeatTimes = downbeats };
    }
}
