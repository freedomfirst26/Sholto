using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Input;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Drives the in-window "Choose Audio Output" picker. <see cref="AskAsync"/> opens it and the
/// returned task completes with the chosen device name, or null if the user cancelled. A press outside the panel
/// cancels only when the user asked for the picker (the current device is connected); when the App needs an answer
/// (first run, the saved device missing) it does nothing, the same rule as the Folders panel.</summary>
public sealed class OutputPickerViewModel : IOutputPickerViewModel
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _isOpen;
    public bool IsOpen
    {
        get => _isOpen;
        private set { if (_isOpen == value) return; _isOpen = value; Notify(); }
    }

    public string Eyebrow => "🔊  AUDIO OUTPUT";
    public ModalTone Tone => ModalTone.Accent;
    public string Title => Headline;
    public string? Subtitle => Subtext;
    public string KeyHint => "↑↓ move · Enter use · Esc cancel";
    public ModalWidth Width => ModalWidth.Narrow;
    public ModalButtons Buttons { get; } = new("Cancel", null, "Use device");

    private ModalScrimClick _scrimClick = ModalScrimClick.Ignored;
    public ModalScrimClick ScrimClick
    {
        get => _scrimClick;
        private set { if (_scrimClick == value) return; _scrimClick = value; Notify(); }
    }

    public bool CapturesText => false;
    public bool CanGoBack => false;
    public bool CanConfirm => Devices.Count > 0;

    public void Dismiss() => Cancel();
    public void Back() { }
    public void Confirm() => Commit();

    /// <summary>↑ ↓ move the highlight. Enter and Esc are the router's.</summary>
    public bool HandleKey(Key key, KeyModifiers modifiers)
    {
        switch (key)
        {
            case Key.Up: Move(-1); return true;
            case Key.Down: Move(+1); return true;
            default: return false;
        }
    }

    public ObservableCollection<OutputDeviceRow> Devices { get; } = new();

    private string _headline = "";
    public string Headline
    {
        get => _headline;
        private set { if (_headline == value) return; _headline = value; Notify(); Notify(nameof(Title)); }
    }

    private string _subtext = "";
    public string Subtext
    {
        get => _subtext;
        private set { if (_subtext == value) return; _subtext = value; Notify(); Notify(nameof(Subtitle)); }
    }

    private int _selectedIndex;
    public int SelectedIndex
    {
        get => _selectedIndex;
        set { if (_selectedIndex == value) return; _selectedIndex = value; Notify(); UpdateSplit(); }
    }

    private bool _splitsCards;
    public bool SplitsCards
    {
        get => _splitsCards;
        private set { if (_splitsCards == value) return; _splitsCards = value; Notify(); }
    }

    private TaskCompletionSource<string?>? _pending;
    // The devices as offered, row for row: a row shows a label, the answer names the device.
    private IReadOnlyList<OutputDeviceChoice> _choices = [];

    /// <summary>Show the picker. Preselects the current device, else the system default, else the first.
    /// The controller's own card is labelled "Controller (card name)"; the answer is still the device's name.
    /// An empty list returns null at once without opening.</summary>
    public Task<string?> AskAsync(IReadOnlyList<OutputDeviceChoice> devices, string? currentName)
    {
        if (devices.Count == 0) return Task.FromResult<string?>(null);

        // A new question supersedes one still open.
        _pending?.TrySetResult(null);

        _choices = devices.ToList();
        Devices.Clear();
        foreach (var d in _choices)
            Devices.Add(new OutputDeviceRow(Label(d), d.IsDefault, d.Name == currentName, IsRecommended: d.IsController));

        bool known = currentName is not null && Devices.Any(r => r.IsCurrent);
        if (currentName is null)
        {
            Headline = "Where should the master mix play?";
            Subtext = "Pick your speakers or audio interface. You can change this later under Settings → Output device…";
        }
        else if (!known)
        {
            Headline = $"“{currentName}” isn't connected";
            Subtext = "Pick another output for the master mix.";
        }
        else
        {
            Headline = "Output device";
            Subtext = "Where the master mix plays.";
        }
        // Asked from the menu: a press outside cancels. Asked by the App: it needs an answer.
        ScrimClick = known ? ModalScrimClick.Dismisses : ModalScrimClick.Ignored;
        Notify(nameof(CanConfirm));

        int index = Devices.ToList().FindIndex(r => r.IsCurrent);
        if (index < 0) index = Devices.ToList().FindIndex(r => r.IsDefault);
        SelectedIndex = index < 0 ? 0 : index;
        UpdateSplit();

        _pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var task = _pending.Task;
        IsOpen = true;
        return task;
    }

    /// <summary>Move the highlight, stopping at the first and last row.</summary>
    public void Move(int delta)
    {
        if (Devices.Count == 0) return;
        SelectedIndex = Math.Clamp(SelectedIndex + delta, 0, Devices.Count - 1);
    }

    /// <summary>Choose the highlighted device and close.</summary>
    public void Commit()
    {
        if (SelectedIndex < 0 || SelectedIndex >= Devices.Count) return;
        Finish(_choices[SelectedIndex].Name);
    }

    private void UpdateSplit() =>
        SplitsCards = _choices.Any(c => c.IsController)
                      && SelectedIndex >= 0 && SelectedIndex < _choices.Count
                      && !_choices[SelectedIndex].IsController;

    private string Label(OutputDeviceChoice choice) =>
        choice.IsController ? $"Controller ({choice.Name})" : choice.Name;

    /// <summary>Close without choosing.</summary>
    public void Cancel() => Finish(null);

    private void Finish(string? result)
    {
        var pending = _pending;
        _pending = null;
        IsOpen = false;
        pending?.TrySetResult(result);
    }

    private void Notify([CallerMemberName] string? n = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
