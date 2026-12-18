namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <summary>The widths of the search table's resizable columns: what the header dividers drag, what the rows follow,
/// and what is kept between runs.</summary>
public interface ISearchColumnWidths
{
    /// <summary>Raised when any width changed.</summary>
    event Action? Changed;

    /// <summary>The column's width now, in pixels.</summary>
    double WidthOf(SearchColumn column);

    /// <summary>The narrowest the column may be, so its text or stars stay readable.</summary>
    double MinOf(SearchColumn column);

    /// <summary>Sets the width, clamped to the column's limits; returns what it was clamped to. Not saved until
    /// <see cref="Commit"/>, so a drag does not write on every pointer move.</summary>
    double Set(SearchColumn column, double width);

    /// <summary>Saves the widths (the end of a drag).</summary>
    void Commit();

    /// <summary>Puts the column back to its default width and saves.</summary>
    void Reset(SearchColumn column);
}
