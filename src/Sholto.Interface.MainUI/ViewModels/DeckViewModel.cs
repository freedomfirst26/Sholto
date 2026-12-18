using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The deck as the screen shows it: a projection of the App's deck events. It subscribes to the
/// events for its deck, caches what it displays, and turns each event into the property notifications the
/// bindings need. It keeps what is Avalonia-facing (brushes, the disc ring colour and opacity, the disc
/// angle, display strings). It decides nothing: every action on screen is a command sent through
/// <see cref="ICommandSender"/>, and the App answers with events.
/// <para>Events are published on the app thread, which is the UI thread, so handlers update directly. The
/// per-frame <see cref="DeckFrame"/> handler allocates nothing: it compares, stores and notifies through
/// cached <see cref="PropertyChangedEventArgs"/>.</para></summary>
public sealed class DeckViewModel :
    IDeckViewModel,
    INotifyPropertyChanged,
    IEventHandler<DeckFrame>,
    IEventHandler<DeckContentChanged>,
    IEventHandler<DeckSectionsChanged>,
    IEventHandler<DeckTempoChanged>,
    IEventHandler<DeckLoopChanged>,
    IEventHandler<DeckEditChanged>,
    IEventHandler<DeckMarkersChanged>,
    IEventHandler<DeckCuePointChanged>,
    IEventHandler<DeckMixChanged>,
    IEventHandler<DeckPlayStateChanged>,
    IEventHandler<StemMuteChanged>,
    IEventHandler<StemLevelChanged>,
    IEventHandler<EchoChanged>,
    IEventHandler<RollChanged>,
    IEventHandler<CrushChanged>,
    IEventHandler<TransChanged>,
    IEventHandler<BeatFxLengthChanged>,
    IEventHandler<HeadphoneCueChanged>,
    IEventHandler<VocalClashSpansChanged>,
    IEventHandler<VocalClashWarning>
{
    private readonly int _deck;
    // One PropertyChangedEventArgs per property name, so the per-frame notifications allocate nothing.
    private readonly Dictionary<string, PropertyChangedEventArgs> _args = [];

    // The disc bloom's smoothing state; the same instance for the life of the view model.
    private readonly IDiscBloom _bloom;
    private readonly IDeckTuneEditorCommands _editor;
    private readonly IDeckChipLevels _chips;
    private readonly IDeckRingColour _ring;
    private readonly IDeckTempoDisplay _tempo;
    private readonly IDeckAnalysisDisplay _display;
    private readonly IDeckSectionMap _sectionMap;
    private readonly IDeckGridFitDisplay _gridFit;

    // Property names announced together, in the order the bindings are told.
    private readonly string[] _contentNames =
    [
        nameof(Analysis), nameof(Peaks), nameof(GridPeaks), nameof(VocalRegions), nameof(BeatTimes),
        nameof(DownbeatTimes), nameof(HasAnalysis), nameof(HasStems), nameof(ShowStemsStatus), nameof(StemsQueued), nameof(StemsSeparating),
        nameof(StemsLoading), nameof(StemsFailed), nameof(StemsNotInstalled), nameof(StemsStatusText), nameof(StemsStatusTip), nameof(Camelot), nameof(HasKey), nameof(KeyBrush)
    ];
    private readonly string[] _sectionNames =
    [
        nameof(Sections), nameof(PhraseGrid), nameof(FirstDownbeatSec), nameof(BarPeriodSec), nameof(TotalBars),
        nameof(HasSections), nameof(SectionMapVisible)
    ];
    private readonly string[] _tempoNames =
    [
        nameof(SourceBpm), nameof(HasBpm), nameof(BpmMultiplier), nameof(EffectiveBpm), nameof(BpmDisplay),
        nameof(BpmDisplayShort), nameof(OriginalBpmDisplay), nameof(OriginalBpmShort), nameof(IsTempoShifted),
        nameof(WasMagnetAdjusted), nameof(ShowOriginalBpm), nameof(TempoRangeDisplay)
    ];
    private readonly string[] _mixNames = [nameof(ChannelGain), nameof(GainKnown), nameof(EffectiveGain), nameof(IsMuted)];
    private readonly string[] _stemActiveNames = [nameof(DrumsActive), nameof(VocalsActive), nameof(InstrumentalActive)];
    private readonly string[] _stemOpacityNames =
        [nameof(DrumsChipOpacity), nameof(VocalsChipOpacity), nameof(InstrumentalChipOpacity)];

    // ---- What the App last told us ------------------------------------------------------------
    private DeckTrack? _loadedTrack;
    private DeckLoadState _loadState = DeckLoadState.Idle;
    private bool _isLoaded;

    private PlayPhase _playState = PlayPhase.Stopped;
    private bool _endFlashOn;
    private double _playPosition;
    private double _playbackSeconds;
    private double _playbackSpeed = 1.0;
    private bool _isScrubbing;
    private bool _isScratching;
    private double _magneticGlowSec = -1;

    private bool _isLooping;
    private double _loopStartSec;
    private double _loopEndSec;

    private bool _editOpen;
    private bool _gridEditActive;
    private bool _isGridNudged;

    private double[] _markerSecs = [];
    private double? _cuePointSec;
    private VocalClashSpan[] _clashSpans = [];
    private bool _clashNow;

    private DeckMixChanged _mix;

    private bool _cueActive;
    private bool _echoActive;
    private bool _rollActive;
    private bool _crushActive;
    private bool _transActive;
    // The effect the chip describes: the last one pressed (or whose length changed). Icon and label both come from
    // the per-effect active flags plus this one id, so they cannot disagree.
    private string _fxCurrent = "";
    private readonly Dictionary<string, double> _fxBeats = [];
    private readonly IFrameClock _clock;
    private readonly TimeSpan _beatFxLabelLinger;
    private DateTime _beatFxLabelAt = DateTime.MinValue;
    private bool _beatFxLabelShown;

    public event PropertyChangedEventHandler? PropertyChanged;

    public DeckViewModel(
        int deck, IEventSubscriber subscriber, IDiscBloomFactory bloomFactory,
        IDeckTuneEditorCommands editor, IDeckChipLevels chips, IDeckRingColour ring,
        IDeckTempoDisplay tempo, IDeckAnalysisDisplay display, IDeckSectionMap sectionMap,
        IDeckGridFitDisplay gridFit, IFrameClock clock, double beatFxLabelLingerSeconds, double devicePixelsPerDetailColumn, double minifyAboveColumnsPerDevicePixel)
    {
        DevicePixelsPerDetailColumn = devicePixelsPerDetailColumn;
        MinifyAboveColumnsPerDevicePixel = minifyAboveColumnsPerDevicePixel;
        _clock = clock;
        _beatFxLabelLinger = TimeSpan.FromSeconds(beatFxLabelLingerSeconds);
        _deck = deck;
        _bloom = bloomFactory.Create();
        _editor = editor;
        _chips = chips;
        _ring = ring;
        _tempo = tempo;
        _display = display;
        _sectionMap = sectionMap;
        _gridFit = gridFit;
        _gridFit.Changed += () => Notify(nameof(GridFitMarks));

        // Each subscribe replays the current state, so a view model built late shows the real picture.
        // Every field above is assigned first: the replay calls the handlers synchronously.
        subscriber.Subscribe<DeckContentChanged>(this);
        subscriber.Subscribe<DeckSectionsChanged>(this);
        subscriber.Subscribe<DeckTempoChanged>(this);
        subscriber.Subscribe<DeckLoopChanged>(this);
        subscriber.Subscribe<DeckEditChanged>(this);
        subscriber.Subscribe<DeckMarkersChanged>(this);
        subscriber.Subscribe<DeckCuePointChanged>(this);
        subscriber.Subscribe<DeckMixChanged>(this);
        subscriber.Subscribe<DeckPlayStateChanged>(this);
        subscriber.Subscribe<StemMuteChanged>(this);
        subscriber.Subscribe<StemLevelChanged>(this);
        subscriber.Subscribe<EchoChanged>(this);
        subscriber.Subscribe<RollChanged>(this);
        subscriber.Subscribe<CrushChanged>(this);
        subscriber.Subscribe<TransChanged>(this);
        subscriber.Subscribe<BeatFxLengthChanged>(this);
        subscriber.Subscribe<HeadphoneCueChanged>(this);
        subscriber.Subscribe<DeckFrame>(this);
        subscriber.Subscribe<VocalClashSpansChanged>(this);
        subscriber.Subscribe<VocalClashWarning>(this);
    }

    // ---- Actions: each one is a command (sent by the tune-editor commands) ----------------------
    public void ToggleEditor() => _editor.ToggleEditor();
    public void CloseEditor() => _editor.CloseEditor();
    public void ChangeBpm(BpmMultiplierOp op) => _editor.ChangeBpm(op);
    public void AdjustBpm(double delta) => _editor.AdjustBpm(delta);
    public void NudgeGridFine(double seconds) => _editor.NudgeGridFine(seconds);
    public void NudgeGrid(int beats) => _editor.NudgeGrid(beats);
    public void ResetToAnalysis() => _editor.ResetToAnalysis();
    public void ClickGrid(double seconds) => _editor.ClickGrid(seconds);

    // ---- Events: the App tells us -------------------------------------------------------------
    /// <summary>The hot path (once per frame per deck): compare, store, notify only what moved.</summary>
    void IEventHandler<DeckFrame>.Handle(in DeckFrame e)
    {
        if (e.Deck != _deck) return;

        RefreshBeatFxLabel();
        if (e.PlaybackSpeed != _playbackSpeed)
        {
            _playbackSpeed = e.PlaybackSpeed;
            Notify(nameof(PlaybackSpeed));
        }
        if (e.IsScrubbing != _isScrubbing)
        {
            _isScrubbing = e.IsScrubbing;
            Notify(nameof(IsScrubbing));
        }
        if (e.IsScratching != _isScratching)
        {
            _isScratching = e.IsScratching;
            Notify(nameof(IsScratching));
        }
        if (e.MagneticGlowSec != _magneticGlowSec)
        {
            _magneticGlowSec = e.MagneticGlowSec;
            Notify(nameof(MagneticGlowSec));
        }
        if (e.PlayPosition != _playPosition || e.PlaybackSeconds != _playbackSeconds)
        {
            _playPosition = e.PlayPosition;
            _playbackSeconds = e.PlaybackSeconds;
            OnPlayPositionChanged();
        }
        // Every frame, not only when the playhead moved: a paused deck's glows settle onto the playhead's
        // value, and an emptied deck's glows fade out. Allocates nothing (see DiscBloom).
        _bloom.Advance(EqLow, EqMid, EqHigh);
    }

    private void OnPlayPositionChanged()
    {
        Notify(nameof(PlayPosition));
        Notify(nameof(DiscAngle));
        if (_ring.MoveTo(_playPosition)) Notify(nameof(DiscRingBrush));
    }

    void IEventHandler<DeckContentChanged>.Handle(in DeckContentChanged e)
    {
        if (e.Deck != _deck) return;
        var loadStateChanged = e.LoadState != _loadState;
        var loadedChanged = e.IsLoaded != _isLoaded;
        _loadedTrack = e.Track;
        _loadState = e.LoadState;
        _isLoaded = e.IsLoaded;
        _display.Set(e.Analysis);

        // The content event fires for the load itself and for each analysis step that lands, so everything
        // derived from the track or its analysis is re-announced. Cheap: it happens a few times per load.
        Notify(nameof(LoadedTrack));
        if (loadStateChanged)
        {
            Notify(nameof(LoadState));
            Notify(nameof(InfoOpacity));
        }
        if (loadedChanged) Notify(nameof(IsLoaded));
        Notify(nameof(CanPlay));
        foreach (var name in _contentNames) Notify(name);
        UpdateGridFit();
    }

    void IEventHandler<DeckSectionsChanged>.Handle(in DeckSectionsChanged e)
    {
        if (e.Deck != _deck) return;
        _sectionMap.Apply(e);
        foreach (var name in _sectionNames) Notify(name);
        UpdateGridFit();
    }

    private void UpdateGridFit() =>
        _gridFit.Update(_display.RawBeatTimes, _sectionMap.FirstDownbeatSec, _sectionMap.BarPeriodSec, _sectionMap.TotalBars);

    void IEventHandler<DeckTempoChanged>.Handle(in DeckTempoChanged e)
    {
        if (e.Deck != _deck) return;
        _tempo.Apply(e);
        foreach (var name in _tempoNames) Notify(name);
    }

    void IEventHandler<DeckLoopChanged>.Handle(in DeckLoopChanged e)
    {
        if (e.Deck != _deck) return;
        _isLooping = e.Active;
        _loopStartSec = e.StartSec;
        _loopEndSec = e.EndSec;
        Notify(nameof(IsLooping));
        Notify(nameof(LoopStartSec));
        Notify(nameof(LoopEndSec));
    }

    void IEventHandler<DeckEditChanged>.Handle(in DeckEditChanged e)
    {
        if (e.Deck != _deck) return;
        _editOpen = e.EditOpen;
        _gridEditActive = e.GridEditActive;
        _isGridNudged = e.IsGridNudged;
        Notify(nameof(EditOpen));
        Notify(nameof(GridTuneActive));
        Notify(nameof(GridEditActive));
        Notify(nameof(IsGridNudged));
    }

    void IEventHandler<DeckMarkersChanged>.Handle(in DeckMarkersChanged e)
    {
        if (e.Deck != _deck) return;
        _markerSecs = e.Markers;
        Notify(nameof(MarkerSecs));
    }

    void IEventHandler<DeckCuePointChanged>.Handle(in DeckCuePointChanged e)
    {
        if (e.Deck != _deck) return;
        _cuePointSec = e.PositionSec;
        Notify(nameof(CuePointSec));
    }

    void IEventHandler<VocalClashSpansChanged>.Handle(in VocalClashSpansChanged e)
    {
        if (e.Deck != _deck) return;
        _clashSpans = e.Spans;
        Notify(nameof(ClashSpans));
    }

    void IEventHandler<VocalClashWarning>.Handle(in VocalClashWarning e)
    {
        var now = e.State == VocalClashState.Now;
        if (now == _clashNow) return;
        _clashNow = now;
        Notify(nameof(ClashNow));
    }

    void IEventHandler<DeckMixChanged>.Handle(in DeckMixChanged e)
    {
        if (e.Deck != _deck) return;
        _mix = e;
        foreach (var name in _mixNames) Notify(name);
    }

    void IEventHandler<DeckPlayStateChanged>.Handle(in DeckPlayStateChanged e)
    {
        if (e.Deck != _deck) return;
        var wasPlaying = IsPlaying;
        var stateChanged = e.Phase != _playState;
        _playState = e.Phase;
        _endFlashOn = e.EndFlashOn;
        if (wasPlaying != IsPlaying) Notify(nameof(IsPlaying));
        if (stateChanged) Notify(nameof(PlayState));
        Notify(nameof(DiscRingOpacity));
    }

    void IEventHandler<StemMuteChanged>.Handle(in StemMuteChanged e)
    {
        if (e.Deck != _deck || !_chips.SetActive(e.Stem, !e.Muted)) return;
        Notify(_stemActiveNames[e.Stem]);
        Notify(_stemOpacityNames[e.Stem]);
    }

    // A knob sweep sends many levels; the chip only repaints when its opacity actually moves (the App
    // already drops sub-0.0001 changes before publishing).
    void IEventHandler<StemLevelChanged>.Handle(in StemLevelChanged e)
    {
        if (e.Deck == _deck && _chips.SetLevel(e.Stem, e.Level)) Notify(_stemOpacityNames[e.Stem]);
    }

    void IEventHandler<EchoChanged>.Handle(in EchoChanged e)
    {
        if (e.Deck != _deck) return;
        _echoActive = e.On;
        Notify(nameof(EchoActive));
        FxToggled("echo", e.On);
    }

    void IEventHandler<RollChanged>.Handle(in RollChanged e)
    {
        if (e.Deck != _deck) return;
        _rollActive = e.On;
        Notify(nameof(RollActive));
        FxToggled("roll", e.On);
    }

    void IEventHandler<CrushChanged>.Handle(in CrushChanged e)
    {
        if (e.Deck != _deck) return;
        _crushActive = e.On;
        Notify(nameof(CrushActive));
        FxToggled("crush", e.On);
    }

    void IEventHandler<TransChanged>.Handle(in TransChanged e)
    {
        if (e.Deck != _deck) return;
        _transActive = e.On;
        Notify(nameof(TransActive));
        FxToggled("trans", e.On);
    }

    void IEventHandler<BeatFxLengthChanged>.Handle(in BeatFxLengthChanged e)
    {
        if (e.Deck != _deck) return;
        _fxBeats[e.EffectId] = e.Beats;
        _fxCurrent = e.EffectId;
        _beatFxLabelAt = _clock.Now;
        Notify(nameof(BeatFxLabel));
        RefreshBeatFxLabel();
    }

    /// <summary>A press makes that effect the current one; a release only starts the linger, and only for the current
    /// effect (an earlier pad's late release must not clear or retitle the chip for the newer one).</summary>
    private void FxToggled(string effectId, bool on)
    {
        if (on)
        {
            _fxCurrent = effectId;
            _beatFxLabelAt = _clock.Now;
        }
        else if (_fxCurrent == effectId)
        {
            foreach (var other in FxIds)
                if (other != effectId && IsFxActive(other)) { _fxCurrent = other; break; }
            _beatFxLabelAt = _clock.Now;
        }
        Notify(nameof(BeatFxLabel));
        RefreshBeatFxLabel();
    }

    private readonly string[] FxIds = ["echo", "roll", "crush", "trans"];

    private bool IsFxActive(string effectId) => effectId switch
    {
        "echo" => _echoActive,
        "roll" => _rollActive,
        "crush" => _crushActive,
        "trans" => _transActive,
        _ => false,
    };

    /// <summary>Tells the bindings when <see cref="HasBeatFxLabel"/> flipped (it also changes with time).</summary>
    private void RefreshBeatFxLabel()
    {
        var shown = HasBeatFxLabel;
        if (shown == _beatFxLabelShown) return;
        _beatFxLabelShown = shown;
        Notify(nameof(HasBeatFxLabel));
    }

    private string EffectName(string effectId) => effectId switch
    {
        "echo" => "Echo",
        "roll" => "Roll",
        "trans" => "Trans",
        "crush" => "Crush",
        _ => effectId,
    };

    /// <summary>A beat length as a DJ reads it: 1/4 for a quarter beat, 2 beats for two.</summary>
    private string FormatBeats(double beats) =>
        beats >= 1.0 ? (beats == 1.0 ? "1 beat" : $"{beats:0.##} beats") : $"1/{Math.Round(1.0 / beats):0}";

    void IEventHandler<HeadphoneCueChanged>.Handle(in HeadphoneCueChanged e)
    {
        if (e.Deck != _deck) return;
        _cueActive = e.On;
        Notify(nameof(CueActive));
    }

    // ---- Grid, loop ---------------------------------------------------------------------------
    /// <summary>True after the user has tapped at least one nudge on this deck's grid. The waveform uses
    /// this to recolour the loop band.</summary>
    public bool IsGridNudged => _isGridNudged;

    public bool GridEditActive => _gridEditActive;

    /// <summary>True while a beat-loop is engaged on this deck.</summary>
    public bool IsLooping => _isLooping;

    /// <summary>Loop-in point in seconds, or null when not looping. Bound to the waveform's loop band.</summary>
    public double? LoopStartSec => _isLooping ? _loopStartSec : null;

    /// <summary>Loop-out point in seconds, or null when not looping.</summary>
    public double? LoopEndSec => _isLooping ? _loopEndSec : null;

    // ---- Transport ----------------------------------------------------------------------------
    public DeckTrack? LoadedTrack => _loadedTrack;

    public bool IsPlaying => _playState != PlayPhase.Stopped;

    /// <summary>Transport state: Stopped when not playing, Ending in the last stretch, else Playing.</summary>
    public PlayPhase PlayState => _playState;

    /// <summary>Disc-ring opacity: solid (1.0) normally; flashes 1.0 / 0.35 in sync with the controller
    /// light while the track is Ending (both follow the App's frame-clock flash phase, carried on
    /// <see cref="DeckPlayStateChanged"/>). Bound by the DiscRing in the view.</summary>
    public double DiscRingOpacity =>
        _playState == PlayPhase.Ending ? (_endFlashOn ? 1.0 : 0.35) : 1.0;

    /// <summary>Playhead as a fraction of the track, 0 to 1.</summary>
    public double PlayPosition => _playPosition;

    public Avalonia.Media.IBrush DiscRingBrush => _ring.Brush;

    /// <summary>Rotation angle (degrees) for the deck disc overlay. One revolution per bar (4 beats):
    /// matches the feel of a vinyl turntable at the song's tempo.</summary>
    public double DiscAngle
    {
        get
        {
            if (Analysis is not { HasBasic: true, Bpm: > 0 } a) return 0;
            double secondsPerBar = 60.0 / a.Bpm * 4;
            return (_playbackSeconds / secondsPerBar) * 360.0;
        }
    }

    // ---- Analysis-derived display (see IDeckAnalysisDisplay) ----------------------------------
    public DeckAnalysis? Analysis => _display.Analysis;
    public WaveformPeaks Peaks => _display.Peaks;
    public WaveformPeaks GridPeaks => _display.GridPeaks;
    public IReadOnlyList<VocalRegion>? VocalRegions => _display.VocalRegions;
    public double[] BeatTimes => _display.BeatTimes;
    public double[] DownbeatTimes => _display.DownbeatTimes;
    public bool HasAnalysis => _display.HasAnalysis;

    /// <summary>Debug: the bars whose detected beats sit off the grid, marked on the waveform; empty unless the debug setting is on.</summary>
    public (double Start, double End)[] GridFitMarks => _gridFit.Marks;
    public bool HasStems => _display.HasStems;

    // The stems status chip: stands in the stem-chip slot until the stems land (then HasStems takes over).
    public bool ShowStemsStatus => !HasStems && _display.StemsStatus.State is not (StemsState.None or StemsState.Ready);
    public bool StemsQueued => ShowStemsStatus && _display.StemsStatus.State == StemsState.Queued;
    public bool StemsSeparating => ShowStemsStatus && _display.StemsStatus.State == StemsState.Separating;
    public bool StemsLoading => ShowStemsStatus && _display.StemsStatus.State == StemsState.Loading;
    public bool StemsFailed => ShowStemsStatus && _display.StemsStatus.State == StemsState.Failed;
    public bool StemsNotInstalled => ShowStemsStatus && _display.StemsStatus.State == StemsState.NotInstalled;
    public string StemsStatusText => _display.StemsStatus switch
    {
        { State: StemsState.Queued } => "queued",
        { State: StemsState.Separating, Percent: var p } => $"separating {p}%",
        { State: StemsState.Loading } => "loading",
        { State: StemsState.Failed } => "failed",
        { State: StemsState.NotInstalled } => "not installed",
        _ => "",
    };
    public string StemsStatusTip => _display.StemsStatus switch
    {
        { State: StemsState.Queued } => "Stems: waiting to start",
        { State: StemsState.Separating, Percent: var p } => $"Stems: separating the track, {p}%",
        { State: StemsState.Loading } => "Stems: separated, loading the stem files",
        { State: StemsState.Failed, Detail: { Length: > 0 } d } => $"Stems failed: {d}",
        { State: StemsState.Failed } => "Stems failed",
        { State: StemsState.NotInstalled } => "Stems: the stem worker is not installed",
        _ => "",
    };
    public bool HasKey => _display.HasKey;
    public string Camelot => _display.Camelot;
    public Avalonia.Media.IBrush KeyBrush => _display.KeyBrush;

    /// <summary>The three glow opacities behind the BPM, smoothed from the band energies at the playhead.
    /// The same instance always; it raises its own <c>Changed</c> when a glow visibly moves.</summary>
    public IDiscBloomLevels Bloom => _bloom;

    public float EqLow => _display.LowAt(_playPosition);
    public float EqMid => _display.MidAt(_playPosition);
    public float EqHigh => _display.HighAt(_playPosition);

    /// <summary>Marker positions on the loaded track, in seconds, rendered as flags on the waveform.</summary>
    public double[] MarkerSecs => _markerSecs;

    /// <summary>The deck's cue point in seconds (the transport CUE button's), flagged on the waveform and minimap; null with no track.</summary>
    public double? CuePointSec => _cuePointSec;

    /// <summary>Where this deck's vocal will overlap the other deck's, in this deck's track seconds; hatched on the waveform.</summary>
    public VocalClashSpan[] ClashSpans => _clashSpans;

    /// <summary>Both audible vocals overlap right now: the waveform shows the pulsing frame.</summary>
    public bool ClashNow => _clashNow;

    // ---- Song sections (see IDeckSectionMap) --------------------------------------------------
    public IReadOnlyList<DeckSection> Sections => _sectionMap.Sections;
    public DeckPhraseGrid PhraseGrid => _sectionMap.PhraseGrid;
    public double FirstDownbeatSec => _sectionMap.FirstDownbeatSec;
    public double BarPeriodSec => _sectionMap.BarPeriodSec;
    public int TotalBars => _sectionMap.TotalBars;
    public bool HasSections => _sectionMap.HasSections;
    public bool SectionMapEnabled => _sectionMap.Enabled;
    public bool SectionMapVisible => _sectionMap.Visible;

    // ---- BPM and tempo display (see IDeckTempoDisplay) ----------------------------------------
    public double SourceBpm => _tempo.SourceBpm;
    public double BpmMultiplier => _tempo.BpmMultiplier;
    public double EffectiveBpm => _tempo.EffectiveBpm;
    public bool HasBpm => _tempo.HasBpm;
    public bool IsTempoShifted => _tempo.IsTempoShifted;
    public bool WasMagnetAdjusted => _tempo.WasMagnetAdjusted;
    public bool ShowOriginalBpm => _tempo.ShowOriginalBpm;
    public string BpmDisplay => _tempo.BpmDisplay;
    public string BpmDisplayShort => _tempo.BpmDisplayShort;
    public string OriginalBpmDisplay => _tempo.OriginalBpmDisplay;
    public string OriginalBpmShort => _tempo.OriginalBpmShort;
    public string TempoRangeDisplay => _tempo.TempoRangeDisplay;

    // ---- Tune editor (swing-out from the BPM) -------------------------------------------------
    public bool EditOpen => _editOpen;

    /// <summary>True while the tune editor is open: the only state in which the keyboard tempo/grid keys
    /// work and the waveform grid is emphasised.</summary>
    public bool GridTuneActive => _editOpen;

    /// <summary>Live playback speed multiplier (1.0 = unity). Bound to the waveform so its visual width
    /// compresses/stretches with the tempo fader and the half/double button.</summary>
    public double PlaybackSpeed => _playbackSpeed;

    /// <summary>Device pixels one waveform detail column is drawn across (from the waveform style options; fixed for the run).</summary>
    public double DevicePixelsPerDetailColumn { get; }

    /// <summary>Bake columns per device pixel above which the waveform blit averages instead of sampling the nearest.</summary>
    public double MinifyAboveColumnsPerDevicePixel { get; }

    /// <summary>Seconds of the track played so far, as the App last reported (not notified: read it when needed).</summary>
    public double PlaybackSeconds => _playbackSeconds;

    // ---- Load ---------------------------------------------------------------------------------
    public DeckLoadState LoadState => _loadState;

    /// <summary>Opacity for the deck's Info component (disc, title, BPM, key, stem chips): dimmed while
    /// the track is still loading, full once <see cref="DeckLoadState.Loaded"/>. The waveform component
    /// stays at full opacity throughout.</summary>
    public double InfoOpacity => LoadState == DeckLoadState.Loaded ? 1.0 : LoadingInfoOpacity;

    /// <summary>Info opacity while a track is loading/idle (0.3 = 70% transparent).</summary>
    private const double LoadingInfoOpacity = 0.3;

    /// <summary>Re-emit theme-derived bindings after a theme switch.</summary>
    public void RefreshThemeBindings()
    {
        Notify(nameof(KeyBrush));
        _ring.Recompute(_playPosition);
        Notify(nameof(DiscRingBrush));
    }

    /// <summary>True when the deck is allowed to start playback: loaded AND basic analysis (beat grid) present.</summary>
    public bool CanPlay => _loadState == DeckLoadState.Loaded && HasAnalysis;

    /// <summary>The deck holds a track (during a load, still the previous one until the new samples land).</summary>
    public bool IsLoaded => _isLoaded;

    // ---- Stems (see IDeckChipLevels) ----------------------------------------------------------
    public bool VocalsActive => _chips.VocalsActive;
    public bool InstrumentalActive => _chips.InstrumentalActive;
    public bool DrumsActive => _chips.DrumsActive;
    public double DrumsChipOpacity => _chips.DrumsChipOpacity;
    public double VocalsChipOpacity => _chips.VocalsChipOpacity;
    public double InstrumentalChipOpacity => _chips.InstrumentalChipOpacity;
    public double StemChipMinOpacity => _chips.MinOpacity;

    // ---- Performance flags --------------------------------------------------------------------
    /// <summary>True while the user is actively turning the jog wheel on this deck. Drives the full-height
    /// green guide line.</summary>
    public bool IsScrubbing => _isScrubbing;

    /// <summary>True while a platter scratch is in flight on this deck.</summary>
    public bool IsScratching => _isScratching;

    /// <summary>Time of the beat that should glow green (magnetism active), or -1 = off.</summary>
    public double MagneticGlowSec => _magneticGlowSec;

    // ---- Mixer, cue, echo ---------------------------------------------------------------------
    /// <summary>Channel fader 0..1, or null until the fader is measured.</summary>
    public double? ChannelGain => _mix.GainKnown ? _mix.ChannelGain : null;

    /// <summary>False until the channel fader has been measured. The waveform hides the gain line and the
    /// mute tint until then: we don't render a value we haven't measured.</summary>
    public bool GainKnown => _mix.GainKnown;

    /// <summary>Headphone cue (PFL) membership.</summary>
    public bool CueActive => _cueActive;

    /// <summary>Combined channel x crossfade gain, 0..1 (0 when unmeasured). Used to draw the gain line on
    /// the waveform, but only when <see cref="GainKnown"/>.</summary>
    public double EffectiveGain => _mix.EffectiveGain;

    /// <summary>The deck's beat-synced echo on/off state.</summary>
    public bool EchoActive => _echoActive;

    /// <summary>True while the deck's beat-repeat roll is engaged (the pad is held).</summary>
    public bool RollActive => _rollActive;

    /// <summary>True while the deck's bitcrusher is engaged (the pad is held).</summary>
    public bool CrushActive => _crushActive;

    /// <summary>True while the deck's trans (beat gate) is engaged (the pad is held).</summary>
    public bool TransActive => _transActive;

    /// <summary>The selected beat effect and its length, e.g. "Echo 1/2"; empty until a beat effect has been used.</summary>
    public string BeatFxLabel => _fxCurrent.Length == 0 ? ""
        : _fxBeats.TryGetValue(_fxCurrent, out var beats) ? $"{EffectName(_fxCurrent)} {FormatBeats(beats)}" : EffectName(_fxCurrent);

    /// <summary>True while echo, roll or trans is on, or for a short linger after the length last changed
    /// (so BEAT arrows give feedback with no pad held). Crush shows just its name (it has no length).</summary>
    public bool HasBeatFxLabel =>
        _fxCurrent.Length > 0 && (IsFxActive(_fxCurrent) || _clock.Now - _beatFxLabelAt < _beatFxLabelLinger);

    /// <summary>True when the deck is measured AND effectively silent. Drives the red mute tint.</summary>
    public bool IsMuted => _mix.IsMuted;

    private void Notify([CallerMemberName] string? name = null)
    {
        if (PropertyChanged is not { } handler || name is null) return;
        if (!_args.TryGetValue(name, out var args))
            _args[name] = args = new PropertyChangedEventArgs(name);
        handler(this, args);
    }
}
