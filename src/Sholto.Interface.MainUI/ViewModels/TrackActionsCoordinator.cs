using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Interface.MainUI.ViewModels.Naming;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The track action menu, the tag editor and the crate picker. Raises only names the main view
/// model also has, so it relays them verbatim.</summary>
public sealed class TrackActionsCoordinator : ITrackActionsCoordinator
{
    private readonly IOverlayViewModelFactory _overlays;

    public event PropertyChangedEventHandler? PropertyChanged;

    public TrackActionsCoordinator(IOverlayViewModelFactory overlays, TrackActionsViewModel trackActions)
    {
        _overlays = overlays;
        TrackActions = trackActions;
        NewName = overlays.NewName();
        TrackActions.RequestClose += () => IsTrackActionsOpen = false;
        // A name was accepted: the menu has done its job.
        NewName.Created += () => IsTrackActionsOpen = false;
        TrackActions.Invoked += kind =>
        {
            var row = TrackActions.Row;
            if (row is null) { IsTrackActionsOpen = false; return; }
            // The name field opens inside the menu, which stays up until the name is accepted (Esc goes back to the list).
            if (kind is TrackActionKind.NewCrate or TrackActionKind.NewTag)
            {
                NewName.Begin(kind == TrackActionKind.NewCrate ? NewNameKind.Crate : NewNameKind.Tag, row.TrackId);
                return;
            }
            // Rate… waits for a digit (0 to 5), which the window sends; the menu stays up until then.
            if (kind == TrackActionKind.Rate) return;
            IsTrackActionsOpen = false;
            switch (kind)
            {
                case TrackActionKind.Tag:        _ = OpenTagEditorAsync(row); break;
                case TrackActionKind.AddToCrate: _ = OpenCratePickerAsync(row); break;
            }
        };
    }

    public TagEditorViewModel? TagEditor { get; private set; }

    private bool _isTagEditorOpen;
    public bool IsTagEditorOpen
    {
        get => _isTagEditorOpen;
        private set { if (_isTagEditorOpen == value) return; _isTagEditorOpen = value; Notify(); }
    }

    public CratePickerViewModel? CratePicker { get; private set; }

    public bool IsCratePickerOpen => CratePicker?.IsOpen ?? false;

    public TrackActionsViewModel TrackActions { get; }

    public INewNameEntry NewName { get; }

    private bool _isTrackActionsOpen;
    public bool IsTrackActionsOpen
    {
        get => _isTrackActionsOpen;
        private set { if (_isTrackActionsOpen == value) return; _isTrackActionsOpen = value; Notify(); }
    }

    /// <summary>The database is up (the App announces it): build the tag editor and the crate picker, which
    /// read and edit through queries and commands. (The search overlay follows the same event itself.)</summary>
    public void AttachLibrary(bool available)
    {
        if (!available || TagEditor is not null) return;

        TagEditor = _overlays.TagEditor();
        TagEditor.RequestClose += () => IsTagEditorOpen = false;
        Notify(nameof(TagEditor));

        CratePicker = _overlays.CratePicker();
        CratePicker.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(CratePickerViewModel.IsOpen)) Notify(nameof(IsCratePickerOpen));
        };
        Notify(nameof(CratePicker));
    }

    public async Task OpenTagEditorAsync(TrackRow row)
    {
        if (TagEditor is null) return;
        await TagEditor.OpenForAsync(row.TrackId, row.Artist, row.Title);
        IsTagEditorOpen = true;
    }

    public void OpenTrackActions(TrackRow row, bool fromSearch = false)
    {
        NewName.Cancel();
        TrackActions.Open(row, fromSearch);
        IsTrackActionsOpen = true;
    }

    public async Task OpenCratePickerAsync(TrackRow row)
    {
        if (CratePicker is null) return;
        await CratePicker.OpenAsync(row);
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
