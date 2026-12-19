using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;

namespace Sholto.Interface.Bench.Phrases;

/// <summary>Builds the per-track result: labels set against what the analyser produced.</summary>
public interface IPhraseTrackResultFactory
{
    /// <summary>Rounds each label to the nearest downbeat of <paramref name="grid"/>, finds the nearest detected boundary, and ties each
    /// boundary back to its change point through <paramref name="trace"/> (null when the analyser reported none).</summary>
    PhraseTrackResult Create(
        string title, Beatgrid grid, IReadOnlyList<double> labelSecs, IReadOnlyList<SongSection> sections, PhraseSectionTrace? trace);
}
