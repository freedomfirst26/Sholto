namespace Sholto.App.Analysis.Analyzers.Beats;

/// <summary>Builds the <see cref="GridHealth"/> of a grid against the raw beats it was fitted to.</summary>
public interface IGridHealthFactory
{
    /// <summary>Null when the grid is empty or there are no raw beats.</summary>
    GridHealth? Create(Beatgrid grid, IReadOnlyList<double> rawBeats);
}
