namespace Sholto.Interface.Bench.Phrases;

/// <summary>A section boundary the app would show: the start of a section other than the first.</summary>
/// <param name="Bar">The bar, counted from the grid's first downbeat.</param>
/// <param name="Sec">Its time in seconds.</param>
/// <param name="ChangeBar">The bar of the change point that was snapped here, or null if none was.</param>
/// <param name="SnapDistance">Bars from the change point to this line (positive: the line is later), or null.</param>
/// <param name="Novelty">The strength of that change point, or null.</param>
public readonly record struct PhraseBoundary(int Bar, double Sec, int? ChangeBar, int? SnapDistance, float? Novelty);
