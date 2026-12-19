using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Input;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.ViewModels.Naming;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Drives the Enter-mode action menu for a highlighted track, hosted in a <see cref="ModalShell"/>: a small
/// chooser (Add to crate, Tag, New crate…, New tag…, Rate…) with the inline name field for a new crate or tag.</summary>
public sealed class TrackActionsViewModel : IModalContent
{
    private const string ListHint = "↑↓ move · Enter or press the key · Esc close";

    private readonly TrackActionItem _addAll = new("≡", "Add all results to Track List", TrackActionKind.AddAllResults, "A");
    private bool _isOpen;
    private int _selectedIndex;

    public TrackActionsViewModel(INewNameEntry newName)
    {
        NewName = newName;
        // The name field replaces the list and brings its own key hint.
        NewName.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(INewNameEntry.IsOpen)) return;
            Notify(nameof(KeyHint));
            Notify(nameof(CapturesText));
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<TrackActionKind>? Invoked;

    /// <summary>A digit 0 to 5 rated the menu's song; the menu has closed.</summary>
    public event Action<int>? Rated;

    /// <summary>The name field "New crate…" and "New tag…" open inside the menu.</summary>
    public INewNameEntry NewName { get; }

    public bool IsOpen
    {
        get => _isOpen;
        private set { if (_isOpen == value) return; _isOpen = value; Notify(); }
    }

    public TrackRow? Row { get; private set; }

    public string Eyebrow => "⏎  TRACK ACTIONS";
    public ModalTone Tone => ModalTone.Accent;
    public string Title => Row is null ? "" : $"{Row.Artist} — {Row.Title}";
    public string? Subtitle => null;
    public string KeyHint => NewName.IsOpen ? "" : ListHint;
    public ModalWidth Width => ModalWidth.Narrow;
    public ModalButtons Buttons { get; } = new("Close", null, null);
    public ModalScrimClick ScrimClick => ModalScrimClick.Dismisses;

    /// <summary>The name field's box takes the typed letters; the list swallows them.</summary>
    public bool CapturesText => NewName.IsOpen;

    public bool CanGoBack => false;
    public bool CanConfirm => false;

    public ObservableCollection<TrackActionItem> Actions { get; } = new()
    {
        new("📦", "Add to crate",   TrackActionKind.AddToCrate, "C"),
        new("🏷", "Tag",            TrackActionKind.Tag, "T"),
        new("📦", "New crate…",     TrackActionKind.NewCrate, "⇧C"),
        new("🏷", "New tag…",       TrackActionKind.NewTag, "⇧T"),
        new("★", "Rate… press 0 to 5", TrackActionKind.Rate, "0-5"),
    };

    public int SelectedIndex
    {
        get => _selectedIndex;
        set { if (_selectedIndex == value) return; _selectedIndex = value; Notify(); }
    }

    /// <summary>Open for <paramref name="row"/>. From search, the menu also offers sending every result to the Track List.</summary>
    public void Open(TrackRow row, bool fromSearch = false)
    {
        Row = row;
        Actions.Remove(_addAll);
        if (fromSearch) Actions.Add(_addAll);
        SelectedIndex = 0;
        Notify(nameof(Row));
        Notify(nameof(Title));
        IsOpen = true;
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

    public void Close() => IsOpen = false;

    /// <summary>Esc, a scrim press or the Close button. Esc inside the name field only closes the field (see
    /// <see cref="HandleKey"/>); the scrim and the button close the whole menu.</summary>
    public void Dismiss()
    {
        NewName.Cancel();
        Close();
    }

    public void Back() { }

    public void Confirm() { }

    /// <summary>With the name field open: Enter creates, Esc goes back to the list, every other key is the box's.
    /// Otherwise ↑ ↓ move, Enter fires the highlight, C / T / ⇧C / ⇧T / A / R fire their action directly and a
    /// digit 0 to 5 rates the song and closes. Esc (list) is the router's.</summary>
    public bool HandleKey(Key key, KeyModifiers modifiers)
    {
        if (NewName.IsOpen)
        {
            switch (key)
            {
                case Key.Enter: NewName.Confirm(); return true;
                case Key.Escape: NewName.Cancel(); return true;
                default: return false;
            }
        }

        var shifted = modifiers == KeyModifiers.Shift;
        switch (key)
        {
            case Key.Up: Move(-1); return true;
            case Key.Down: Move(+1); return true;
            case Key.Enter: Commit(); return true;
            case Key.C: Invoke(shifted ? TrackActionKind.NewCrate : TrackActionKind.AddToCrate); return true;
            case Key.T: Invoke(shifted ? TrackActionKind.NewTag : TrackActionKind.Tag); return true;
            case Key.A: Invoke(TrackActionKind.AddAllResults); return true;
            case Key.R: Invoke(TrackActionKind.Rate); return true;
        }

        if (key.Stars() is { } stars && modifiers == KeyModifiers.None)
        {
            Rated?.Invoke(stars);
            Close();
            return true;
        }
        return false;
    }

    private void Notify([CallerMemberName] string? n = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
