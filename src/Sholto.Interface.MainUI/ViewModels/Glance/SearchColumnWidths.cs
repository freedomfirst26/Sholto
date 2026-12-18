using System.Globalization;
using System.Text.Json;

namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <inheritdoc />
public sealed class SearchColumnWidths : ISearchColumnWidths
{
    private const double MaxWidth = 600;

    private readonly ISearchColumnStore? _store;
    private readonly Dictionary<SearchColumn, double> _widths = [];

    /// <summary>Starts from the saved widths in <paramref name="store"/> (defaults where none, or where the saved text is
    /// not usable); a null store keeps nothing between runs.</summary>
    public SearchColumnWidths(ISearchColumnStore? store)
    {
        _store = store;
        foreach (var column in Enum.GetValues<SearchColumn>()) _widths[column] = DefaultOf(column);
        Restore(store?.Load());
    }

    public event Action? Changed;

    public double WidthOf(SearchColumn column) => _widths[column];

    public double MinOf(SearchColumn column) => column switch
    {
        SearchColumn.Key => 48,
        SearchColumn.Artist => 80,
        SearchColumn.Genre => 60,
        SearchColumn.Bpm => 64,
        SearchColumn.Time => 48,
        _ => 84,
    };

    /// <summary>The width the column has until it is dragged.</summary>
    public double DefaultOf(SearchColumn column) => column switch
    {
        SearchColumn.Key => 72,
        SearchColumn.Artist => 220,
        SearchColumn.Genre => 130,
        SearchColumn.Bpm => 96,
        SearchColumn.Time => 64,
        _ => 92,
    };

    public double Set(SearchColumn column, double width)
    {
        var clamped = Clamp(column, width);
        if (clamped == _widths[column]) return clamped;
        _widths[column] = clamped;
        Changed?.Invoke();
        return clamped;
    }

    public void Commit()
    {
        var text = JsonSerializer.Serialize(_widths.ToDictionary(p => p.Key.ToString(), p => p.Value));
        _store?.Save(text);
    }

    public void Reset(SearchColumn column)
    {
        Set(column, DefaultOf(column));
        Commit();
    }

    private double Clamp(SearchColumn column, double width)
    {
        if (double.IsNaN(width)) return DefaultOf(column);
        return Math.Clamp(width, MinOf(column), MaxWidth);
    }

    private void Restore(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        try
        {
            var saved = JsonSerializer.Deserialize<Dictionary<string, double>>(text);
            if (saved is null) return;
            foreach (var (name, width) in saved)
                if (Enum.TryParse<SearchColumn>(name, out var column) && double.IsFinite(width))
                    _widths[column] = Clamp(column, width);
        }
        catch (JsonException) { /* Not usable: the defaults stand. */ }
    }
}
