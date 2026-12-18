using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.Glance;

namespace Sholto.Interface.MainUI.Views;

/// <summary>
/// The Glance search overlay. The XAML carries the look and the bindings; this file carries what only a view
/// can: key routing into the Glance view model, keeping the two lists' highlight on the view model's,
/// the motion (the results settling in,
/// the slow indicator, a rail count ticking) that the view model only cues.
/// </summary>
public partial class SearchOverlay : UserControl
{
    private const string DefaultWatermark = "Name, initials (bsn), bpm:128, key:8A, #tag";
    private const string ChipWatermark = "Filter further…";

    // The panel scales with the window: this share of its width and height, but never smaller than the size it
    // had before it scaled (a small window still gets the panel it always had), and with no upper limit.
    private const double WidthShare = 0.90;
    private const double HeightShare = 0.85;
    private const double MinPanelWidth = 1000;
    private const double MinPanelHeight = 680;

    // The Track column keeps at least this much when the others are dragged wide.
    private const double MinTrackWidth = 120;
    // Grid column index of each draggable column (0 is the FIT bar, 3 the Track, 8 the list mark).
    private const int KeyIndex = 1, ArtistIndex = 2, GenreIndex = 4, BpmIndex = 5, TimeIndex = 6, RatingIndex = 7;

    private MainViewModel? _vm;
    private ISearchColumnWidths _columns = new SearchColumnWidths(null);
    private SearchColumn? _dragColumn;
    private double _dragStartX;
    private double _dragStartWidth;
    private int _lastTrackListCount;
    private readonly ISearchOverlayKeyHandler _keys;
    private readonly ISearchOverlayRailSync _rail;
    private readonly ISearchOverlayResultsSync _results;

    public SearchOverlay()
    {
        InitializeComponent();
        // Forced: XAML constructs this control, and the named controls only exist after InitializeComponent (as WaveformControl).
        _keys = new SearchOverlayKeyHandler(QueryBox);
        _rail = new SearchOverlayRailSync(RailList);
        _results = new SearchOverlayResultsSync(ResultsList, FitShimmer, EmptyHint, ScopeEmptyHint);
        // Tunnel, so the box's own handling of arrows, Tab and Enter never sees these keys.
        QueryBox.AddHandler(KeyDownEvent, (_, e) => _keys.OnKeyDown(Glance, e), RoutingStrategies.Tunnel);
        QueryBox.AddHandler(TextInputEvent, (_, e) => _keys.OnTextInput(e), RoutingStrategies.Tunnel);
        QueryBox.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.CaretIndexProperty || e.Property == TextBox.SelectionStartProperty
                || e.Property == TextBox.SelectionEndProperty || e.Property == TextBox.TextProperty)
                SyncCompletion();
        };
        // Tunnel: the list selects on press and marks it handled, so a click on a crate or tag is read before that.
        RailList.AddHandler(PointerPressedEvent, OnRailPressed, RoutingStrategies.Tunnel);
        DataContextChanged += (_, _) => Attach();
        SizeChanged += (_, e) => ScalePanel(e.NewSize);
        // Focus the input every time the overlay becomes visible so the person can type at once.
        PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty && IsVisible)
                Dispatcher.UIThread.Post(() => QueryBox.Focus());
        };
    }

    private void ScalePanel(Size window)
    {
        SearchPanel.MaxWidth = Math.Max(MinPanelWidth, window.Width * WidthShare);
        SearchPanel.MaxHeight = Math.Max(MinPanelHeight, window.Height * HeightShare);
    }

    private IGlanceViewModel? Glance => _vm?.Glance;

    private void Attach()
    {
        if (_vm is not null)
        {
            _vm.Glance.PropertyChanged -= OnGlanceChanged;
            _vm.Glance.SelectAllOnOpen -= OnSelectAllOnOpen;
            _vm.Glance.AddedToTrackList -= OnAddedToTrackList;
            _vm.Glance.ActionsRequested -= OnActionsRequested;
            _vm.Glance.NewName.PropertyChanged -= OnNewNameChanged;
            _vm.PropertyChanged -= OnMainChanged;
        }
        if (_columns is not null) _columns.Changed -= ApplyColumnWidths;
        _vm = DataContext as MainViewModel;
        if (_vm is null) return;
        _columns = _vm.SearchColumns ?? new SearchColumnWidths(null);
        _columns.Changed += ApplyColumnWidths;
        ApplyColumnWidths();
        _vm.Glance.PropertyChanged += OnGlanceChanged;
        _vm.Glance.SelectAllOnOpen += OnSelectAllOnOpen;
        _vm.Glance.AddedToTrackList += OnAddedToTrackList;
        _vm.Glance.ActionsRequested += OnActionsRequested;
        _vm.Glance.NewName.PropertyChanged += OnNewNameChanged;
        _vm.PropertyChanged += OnMainChanged;
        // Chips slide in only when motion is wanted; the styles key off this class.
        Classes.Set("motion", _vm.Glance.AnimateResults);
        FitShimmer.Animated = _vm.Glance.AnimateResults;
        // Mouse-only search shows no key hints.
        var keys = _vm.Glance.KeyboardShortcutsEnabled;
        KeyHints.IsVisible = keys;
        EnterKeycap.IsVisible = keys;
        var glance = _vm.Glance;
        _results.Sync(glance);
        _rail.Sync(glance);
        SyncZone();
        SyncChips();
        SyncTarget();
        _lastTrackListCount = glance.TrackListCount;
        _results.SyncReassessing(glance);
        SyncCompletion();
        SyncClearHint();
    }

    // ---- View model → view ---------------------------------------------------------------------------

    private void OnGlanceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (Glance is { } g)
        {
            switch (e.PropertyName)
            {
                case nameof(IGlanceViewModel.Rows): _results.Sync(g); break;
                case nameof(IGlanceViewModel.TableIndex): _results.SyncHighlight(g); break;
                case nameof(IGlanceViewModel.RailItems): _rail.Sync(g); break;
                case nameof(IGlanceViewModel.RailIndex): _rail.SyncHighlight(g); break;
                case nameof(IGlanceViewModel.Zone): SyncZone(); break;
                case nameof(IGlanceViewModel.Target): SyncTarget(); break;
                case nameof(IGlanceViewModel.TrackListCount): OnTrackListCount(g); break;
                case nameof(IGlanceViewModel.Chips): SyncChips(); break;
                case nameof(IGlanceViewModel.IsReassessing): _results.SyncReassessing(g); break;
                case nameof(IGlanceViewModel.ScopeEmptyText): _results.SyncEmpty(g); break;
            }
        }
        switch (e.PropertyName)
        {
            case nameof(IGlanceViewModel.ClearArmedText): SyncClearHint(); break;
            case nameof(IGlanceViewModel.CompletionSuffix):
            case nameof(IGlanceViewModel.Query): SyncCompletion(); break;
        }
    }

    /// <summary>The faint tag completion after the typed text, and the footer's Tab caption that goes with it.</summary>
    private void SyncCompletion()
    {
        var suffix = Glance?.CompletionSuffix;
        var atEnd = _keys.CaretAtEndNoSelection();
        GhostTyped.Text = QueryBox.Text ?? "";
        GhostSuffix.Text = suffix ?? "";
        CompletionGhost.IsVisible = !string.IsNullOrEmpty(suffix) && atEnd;
        TabHintText.Text = suffix is not null && atEnd ? "Add tag" : "Rail / Table";
    }



    /// <summary>The footer's Ctrl Del caption turns into the second-press prompt while a clear is armed.</summary>
    private void SyncClearHint()
    {
        var armed = Glance?.ClearArmedText;
        ClearHintText.Text = armed ?? "Clear Track List";
        ClearHintText.Foreground = armed is null
            ? (IBrush?)this.FindResource("SholtoTextMuted")
            : (IBrush?)this.FindResource("SholtoStatusWarn");
    }

    private void OnSelectAllOnOpen()
    {
        Dispatcher.UIThread.Post(() =>
        {
            QueryBox.Focus();
            QueryBox.SelectAll();
        });
    }

    /// <summary>The chips changed: the box's watermark and the Backspace hint follow, and focus stays on the box.</summary>
    private void SyncChips()
    {
        if (Glance is not { } glance) return;
        QueryBox.Watermark = glance.Chips.Count > 0 ? ChipWatermark : DefaultWatermark;
        RemoveChipHint.IsVisible = glance.Chips.Count > 0;
        _results.SyncEmpty(glance);
    }

    /// <summary>The list that is not driven right now is dimmed: its highlight turns neutral.</summary>
    private void SyncZone()
    {
        if (Glance is not { } glance) return;
        ResultsList.Classes.Set("dim", glance.Zone != GlanceZone.Table);
        RailList.Classes.Set("dim", glance.Zone != GlanceZone.Rail);
    }

    /// <summary>The table carries which deck is the target, so the style fills that deck's load key on every row.</summary>
    private void SyncTarget()
    {
        if (Glance is not { } glance) return;
        ResultsList.Classes.Set("target1", glance.Target == 0);
        ResultsList.Classes.Set("target2", glance.Target == 1);
    }

    /// <summary>The Track List grew while search is open: its entry in the side list shows where it landed.</summary>
    private void OnTrackListCount(IGlanceViewModel glance)
    {
        var added = glance.TrackListCount - _lastTrackListCount;
        _lastTrackListCount = glance.TrackListCount;
        if (IsVisible) _rail.Land(glance, added);
    }

    /// <summary>The song's actions menu opens over the search; the menu and its name field are the main window's.</summary>
    private void OnActionsRequested(Sholto.Interface.MainUI.ViewModels.TrackRow row) => _vm?.OpenTrackActions(row, fromSearch: true);

    /// <summary>The rail's name field closed: the keyboard goes back to the search box.</summary>
    private void OnNewNameChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModels.Naming.INewNameEntry.IsOpen) && _vm?.Glance.NewName.IsOpen == false && IsVisible)
            Dispatcher.UIThread.Post(() => QueryBox.Focus());
    }

    /// <summary>The actions menu closed over the search: the keyboard goes back to the search box.</summary>
    private void OnMainChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsTrackActionsOpen) && _vm is { IsTrackActionsOpen: false, IsSearchOpen: true })
            Dispatcher.UIThread.Post(() => QueryBox.Focus());
    }

    // ---- Pointer -------------------------------------------------------------------------------------

    /// <summary>Backdrop click → close. The panel swallows its own clicks (<see cref="OnPanelPressed"/>).</summary>
    private void OnBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        Glance?.Close();
        e.Handled = true;
    }

    private void OnPanelPressed(object? sender, PointerPressedEventArgs e) => e.Handled = true;

    /// <summary>A click on a deck slot loads the highlighted song there; the Glance view model aims at that deck and
    /// goes through the same replace-confirm as Shift+1 / Shift+2.</summary>
    private void OnSlotClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: IDeckSlotViewModel slot }) Glance?.LoadTo(slot.Number - 1);
        QueryBox.Focus();
    }

    /// <summary>The X in the query box: empty the text, take every chip off, and keep typing.</summary>
    private void OnClearSearchClick(object? sender, RoutedEventArgs e)
    {
        Glance?.ClearSearch();
        QueryBox.Focus();
    }

    /// <summary>A click on a table row moves the view model's highlight there (the list's own selection
    /// already moved); a click while the rail was driving hands the keys back to the table.</summary>
    private void OnResultsSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (Glance is { } glance && _results.Pick(glance)) QueryBox.Focus();
    }

    private void OnRailSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (Glance is { } glance && _rail.Pick(glance)) QueryBox.Focus();
    }

    private void OnResultActivated(object? sender, TappedEventArgs e)
    {
        // A fast second click on a row's own keys is not "load the target deck".
        if (e.Source is Visual source && source.FindAncestorOfType<Button>(includeSelf: true) is not null)
        {
            e.Handled = true;
            return;
        }
        Glance?.Activate();
        e.Handled = true;
    }

    /// <summary>A click on a rail crate, tag or the Track List adds its chip, or takes it off when it is there. The click's first press
    /// only: a double click is not two toggles. Done after the list has moved its own selection.</summary>
    private void OnRailPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount != 1 || !e.GetCurrentPoint(RailList).Properties.IsLeftButtonPressed) return;
        if (RailItemAt(e.Source) is not (GlanceRailCrate or GlanceRailTag or GlanceRailGenre or GlanceRailTrackList)) return;
        // The hover add on a crate or tag is its own click: it must not also toggle the chip.
        if (InRailAdd(e.Source)) return;
        Dispatcher.UIThread.Post(() =>
        {
            if (Glance is not { } glance) return;
            if (glance.Zone != GlanceZone.Rail) glance.ToggleZone();
            glance.ActivateRailItem();
            QueryBox.Focus();
        });
    }

    /// <summary>The rail item under a pointer event's source, or null.</summary>
    private object? RailItemAt(object? source) =>
        (source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext;

    private bool InRailAdd(object? source)
    {
        for (var v = source as Visual; v is not null && v != RailList; v = v.GetVisualParent())
            if (v is Border b && b.Classes.Contains("railadd")) return true;
        return false;
    }

    /// <summary>The hover add on a crate or tag: the rail highlight goes there (the list's own press does that), then
    /// the Track List takes its songs, or gives them back when they are in already.</summary>
    private void OnRailAddPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(RailList).Properties.IsLeftButtonPressed) return;
        Dispatcher.UIThread.Post(() =>
        {
            if (Glance is not { } glance) return;
            if (glance.Zone != GlanceZone.Rail) glance.ToggleZone();
            glance.ToggleTrackListLoad();
            QueryBox.Focus();
        });
    }

    /// <summary>The list button by the result count: every shown result goes to the Track List.</summary>
    private void OnAddAllClick(object? sender, RoutedEventArgs e)
    {
        Glance?.AddAllToTrackList();
        QueryBox.Focus();
    }

    /// <summary>The "+" beside CRATES or TAGS: open the name field for an empty one.</summary>
    private void OnRailPlusClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: GlanceRailHeader header } && Glance is { } glance)
        {
            if (header.Title == "CRATES") glance.BeginNewCrate();
            else if (header.Title == "TAGS") glance.BeginNewTag();
        }
        e.Handled = true;
    }

    /// <summary>A row's "..." key: highlight the row, then open its actions menu.</summary>
    private void OnRowActionsClick(object? sender, RoutedEventArgs e)
    {
        if (HighlightRowOf(sender, out var glance)) glance.OpenActions();
        e.Handled = true;
    }

    /// <summary>The × on a chip.</summary>
    private void OnChipRemoved(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: GlanceChip chip }) Glance?.RemoveChip(chip);
        QueryBox.Focus();
        e.Handled = true;
    }

    private void OnAddedToTrackList(string path)
    {
        if (Glance is { } g) _results.Flash(g, path);
    }

    /// <summary>Moves the highlight to the row a control belongs to; false when it is no longer in the list.</summary>
    private bool HighlightRowOf(object? sender, out IGlanceViewModel glance)
    {
        glance = null!;
        if (Glance is not { } g || sender is not Control { DataContext: GlanceRow row }) return false;
        var index = -1;
        for (var i = 0; i < g.Rows.Count; i++)
            if (ReferenceEquals(g.Rows[i], row)) { index = i; break; }
        if (index < 0) return false;
        if (g.Zone != GlanceZone.Table) g.ToggleZone();
        g.Move(index - g.TableIndex);
        glance = g;
        return true;
    }

    // ---- Column resizing ----------------------------------------------------------------------------

    private void ApplyColumnWidths()
    {
        ApplyColumnWidths(ColumnHeaderGrid);
        foreach (var row in ResultsList.GetVisualDescendants().OfType<Grid>())
            if (row.Classes.Contains("resultrow")) ApplyColumnWidths(row);
    }

    private void ApplyColumnWidths(Grid grid)
    {
        var defs = grid.ColumnDefinitions;
        if (defs.Count < 9) return;
        defs[KeyIndex].Width = new GridLength(_columns.WidthOf(SearchColumn.Key));
        defs[ArtistIndex].Width = new GridLength(_columns.WidthOf(SearchColumn.Artist));
        defs[3].Width = GridLength.Star;
        defs[3].MinWidth = MinTrackWidth;
        defs[GenreIndex].Width = new GridLength(_columns.WidthOf(SearchColumn.Genre));
        defs[BpmIndex].Width = new GridLength(_columns.WidthOf(SearchColumn.Bpm));
        defs[TimeIndex].Width = new GridLength(_columns.WidthOf(SearchColumn.Time));
        defs[RatingIndex].Width = new GridLength(_columns.WidthOf(SearchColumn.Rating));
    }

    /// <summary>A result row came into the tree (new or recycled): give it the current widths.</summary>
    private void OnResultRowAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Grid row) ApplyColumnWidths(row);
    }

    /// <summary>A divider was pressed: a double press resets that column, a single one starts a drag.</summary>
    private void OnDividerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Border { Tag: string tag } border || !Enum.TryParse<SearchColumn>(tag, out var column)) return;
        if (!e.GetCurrentPoint(border).Properties.IsLeftButtonPressed) return;
        e.Handled = true;
        if (e.ClickCount >= 2)
        {
            _columns.Reset(column);
            return;
        }
        _dragColumn = column;
        _dragStartX = e.GetPosition(ColumnHeaderGrid).X;
        _dragStartWidth = _columns.WidthOf(column);
        e.Pointer.Capture(border);
    }

    private void OnDividerMoved(object? sender, PointerEventArgs e)
    {
        if (_dragColumn is not { } column) return;
        _columns.Set(column, _dragStartWidth + (e.GetPosition(ColumnHeaderGrid).X - _dragStartX));
        e.Handled = true;
    }

    private void OnDividerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_dragColumn is null) return;
        _dragColumn = null;
        e.Pointer.Capture(null);
        _columns.Commit();
        e.Handled = true;
        QueryBox.Focus();
    }

    private void OnDividerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_dragColumn is null) return;
        _dragColumn = null;
        _columns.Commit();
    }

    /// <summary>A column heading was clicked: sort the results by it (again: flip the direction).</summary>
    private void OnSortHeaderPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { Tag: string tag } || DataContext is not MainViewModel vm) return;
        if (Enum.TryParse<TrackListSortColumn>(tag, out var column)) vm.Glance.SortBy(column);
        e.Handled = true;
        QueryBox.Focus();
    }

    /// <summary>A rating star in a result row was clicked: rate that song, or clear it when it is already that rating.</summary>
    private void OnResultStarClicked(object? sender, StarClickedEventArgs e)
    {
        if (sender is Control { DataContext: GlanceRow row } && _vm is not null)
            _vm.Glance.ClickStar(row.FilePath, row.Row.Rating, e.Star);
        e.Handled = true;
        QueryBox.Focus();
    }

    /// <summary>The star cell of a row: highlight that row, then add it to the Track List or remove it.</summary>
    private void OnStarTapped(object? sender, TappedEventArgs e)
    {
        if (!HighlightRowOf(sender, out var glance)) return;
        glance.ToggleHighlightedInTrackList();
        e.Handled = true;
        QueryBox.Focus();
    }

    /// <summary>A row's Deck 1 or Deck 2 key: highlight the row, then load it there (the replace-confirm still applies).</summary>
    private void OnRowLoadClick(object? sender, RoutedEventArgs e)
    {
        if (HighlightRowOf(sender, out var glance) && sender is Control c)
            glance.LoadTo(c.Classes.Contains("d2") ? 1 : 0);
        e.Handled = true;
        QueryBox.Focus();
    }

    /// <summary>A row's Track List key: highlight the row, then add it or take it back out.</summary>
    private void OnRowListClick(object? sender, RoutedEventArgs e)
    {
        if (HighlightRowOf(sender, out var glance)) glance.ToggleHighlightedInTrackList();
        e.Handled = true;
        QueryBox.Focus();
    }
}
