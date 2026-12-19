namespace Sholto.App.Analysis.Analyzers.Segments;

/// <summary>A read-only view onto one run of <see cref="PhraseSectionAnalyzer"/>. It is told what the analyser found
/// and cannot change it; the app passes none.</summary>
public interface IPhraseSectionObserver
{
    /// <summary>Called once per analysis that reached change-point snapping (not for an empty or silent track).</summary>
    void Observe(PhraseSectionTrace trace);
}
