using Sholto.Interface.Keyboard;
using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Controls.Selection;
using Avalonia.Input;
using Avalonia.Interactivity;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.Faceplate.Views;
using Sholto.Data;

namespace Sholto.Interface.MainUI.Views;

public partial class MainWindow : Window, IKeyboard
{
    /// <summary>Raised for every key that reaches the gesture stage — see
    /// <see cref="IKeyboard"/>'s doc. The composition root's handler recognises the
    /// key as a gesture (or not) and sets <c>Handled</c> synchronously. Everything else
    /// this window handles (search, dialogs, the tag editor, list navigation, …) is
    /// UI chrome and stays entirely in <see cref="OnGlobalKeyDown"/>, before this
    /// is raised.</summary>
    public event Action<KeyEventArgs>? KeyPressed;

    private readonly FaceplateOverlay _faceplateOverlay;
    private readonly IThemeCatalog _themeCatalog;
    private readonly IModalKeyRouter _modalKeys;
    private readonly IThemeBrushesFactory _themeBrushes;
    private readonly ILog _log;
    private ResourceDictionary? _themeResources;

    /// <summary>The overlay is built by the composition root (it needs a device's guide and
    /// drawing, which XAML cannot supply) and mounted into <c>FaceplateHost</c> here.
    /// Like the tag editor, the overlay binds its OWN IsVisible to the host's so its
    /// code-behind sees the change. It builds and owns its FaceplateViewModel; no
    /// DataContext is set on it from here, or the panel would silently stop opening.</summary>
    public MainWindow() =>
        throw new InvalidOperationException("MainWindow is built by the composition root; this constructor exists only so Avalonia's runtime XAML loader can see a public one (AVLN3001).");

    /// <summary>The window as the composition root builds it, with every collaborator handed in.</summary>
    public MainWindow(FaceplateOverlay faceplateOverlay, IThemeCatalog themeCatalog, IModalKeyRouter modalKeys, IAppIconFactory iconFactory,
        IThemeBrushesFactory themeBrushes, ILogFactory logs)
    {
        _themeBrushes = themeBrushes;
        _log = logs.Create("Track");
        _faceplateOverlay = faceplateOverlay;
        _modalKeys = modalKeys;
        _themeCatalog = themeCatalog;
        // Classic is applied before InitializeComponent so every {DynamicResource Sholto…}
        // resolves on first render; the XAML carries no default colours of its own.
        var classic = _themeCatalog.ByName("Classic");
        ApplyThemeToResources(classic);
        InitializeComponent();
        FaceplateHost.Content = _faceplateOverlay;
        _faceplateOverlay.Bind(IsVisibleProperty, FaceplateHost.GetObservable(IsVisibleProperty));
        Icon = iconFactory.Create(classic);   // tri-colour RGB "S" on a rounded plate — matches the library watermark
        BuildThemesMenu();
        // Intercept keys before child controls (ListBox would otherwise eat arrows).
        AddHandler(KeyDownEvent, OnGlobalKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);

        // Push the initial theme into the Window's dynamic-resource brushes so the
        // first paint already has the right colors.
        DataContextChanged += (_, _) =>
        {
            if (DataContext is not MainViewModel vm) return;
            TrackList.Classes.Set("motion", vm.Glance.AnimateResults);
            ApplyThemeToResources(vm.Theme);
            // Any theme the view model wears reaches the {DynamicResource} brushes: a menu pick, the saved
            // theme restored at startup, or the Layout Wizard's live try-on.
            vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.Theme)) ApplyThemeToResources(vm.Theme);
            };
            // The decks' WaveformControls take their style from this resource, so a preview or a
            // restore (which never goes through a menu click) still reaches them.
            Resources["SholtoWaveformStyle"] = vm.WaveformStyle.Shown;
            vm.WaveformStyle.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(IWaveformStyleViewModel.Shown))
                    Resources["SholtoWaveformStyle"] = vm.WaveformStyle.Shown;
            };
            // Hand the view model the SAME FaceplateViewModel the mounted overlay
            // already built for itself (see the constructor) — not a second one, so a future caller
            // driving Faceplate.Select from a live gesture actually reaches the control that's on screen.
            vm.AttachFaceplate(_faceplateOverlay.ViewModel);
        };
    }


    /// <summary>
    /// Publish the theme's colors in Window.Resources keyed under "Sholto…" names, as one merged dictionary
    /// swapped in whole.
    /// Every UI element that needs a themed color references these via
    /// {DynamicResource Sholto…}, so the references re-evaluate without going
    /// through visual-tree traversal (which goes stale under Fluent's hover/menu states).
    /// </summary>
    private void ApplyThemeToResources(SholtoTheme theme)
    {
        var fresh = _themeBrushes.Create(theme);
        var merged = Resources.MergedDictionaries;
        var at = _themeResources is null ? -1 : merged.IndexOf(_themeResources);
        if (at >= 0) merged[at] = fresh; else merged.Add(fresh);
        _themeResources = fresh;
    }

    private void OnGlobalKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11)
        {
            WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen;
            e.Handled = true;
            return;
        }

        if (DataContext is not MainViewModel vm) return;
        bool shift = (e.KeyModifiers & KeyModifiers.Shift) != 0;

        // Output picker open → it owns the keyboard; nothing else may act underneath.
        if (vm.IsOutputPickerOpen)
        {
            switch (e.Key)
            {
                case Key.Up:     vm.OutputPicker.Move(-1); break;
                case Key.Down:   vm.OutputPicker.Move(+1); break;
                case Key.Enter:  vm.OutputPicker.Commit(); break;
                case Key.Escape: vm.OutputPicker.Cancel(); break;
            }
            e.Handled = true;
            return;
        }

        // Tag editor open → let it own input. The InputBox handles
        // Tab/Enter/Esc/Backspace/Up/Down via its own KeyDown; we only need to
        // suppress global shortcuts (space, 1, 2, P, etc.) from firing
        // underneath when the user is typing a tag. Esc is a backstop in case
        // focus isn't actually on the InputBox yet.
        if (vm.IsTagEditorOpen)
        {
            // Own navigation/commit here so it works regardless of focus — the tag
            // editor is shown by toggling a parent Panel's IsVisible, so the InputBox
            // doesn't reliably receive focus and can't be relied on to catch keys.
            // Letters fall through to the focused InputBox for typing.
            var te = vm.TagEditor;
            if (te is not null)
            {
                switch (e.Key)
                {
                    case Key.Escape: te.Close();                    e.Handled = true; break;
                    case Key.Enter:  _ = te.CommitAndCloseAsync();  e.Handled = true; break;
                    case Key.Tab:    _ = te.CommitAsync();          e.Handled = true; break;
                    case Key.Down:   te.MoveSuggestion(+1);         e.Handled = true; break;
                    case Key.Up:     te.MoveSuggestion(-1);         e.Handled = true; break;
                    case Key.Back when string.IsNullOrEmpty(te.Input):
                                     _ = te.RemoveLastChipAsync();  e.Handled = true; break;
                }
            }
            return;
        }

        // Controller guide open → swallow the app's own shortcuts, same isolation as
        // the tag editor above (Space would otherwise open search underneath, 1 / 2
        // would load decks). Esc is the only key it answers to; the drawing itself
        // handles clicks via pointer events, not key events.
        if (vm.IsFaceplateOpen)
        {
            if (e.Key == Key.Escape) { vm.IsFaceplateOpen = false; e.Handled = true; }
            return;
        }

        // Shell modals, in priority order (crate picker, system report, layout wizard, settings, folders): the first open
        // one owns the keyboard. Each modal's own keys come from its view model's HandleKey; the router adds
        // Esc, Enter, Backspace and the swallow-or-pass-through rule for text.
        foreach (var modal in vm.Modals)
        {
            if (!modal.IsOpen) continue;
            e.Handled = _modalKeys.Route(modal, e.Key, e.KeyModifiers);
            return;
        }

        // Enter-mode action menu: arrows move + Enter fires, plus direct shortcuts
        // (C crate, T tag), Esc closes.
        if (vm.IsTrackActionsOpen)
        {
            // The name field of "New crate…" / "New tag…" owns the keyboard: it handles Enter and Esc itself.
            if (vm.NewName.IsOpen) return;
            var shifted = e.KeyModifiers == KeyModifiers.Shift;
            switch (e.Key)
            {
                case Key.Up:     vm.TrackActions.Move(-1); e.Handled = true; break;
                case Key.Down:   vm.TrackActions.Move(+1); e.Handled = true; break;
                case Key.Enter:  vm.TrackActions.Commit();  e.Handled = true; break;
                case Key.Escape: vm.TrackActions.Close();   e.Handled = true; break;
                case Key.C: vm.TrackActions.Invoke(shifted ? TrackActionKind.NewCrate : TrackActionKind.AddToCrate); e.Handled = true; break;
                case Key.T: vm.TrackActions.Invoke(shifted ? TrackActionKind.NewTag : TrackActionKind.Tag); e.Handled = true; break;
                case Key.A: vm.TrackActions.Invoke(TrackActionKind.AddAllResults); e.Handled = true; break;
                case Key.R: vm.TrackActions.Invoke(TrackActionKind.Rate); e.Handled = true; break;
                case var k when k.Stars() is { } stars && e.KeyModifiers == KeyModifiers.None:
                    vm.RateActionsRow(stars);
                    vm.TrackActions.Close();
                    e.Handled = true;
                    break;
            }
            // Over the search overlay its box still has focus: no other key may type into it.
            if (vm.IsSearchOpen) e.Handled = true;
            return;
        }

        // Same isolation for the search overlay, except Ctrl+Z: undoing the last load works with it open, and
        // forwarding it here beats the query box's own text undo.
        if (vm.IsSearchOpen)
        {
            if (vm.Glance.KeyboardShortcutsEnabled && e.Key == Key.Z && e.KeyModifiers == KeyModifiers.Control) KeyPressed?.Invoke(e);
            return;
        }

        // Any other focused text input (current or future) gets full keyboard
        // ownership — global shortcuts skip when a TextBox is focused. Without
        // this, typing in any input would still trigger spacebar=search and
        // 1/2=load-deck via our Tunnel+handledEventsToo handler registration.
        if (FocusManager?.GetFocusedElement() is TextBox) return;

        // Spacebar opens search (from anywhere outside an input).
        if (e.Key == Key.Space)
        {
            vm.Glance.Open();
            e.Handled = true;
            return;
        }

        // Enter on a highlighted library row → the track action menu (Add to crate /
        // Tag). Replaces the old T-to-tag shortcut.
        if (e.Key == Key.Enter)
        {
            var row = vm.SelectedTrackRow;
            if (row is not null)
            {
                vm.OpenTrackActions(row);
                e.Handled = true;
                return;
            }
        }

        // Delete takes the highlighted song out of the Track List (the App decides what that means).
        if (e.Key == Key.Delete && e.KeyModifiers == KeyModifiers.None)
        {
            vm.RemoveHighlighted();
            e.Handled = true;
            return;
        }

        // Alt+0 to Alt+5 rate the highlighted song (0 clears).
        if (e.KeyModifiers == KeyModifiers.Alt && e.Key.Stars() is { } rating)
        {
            vm.RateHighlighted(rating);
            e.Handled = true;
            return;
        }

        // Keys that are gestures (1/2 load, P play, M marker, G grid tool) are
        // recognised and dispatched by whoever subscribes to KeyPressed; the handler
        // sets Handled synchronously.
        KeyPressed?.Invoke(e);
        if (e.Handled) return;

        switch (e.Key)
        {
            case Key.Escape:
                if (vm.HandleEscape()) e.Handled = true;
                break;
        }

        switch (e.Key)
        {
            // Beatgrid editing — only while a tune editor is open; each key is a
            // command for that deck, and the App saves the result to the DB.
            //   ← / →          phase alignment, FINE  (±10 ms)
            //   Shift + ← / →  phase alignment, COARSE (±1 beat)
            //   ↑ / ↓          BPM width, COARSE (±0.1)
            //   Shift + ↑ / ↓  BPM width, FINE   (±0.01)
            // Workflow: ↑/↓ to fix spacing drift first, then ←/→ to align.
            case Key.Left:
            case Key.Right:
            {
                // Phase nudge — ONLY while the Grid tool is open on a deck.
                // Outside edit mode these keys do nothing (grid stays locked).
                if (vm.EditingDeck is { } target)
                {
                    int sign = e.Key == Key.Left ? -1 : +1;
                    if (shift) target.NudgeGrid(sign);   // ±1 beat
                    else       target.NudgeGridFine(sign * 0.010);
                    e.Handled = true;
                }
                break;
            }
            case Key.Up:
            case Key.Down:
            {
                // Tempo — ONLY while the tune editor is open on the target deck;
                // otherwise ↑/↓ move the track-list selection (up = previous row).
                // Shift = whole-BPM steps, plain = fine (0.1).
                if (vm.EditingDeck is { } target)
                {
                    int sign = e.Key == Key.Up ? +1 : -1;   // up = faster BPM
                    double delta = shift ? 1.0 : 0.1;
                    target.AdjustBpm(sign * delta);
                }
                else
                {
                    vm.SelectTrack(vm.SelectedTrackIndex + (e.Key == Key.Up ? -1 : +1));
                }
                e.Handled = true;
                break;
            }
        }
    }

    /// <summary>A column header was clicked: sort the Track List by it (again: flip the direction).</summary>
    private void OnColumnHeaderPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { Tag: string tag } || DataContext is not MainViewModel vm) return;
        if (Enum.TryParse<TrackListSortColumn>(tag, out var column)) vm.TrackList.SortBy(column);
    }

    /// <summary>A star in a Track List row was clicked: rate that song, or clear it when it is already that rating.</summary>
    private void OnTrackListStarClicked(object? sender, StarClickedEventArgs e)
    {
        if (sender is Control { DataContext: TrackRow row } && DataContext is MainViewModel vm)
            vm.TrackList.ClickStar(row.FilePath, row.Rating, e.Star);
    }

    private RowSheen? _litSheen;

    /// <summary>The row under the pointer catches a sheen that follows it; under reduced motion it rests on the
    /// title column instead. Only the sheen's two properties change, so no row or cell moves.</summary>
    private void OnTrackListPointerMoved(object? sender, PointerEventArgs e)
    {
        var row = (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>();
        var sheen = row?.GetVisualDescendants().OfType<RowSheen>().FirstOrDefault();
        if (!ReferenceEquals(sheen, _litSheen)) if (_litSheen is not null) _litSheen.Intensity = 0;
        _litSheen = sheen;
        if (sheen is null) return;
        var animate = DataContext is not MainViewModel vm || vm.Glance.AnimateResults;
        sheen.PointerX = animate ? e.GetPosition(sheen).X : TitleColumnCentre(sheen);
        sheen.Intensity = 1;
    }

    private void OnTrackListPointerExited(object? sender, PointerEventArgs e)
    {
        if (_litSheen is not null) _litSheen.Intensity = 0;
        _litSheen = null;
    }

    private double TitleColumnCentre(RowSheen sheen)
    {
        if (sheen.GetVisualParent() is not Grid grid) return 0;
        var columns = grid.ColumnDefinitions;
        return columns.Take(4).Sum(c => c.ActualWidth) + columns[4].ActualWidth / 2;
    }

    /// <summary>Grip pressed: start dragging this row. The view model owns the drag; this only reads geometry.</summary>
    private void OnGripPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        if (sender is not Control { DataContext: TrackRow row } grip) return;
        if (!e.GetCurrentPoint(grip).Properties.IsLeftButtonPressed) return;
        var index = vm.Tracks.IndexOf(row);
        if (index < 0) return;
        vm.TrackList.BeginDrag(row.FilePath, index, vm.Tracks.Count);
        e.Pointer.Capture(grip);
        e.Handled = true;
    }

    private void OnGripMoved(object? sender, PointerEventArgs e)
    {
        if (DataContext is not MainViewModel vm || !vm.TrackList.IsDragging) return;
        var y = e.GetPosition(TrackList).Y;
        var gap = -1;
        var lineY = 0.0;
        var last = -1;
        foreach (var container in TrackList.GetRealizedContainers().OfType<Control>().OrderBy(c => TrackList.IndexFromContainer(c)))
        {
            var index = TrackList.IndexFromContainer(container);
            if (index < 0) continue;
            var top = container.TranslatePoint(new Point(0, 0), TrackList)?.Y ?? 0;
            var height = container.Bounds.Height;
            last = index;
            if (gap < 0 && y < top + height / 2)
            {
                gap = index;
                lineY = top;
            }
            else if (gap < 0) lineY = top + height;
        }
        if (last < 0) return;
        if (gap < 0) gap = last + 1;
        vm.TrackList.UpdateDrag(gap);
        DropLine.Margin = new Thickness(6, Math.Max(0, lineY - 1.5), 14, 0);
        DropLine.IsVisible = true;
    }

    private void OnGripReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.TrackList.CompleteDrag();
        DropLine.IsVisible = false;
        e.Pointer.Capture(null);
    }

    private void OnGripCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.TrackList.CancelDrag();
        DropLine.IsVisible = false;
    }

    private void OnTrackSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        // Selection only — no automatic load. User presses 1/2 (or FLX-4 LOAD 1/2)
        // to put the highlighted track on a deck.
        if (e.AddedItems is { Count: > 0 } && e.AddedItems[0] is TrackRow row)
            _log.Info($"selected {row.Title}");
    }

    // Double-click a library row → re-run analysis on it. The single click already
    // selected the row; the VM sends the request and the headless track loader runs
    // the same decode + re-analyze path as the browse-knob long-press.
    private void OnTrackDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.RequestReanalyzeSelected();
    }

    private void OnTagIndicatorPressed(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        if (sender is Avalonia.Controls.Control { DataContext: TrackRow row })
        {
            e.Handled = true;
            _ = vm.OpenTagEditorAsync(row);
        }
    }

    /// <summary>The controller guide's only entry point. Toggles: pressing it again
    /// while the guide is open closes it, same as Esc or the overlay's own close
    /// button.</summary>
    private void OnFaceplateButtonClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        vm.IsFaceplateOpen = !vm.IsFaceplateOpen;
    }

    private void OnOutputDeviceClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.RequestChangeOutputDevice();
    }

    /// <summary>Click on the top-bar controller dot or resources dot: opens the System Report
    /// in every state (green, amber, red).</summary>
    private void OnStatusDotPressed(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        vm.OpenSystemReport();
        if (vm.IsSystemReportOpen) e.Handled = true;
    }

    private void OnLayoutWizardClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.OpenLayoutWizard();
    }

    private void OnSettingsClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.OpenSettings();
    }

    private void OnEmptySearchRequested(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.IsSearchOpen = true;
    }

    private void OnFoldersClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.RequestChangeFolders();
    }


    /// <summary>Builds the Theme submenu from <see cref="IThemeCatalog.All"/> (order =
    /// themes.manifest) so adding/removing a theme JSON never needs a XAML or
    /// code-behind edit.</summary>
    private void BuildThemesMenu()
    {
        ThemesMenu.Items.Clear();
        foreach (var theme in _themeCatalog.All)
        {
            var item = new MenuItem { Header = theme.Name, Icon = ThemeSwatch(theme) };
            var captured = theme;
            item.Click += (_, _) => SetTheme(captured);
            ThemesMenu.Items.Add(item);
        }
    }

    /// <summary>Four 6×14 chips — background, primary, accent, mint — with a 1 px
    /// border so a dark theme's chips still read against the menu.</summary>
    private Control ThemeSwatch(SholtoTheme t)
    {
        var strip = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 1 };
        foreach (var brush in new[] { t.BgDeep, t.Primary, t.Accent, t.Mint })
            strip.Children.Add(new Border { Width = 6, Height = 14, Background = brush, BorderBrush = t.TextMuted, BorderThickness = new Thickness(0.5) });
        return strip;
    }

    private void SetTheme(SholtoTheme theme)
    {
        if (DataContext is MainViewModel vm) vm.Theme = theme;
    }
}
