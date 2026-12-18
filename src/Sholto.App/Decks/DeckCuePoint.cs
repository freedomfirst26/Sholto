using Microsoft.Extensions.Options;
using Sholto.App.Library;
using Sholto.App.Library.Markers;
using Sholto.Data;

namespace Sholto.App.Decks;

/// <summary>See <see cref="IDeckCuePoint"/>. The cue point and the CUE light are re-derived on every frame tick, so
/// a track that loads, a grid that arrives late or a jog that moves the playhead all show without extra wiring.</summary>
public sealed class DeckCuePoint : IDeckCuePoint, IFrameTickHandler
{
    private const int Decks = 2;
    private const int ClockOrder = 50;   // the App core acts before the interfaces (100+)

    private readonly IDecks _decks;
    private readonly ILibrarySession _library;
    private readonly IAppThread _appThread;
    private readonly IEventPublisher _publisher;
    private readonly CuePointOptions _options;
    private readonly ILog _log;
    private readonly double?[] _saved = new double?[Decks];
    private readonly bool[] _loaded = new bool[Decks];
    private readonly bool[] _previewing = new bool[Decks];
    private readonly bool[] _held = new bool[Decks];
    private readonly double?[] _publishedPosition = new double?[Decks];
    private readonly bool[] _publishedLight = new bool[Decks];
    private ICuePointStore? _store;
    private Task _writes = Task.CompletedTask;

    public DeckCuePoint(
        IDecks decks, ILibrarySession library, IAppThread appThread, IEventPublisher publisher,
        IFrameClock clock, IOptions<CuePointOptions> options, ILog log)
    {
        _decks = decks;
        _library = library;
        _appThread = appThread;
        _publisher = publisher;
        _options = options.Value;
        _log = log;
        _decks.Deck1.LoadStateChanged += s => OnLoadState(0, s);
        _decks.Deck2.LoadStateChanged += s => OnLoadState(1, s);
        clock.Subscribe(this, ClockOrder);
    }

    public void Attach(ICuePointStore store)
    {
        _store = store;
        if (_decks.Deck1.LoadState == DeckLoadState.Loaded) OnLoadState(0, DeckLoadState.Loaded);
        if (_decks.Deck2.LoadState == DeckLoadState.Loaded) OnLoadState(1, DeckLoadState.Loaded);
    }

    public void Press(int deck, bool pressed)
    {
        if ((uint)deck >= Decks) return;
        var session = _decks.DeckFor(deck);
        if (!pressed)
        {
            Release(deck, session);
            return;
        }
        if (_held[deck]) return;   // some firmwares retransmit NoteOn
        _held[deck] = true;
        if (!session.IsLoaded || (_store is not null && !_loaded[deck])) return;

        double cue = CuePositionOf(session);
        if (session.IsPlaying)
        {
            session.TogglePlay();
            session.Transport.SeekRelative(cue - session.PlaybackSeconds);
        }
        else if (Math.Abs(session.PlaybackSeconds - cue) <= _options.AtCueToleranceSec || IsFreshAtStart(deck, session))
        {
            // A fresh track sits at 0 while its default cue is the first downbeat: preview from the cue, not set a new one.
            if (Math.Abs(session.PlaybackSeconds - cue) > _options.AtCueToleranceSec)
                session.Transport.SeekRelative(cue - session.PlaybackSeconds);
            session.TogglePlay();
            _previewing[deck] = session.IsPlaying;   // refused (not playable yet): no preview
        }
        else
        {
            SetCue(deck, session);
        }
        Refresh(deck, session);
    }

    public bool LatchPreview(int deck)
    {
        if ((uint)deck >= Decks || !_previewing[deck]) return false;
        _previewing[deck] = false;   // the release now finds no preview: the deck plays on
        return true;
    }

    public void OnFrame(DateTime now)
    {
        for (var deck = 0; deck < Decks; deck++) Refresh(deck, _decks.DeckFor(deck), now);
    }

    private void Release(int deck, IDeckSession session)
    {
        _held[deck] = false;
        if (!_previewing[deck]) return;
        _previewing[deck] = false;
        if (session.IsPlaying) session.TogglePlay();
        session.Transport.SeekRelative(CuePositionOf(session) - session.PlaybackSeconds);
        Refresh(deck, session);
    }

    /// <summary>A track with no saved cue point whose playhead is still at the very start: it has never been cued or played.</summary>
    private bool IsFreshAtStart(int deck, IDeckSession session) =>
        _saved[deck] is null && session.PlaybackSeconds <= _options.AtCueToleranceSec;

    private void SetCue(int deck, IDeckSession session)
    {
        double position = PositionToSave(session);
        _saved[deck] = position;
        var store = _store;
        var trackId = TrackIdOf(session);
        if (store is null || trackId == Guid.Empty) return;
        _writes = ChainAsync(_writes, () => store.SetAsync(trackId, position));
    }

    private double PositionToSave(IDeckSession session)
    {
        double playhead = session.PlaybackSeconds;
        var grid = session.SectionGrid;
        if (!_options.SnapToBeat || grid.IsEmpty) return playhead;
        return Math.Max(0, grid.BeatAt(grid.NearestBeatIndex(playhead)));
    }

    /// <summary>The saved cue point, else the first downbeat, else the start of the track.</summary>
    private double CuePositionOf(IDeckSession session)
    {
        int deck = session.Index;
        if (_saved[deck] is { } saved) return saved;
        var grid = session.SectionGrid;
        return grid.IsEmpty ? 0 : Math.Max(0, grid.FirstDownbeatSec);
    }

    private void Refresh(int deck, IDeckSession session) => Refresh(deck, session, DateTime.UtcNow);

    private void Refresh(int deck, IDeckSession session, DateTime now)
    {
        double? position = session.IsLoaded ? CuePositionOf(session) : null;
        if (position != _publishedPosition[deck])
        {
            _publishedPosition[deck] = position;
            _publisher.Publish(new DeckCuePointChanged(deck, position));
        }
        bool light = LightOn(deck, session, position, now);
        if (light != _publishedLight[deck])
        {
            _publishedLight[deck] = light;
            _publisher.Publish(new DeckCueLightChanged(deck, light));
        }
    }

    /// <summary>Off with no track or while playing; lit while previewing or paused on the cue point; blinking while
    /// paused anywhere else.</summary>
    private bool LightOn(int deck, IDeckSession session, double? cue, DateTime now)
    {
        if (cue is not { } c) return false;
        if (_previewing[deck]) return true;
        if (session.IsPlaying) return false;
        if (Math.Abs(session.PlaybackSeconds - c) <= _options.AtCueToleranceSec) return true;
        long halfPeriods = (long)(now.Ticks / (_options.BlinkHalfPeriodMs * TimeSpan.TicksPerMillisecond));
        return (halfPeriods & 1L) == 0;
    }

    private void OnLoadState(int deck, DeckLoadState state)
    {
        if (state is DeckLoadState.Loading or DeckLoadState.Idle or DeckLoadState.Failed)
        {
            _loaded[deck] = false;
            _saved[deck] = null;
            _previewing[deck] = false;
            return;
        }
        if (state != DeckLoadState.Loaded) return;
        _loaded[deck] = false;
        _saved[deck] = null;
        _ = LoadForDeckAsync(deck);
    }

    private async Task LoadForDeckAsync(int deck)
    {
        try
        {
            var store = _store;
            if (store is null) return;
            var session = _decks.DeckFor(deck);
            var trackId = TrackIdOf(session);
            if (trackId == Guid.Empty) return;
            await _writes;   // a cue point set just before this load must be read back
            var saved = await store.GetAsync(trackId);
            await _appThread.InvokeAsync(() =>
            {
                // Another track may have started loading while the store answered.
                if (TrackIdOf(session) != trackId) return;
                _saved[deck] = saved;
                _loaded[deck] = true;
            });
        }
        catch (Exception ex)
        {
            // CUE stays locked: a press must not overwrite a cue point that could not be read.
            _log.Error($"load failed: {ex.Message}");
        }
    }

    private async Task ChainAsync(Task previous, Func<Task> write)
    {
        await previous;   // never faults: every link catches
        try
        {
            await write();
        }
        catch (Exception ex)
        {
            _log.Error($"save failed: {ex.Message}");
        }
    }

    private Guid TrackIdOf(IDeckSession session) =>
        session.LoadedTrack is { } track ? _library.TrackIdFor(track.FilePath) : Guid.Empty;
}
