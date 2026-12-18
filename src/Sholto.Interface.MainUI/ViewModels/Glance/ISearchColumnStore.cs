namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <summary>Where the search table's column widths are kept between runs: one text value.</summary>
public interface ISearchColumnStore
{
    /// <summary>The saved value, or null when none was ever saved.</summary>
    string? Load();

    /// <summary>Keeps <paramref name="value"/>, replacing the last one. Must not block.</summary>
    void Save(string value);
}
