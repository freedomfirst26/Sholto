using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The tour menu's body, hosted in a <c>ModalShell</c>: one row per chapter with its icon, the essential dot,
/// its step count and a status glyph whose shape says done (check), current (ring with a dot) or not started (hollow
/// ring). Keys are routed from MainWindow; the input handled here is a click on a row, which plays that chapter.</summary>
public partial class TourMenuOverlay : UserControl
{
    private const string HighlightedClass = "highlighted";

    private ITourMenuViewModel? _menu;

    public TourMenuOverlay()
    {
        InitializeComponent();
        Rows.ContainerPrepared += (_, e) => e.Container.Classes.Set(HighlightedClass, e.Index == _menu?.HighlightedIndex);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_menu is not null) _menu.PropertyChanged -= OnMenuChanged;
        _menu = DataContext as ITourMenuViewModel;
        if (_menu is not null) _menu.PropertyChanged += OnMenuChanged;
        UpdateHighlight();
    }

    private void OnMenuChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ITourMenuViewModel.HighlightedIndex) or nameof(ITourMenuViewModel.Chapters))
            UpdateHighlight();
    }

    private void UpdateHighlight()
    {
        var highlighted = _menu?.HighlightedIndex ?? -1;
        for (var i = 0; i < Rows.ItemCount; i++)
        {
            if (Rows.ContainerFromIndex(i) is { } container)
                container.Classes.Set(HighlightedClass, i == highlighted);
        }
        if (highlighted >= 0) Rows.ContainerFromIndex(highlighted)?.BringIntoView();
    }

    private void OnRowTapped(object? sender, TappedEventArgs e)
    {
        if (_menu is null || sender is not Control { DataContext: TourChapterRow row }) return;
        var index = IndexOf(row);
        if (index < 0) return;
        e.Handled = true;
        _menu.Play(index);
    }

    private int IndexOf(TourChapterRow row)
    {
        var chapters = _menu?.Chapters ?? [];
        for (var i = 0; i < chapters.Count; i++)
        {
            if (ReferenceEquals(chapters[i], row)) return i;
        }
        return -1;
    }

    /// <summary>The chapter's picture, looked up by the key the script names.</summary>
    private void OnChapterGlyphContext(object? sender, EventArgs e)
    {
        if (sender is not Path path) return;
        path.Data = path.DataContext is TourChapterRow row && this.TryFindResource(row.IconKey, out var icon)
            ? icon as Geometry
            : null;
    }

    /// <summary>The status glyph: each state its own shape and colour.</summary>
    private void OnStatusGlyphContext(object? sender, EventArgs e)
    {
        if (sender is not Path path || path.DataContext is not TourChapterRow row) return;
        var (glyph, brush, tip) = row.State switch
        {
            TourChapterState.Done => ("TourDoneGlyph", "SholtoStatusOk", "Done"),
            TourChapterState.Current => ("TourCurrentGlyph", "SholtoGuidePointer", "Where you stopped"),
            _ => ("TourNotStartedGlyph", "SholtoTextMuted", "Not started"),
        };
        path.Data = this.TryFindResource(glyph, out var geometry) ? geometry as Geometry : null;
        path.Bind(Shape.FillProperty, this.GetResourceObservable(brush));
        ToolTip.SetTip(path, tip);
    }
}
