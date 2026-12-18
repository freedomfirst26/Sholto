using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Drives the Enter-mode action menu for a highlighted track. Replaces the
/// old <c>T</c>-to-tag shortcut with a small chooser: Add to crate / Tag.</summary>
public sealed class TrackActionsViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action? RequestClose;
    public event Action<TrackActionKind>? Invoked;

    public TrackRow? Row { get; private set; }
    public string Title => Row is null ? "" : $"{Row.Artist} — {Row.Title}";

    public ObservableCollection<TrackActionItem> Actions { get; } = new()
    {
        new("📦", "Add to crate",   TrackActionKind.AddToCrate, "C"),
        new("🏷", "Tag",            TrackActionKind.Tag, "T"),
        new("📦", "New crate…",     TrackActionKind.NewCrate, "⇧C"),
        new("🏷", "New tag…",       TrackActionKind.NewTag, "⇧T"),
        new("★", "Rate… press 0 to 5", TrackActionKind.Rate, "0-5"),
    };

    private int _selectedIndex;
    public int SelectedIndex
    {
        get => _selectedIndex;
        set { if (_selectedIndex == value) return; _selectedIndex = value; Notify(); }
    }

    private readonly TrackActionItem _addAll = new("≡", "Add all results to Track List", TrackActionKind.AddAllResults, "A");

    /// <summary>Open for <paramref name="row"/>. From search, the menu also offers sending every result to the Track List.</summary>
    public void Open(TrackRow row, bool fromSearch = false)
    {
        Row = row;
        Actions.Remove(_addAll);
        if (fromSearch) Actions.Add(_addAll);
        SelectedIndex = 0;
        Notify(nameof(Row));
        Notify(nameof(Title));
    }

    public void Move(int delta)
    {
        if (Actions.Count == 0) return;
        SelectedIndex = (SelectedIndex + delta + Actions.Count) % Actions.Count;
    }

    /// <summary>Fire the highlighted action.</summary>
    public void Commit()
    {
        if (SelectedIndex < 0 || SelectedIndex >= Actions.Count) return;
        Invoked?.Invoke(Actions[SelectedIndex].Kind);
    }

    /// <summary>Fire a specific action (e.g. click).</summary>
    public void Invoke(TrackActionKind kind) => Invoked?.Invoke(kind);

    public void Close() => RequestClose?.Invoke();

    private void Notify([CallerMemberName] string? n = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
