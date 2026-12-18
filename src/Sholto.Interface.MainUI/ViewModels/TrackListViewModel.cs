using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The Track List strip and its reorder drag. It subscribes to <see cref="TrackListChanged"/> (the App
/// replays the current list to a late subscriber) and sends the remove and move commands. Events arrive on the
/// UI thread, so state is set directly.</summary>
public sealed class TrackListViewModel : ITrackListViewModel, IEventHandler<TrackListChanged>
{
    private readonly ICommandSender _sender;
    private IReadOnlyList<TrackListSourceChip> _sources = [];
    private int _count;
    private TrackListSortColumn _sortColumn;
    private bool _sortAscending = true;
    private bool _isDragging;
    private int _dropGap;
    private string _dragPath = "";
    private int _dragFrom;
    private int _dragRows;
    private readonly TimeProvider _time;
    private bool _isNamingCrate;
    private string _crateName = "";

    public TrackListViewModel(ICommandSender sender, IEventSubscriber subscriber, TimeProvider? time = null)
    {
        _sender = sender;
        _time = time ?? TimeProvider.System;
        subscriber.Subscribe<TrackListChanged>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<TrackListSourceChip> Sources => _sources;
    public int Count => _count;
    public string CountText => _count == 1 ? "1 song" : $"{_count} songs";
    public bool IsEmpty => _count == 0;
    public bool ShowCountText => _count > 0 && _sources.Count > 1;
    public TrackListSortColumn SortColumn => _sortColumn;
    public bool SortAscending => _sortAscending;
    public string ArtistSortMark => Mark(TrackListSortColumn.Artist);
    public string TitleSortMark => Mark(TrackListSortColumn.Title);
    public string GenreSortMark => Mark(TrackListSortColumn.Genre);
    public string BpmSortMark => Mark(TrackListSortColumn.Bpm);
    public string KeySortMark => Mark(TrackListSortColumn.Key);
    public string TimeSortMark => Mark(TrackListSortColumn.Time);
    public string RatingSortMark => Mark(TrackListSortColumn.Rating);

    private string Mark(TrackListSortColumn column) =>
        _sortColumn != column ? "" : _sortAscending ? "▲" : "▼";

    public void SortBy(TrackListSortColumn column) =>
        _sender.Send(new SortTrackList(column, Ui("column-header", "click")));

    public void RateSong(string? path, int stars)
    {
        if (path is not null) _sender.Send(new SetTrackRating(path, Math.Clamp(stars, 0, 5), Ui("rating", "set")));
    }

    public void ClickStar(string path, int current, int clicked) =>
        _sender.Send(new SetTrackRating(path, current.AfterClick(clicked), Ui("rating", "click")));

    public bool IsDragging => _isDragging;
    public int DropGap => _dropGap;
    public bool IsNamingCrate => _isNamingCrate;
    public bool ShowSaveAsCrate => _count > 0 && !_isNamingCrate;

    public string CrateName
    {
        get => _crateName;
        set
        {
            if (_crateName == value) return;
            _crateName = value;
            Notify();
        }
    }

    public void Handle(in TrackListChanged e)
    {
        var sources = e.Sources;
        _sources = sources.Select(s => new TrackListSourceChip(s)).ToArray();
        _count = e.Count;
        _sortColumn = e.SortColumn;
        _sortAscending = e.SortAscending;
        Notify(nameof(SortColumn));
        Notify(nameof(SortAscending));
        Notify(nameof(ArtistSortMark));
        Notify(nameof(TitleSortMark));
        Notify(nameof(GenreSortMark));
        Notify(nameof(BpmSortMark));
        Notify(nameof(KeySortMark));
        Notify(nameof(TimeSortMark));
        Notify(nameof(RatingSortMark));
        Notify(nameof(Sources));
        Notify(nameof(Count));
        Notify(nameof(CountText));
        Notify(nameof(IsEmpty));
        Notify(nameof(ShowCountText));
        if (_count == 0) CancelSaveAsCrate();
        Notify(nameof(ShowSaveAsCrate));
    }

    public void BeginSaveAsCrate()
    {
        if (_count == 0) return;
        CrateName = $"Session {_time.GetLocalNow():yyyy-MM-dd}";
        SetNaming(true);
    }

    public void ConfirmSaveAsCrate()
    {
        if (!_isNamingCrate || string.IsNullOrWhiteSpace(_crateName)) return;
        _sender.Send(new SaveTrackListAsCrate(_crateName.Trim(), Ui("save-as-crate", "confirm")));
        SetNaming(false);
    }

    public void CancelSaveAsCrate() => SetNaming(false);

    private void SetNaming(bool value)
    {
        if (_isNamingCrate == value) return;
        _isNamingCrate = value;
        Notify(nameof(IsNamingCrate));
        Notify(nameof(ShowSaveAsCrate));
    }

    public void RemoveSource(string sourceKey) =>
        _sender.Send(new RemoveSourceFromTrackList(sourceKey, Ui("chip", "remove")));

    public void RemoveSong(string? path)
    {
        if (path is null) return;
        _sender.Send(new RemoveFromTrackList(path, Ui("library", "delete")));
    }

    public void BeginDrag(string path, int fromIndex, int rowCount)
    {
        _dragPath = path;
        _dragFrom = fromIndex;
        _dragRows = rowCount;
        _dropGap = fromIndex;
        _isDragging = true;
        Notify(nameof(IsDragging));
        Notify(nameof(DropGap));
    }

    public void UpdateDrag(int gap)
    {
        if (!_isDragging) return;
        gap = Math.Clamp(gap, 0, _dragRows);
        if (gap == _dropGap) return;
        _dropGap = gap;
        Notify(nameof(DropGap));
    }

    public bool CompleteDrag()
    {
        if (!_isDragging) return false;
        // A gap below the dragged row's own position shifts by one once the row leaves its place.
        var toIndex = _dropGap > _dragFrom ? _dropGap - 1 : _dropGap;
        var moved = toIndex != _dragFrom;
        if (moved) _sender.Send(new MoveInTrackList(_dragPath, toIndex, Ui("library", "drag")));
        CancelDrag();
        return moved;
    }

    public void CancelDrag()
    {
        if (!_isDragging) return;
        _isDragging = false;
        Notify(nameof(IsDragging));
    }

    private Origin Ui(string control, string gesture) => new(InterfaceIds.MainUI, control, gesture);

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
