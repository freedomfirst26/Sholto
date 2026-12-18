using Sholto.Data;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller;

/// <summary>Maps App state events to the controller's LEDs, and keeps the last value of each so the
/// lights can be repainted. Which LED shows what lives here: play state is the PLAY LED (solid
/// while playing, blinking with the end-of-track flash), IN and OUT are lit while a loop is engaged, the
/// track-loaded light follows the deck holding a track, each channel meter follows the deck's post-fader level, the cue buttons light with headphone/master
/// cue, the transport CUE button's light follows the App (lit at the cue point, blinking away from it), and the pad page lights its page light and puts the hardware into the same pad mode. Pad
/// lights are on/off only (the cue colours are shown on screen). Each page's pads: HOT CUE lights each
/// pad with a saved cue; PAD FX1 pad 1 is the echo (lit while on) and pad 2 the roll (always lit);
/// BEAT JUMP and BEAT LOOP pads are all lit; SAMPLER pads 1-3 are lit while their stem is audible and
/// pads 5-7 while it is the only audible one; KEYBOARD, PAD FX2 and KEY SHIFT pads have no job and stay
/// dark.</summary>
public sealed class ControllerFeedback(IControlSurface surface, IEventSubscriber subscriber)
    : IControllerFeedback,
      IEventHandler<DeckPlayStateChanged>, IEventHandler<StemMuteChanged>, IEventHandler<EchoChanged>,
      IEventHandler<HeadphoneCueChanged>, IEventHandler<MasterCueChanged>, IEventHandler<PadPageChanged>,
      IEventHandler<InspectModeChanged>, IEventHandler<DeckHotCuesChanged>,
      IEventHandler<DeckCueLightChanged>, IEventHandler<DeckLoopChanged>, IEventHandler<DeckContentChanged>,
      IEventHandler<DeckLevelChanged>
{
    private const int Decks = 2;
    private const int PadsPerPage = 8;
    private const int Stems = StemMuteChanged.StemsPerDeck;
    // The pads of the PAD FX1 and SAMPLER pages that are lit by something (0-based).
    private const int EchoPad = 0;
    private const int RollPad = 1;
    private const int CrushPad = 2;
    private const int TransPad = 3;
    private const int SoloPadBase = 4;   // pads 5-7 solo vocals / instrumental / drums
    // Stem index (0 drums, 1 vocals, 2 instrumental) -> its pad offset: pad 1 is vocals, 2 instrumental, 3 drums.
    private int PadOfStem(int stem) => (stem + 2) % Stems;

    private readonly IControlSurface _surface = surface;
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly bool[] _play = new bool[Decks];
    private readonly bool[] _loop = new bool[Decks];
    private readonly bool[] _loaded = new bool[Decks];
    private readonly bool[,] _stemLit = new bool[Decks, StemMuteChanged.StemsPerDeck];
    private readonly bool[] _echo = new bool[Decks];
    private readonly PadLight[,] _hotCueLight = new PadLight[Decks, PadsPerPage];
    private readonly bool[] _headphoneCue = new bool[Decks];
    private readonly bool[] _transportCue = new bool[Decks];
    private readonly PadPage[] _padPage = [PadPage.HotCue, PadPage.HotCue];
    private bool _masterCue;
    private bool _inspecting;
    private readonly List<IDisposable> _subscriptions = [];

    public void Subscribe()
    {
        Unsubscribe();
        _subscriptions.Add(_subscriber.Subscribe<DeckPlayStateChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<StemMuteChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<EchoChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<HeadphoneCueChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<MasterCueChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<PadPageChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<InspectModeChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckHotCuesChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckCueLightChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckLoopChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckContentChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckLevelChanged>(this));
        // Nothing publishes the pads that are always lit, so paint them here (and again on a reconnect,
        // which resubscribes).
        for (var deck = 0; deck < Decks; deck++) PaintStaticPads(deck);
    }

    public void Resubscribe() => Subscribe();

    public void Reapply()
    {
        for (var deck = 0; deck < Decks; deck++)
        {
            _surface.SetPlayLight(deck, _play[deck]);
            _surface.SetBeatSyncLight(deck, _play[deck]);
            _surface.SetLoopLights(deck, _loop[deck]);
            _surface.SetTrackLoadedLight(deck, _loaded[deck]);
            PaintHotCuePads(deck);
            PaintEchoPad(deck);
            PaintSamplerPads(deck);
            PaintStaticPads(deck);
            _surface.SetHeadphoneCueLight(deck, _headphoneCue[deck]);
            _surface.SetTransportCueLight(deck, _transportCue[deck]);
            _surface.SetPadPage(deck, _padPage[deck]);
        }
        _surface.SetMasterCueLight(_masterCue);
    }

    /// <summary>The App's Inspect mode ended: no state changed while it was on (the controller's commands
    /// were only echoed), but the DJ may have pressed a pad-mode button away from the App's page, so
    /// repaint every light from the cache. Turning Inspect on needs nothing.</summary>
    public void Handle(in InspectModeChanged e)
    {
        var wasInspecting = _inspecting;
        _inspecting = e.On;
        if (wasInspecting && !e.On) Reapply();
    }

    public void Handle(in DeckPlayStateChanged e)
    {
        if (!InRange(e.Deck)) return;
        _play[e.Deck] = e.Phase switch
        {
            PlayPhase.Playing => true,
            PlayPhase.Ending => e.EndFlashOn,
            _ => false,
        };
        _surface.SetPlayLight(e.Deck, _play[e.Deck]);
        _surface.SetBeatSyncLight(e.Deck, _play[e.Deck]);
    }

    public void Handle(in DeckLoopChanged e)
    {
        if (!InRange(e.Deck)) return;
        _loop[e.Deck] = e.Active;
        _surface.SetLoopLights(e.Deck, e.Active);
    }

    public void Handle(in DeckContentChanged e)
    {
        if (!InRange(e.Deck)) return;
        _loaded[e.Deck] = e.IsLoaded;
        _surface.SetTrackLoadedLight(e.Deck, e.IsLoaded);
    }

    /// <summary>The meter is not cached: it is a stream, and the surface sends only a changed value.</summary>
    public void Handle(in DeckLevelChanged e)
    {
        if (InRange(e.Deck)) _surface.SetLevelMeter(e.Deck, e.Level);
    }

    public void Handle(in StemMuteChanged e)
    {
        if (!InRange(e.Deck) || e.Stem < 0 || e.Stem >= StemMuteChanged.StemsPerDeck) return;
        _stemLit[e.Deck, e.Stem] = !e.Muted;
        PaintSamplerPads(e.Deck);
    }

    public void Handle(in EchoChanged e)
    {
        if (!InRange(e.Deck)) return;
        _echo[e.Deck] = e.On;
        PaintEchoPad(e.Deck);
    }

    public void Handle(in DeckHotCuesChanged e)
    {
        if (!InRange(e.Deck)) return;
        for (var pad = 0; pad < PadsPerPage; pad++) _hotCueLight[e.Deck, pad] = PadLight.Off;
        foreach (var cue in e.Cues)
            if ((uint)cue.Pad < PadsPerPage) _hotCueLight[e.Deck, cue.Pad] = PadLight.On;
        PaintHotCuePads(e.Deck);
    }

    public void Handle(in DeckCueLightChanged e)
    {
        if (!InRange(e.Deck)) return;
        _transportCue[e.Deck] = e.On;
        _surface.SetTransportCueLight(e.Deck, e.On);
    }

    public void Handle(in HeadphoneCueChanged e)
    {
        if (!InRange(e.Deck)) return;
        _headphoneCue[e.Deck] = e.On;
        _surface.SetHeadphoneCueLight(e.Deck, e.On);
    }

    public void Handle(in MasterCueChanged e)
    {
        _masterCue = e.On;
        _surface.SetMasterCueLight(e.On);
    }

    public void Handle(in PadPageChanged e)
    {
        if (!InRange(e.Deck)) return;
        _padPage[e.Deck] = e.Page;
        _surface.SetPadPage(e.Deck, e.Page);
    }

    public void Dispose() => Unsubscribe();

    private void PaintHotCuePads(int deck)
    {
        for (var pad = 0; pad < PadsPerPage; pad++)
            _surface.SetPadLight(deck, PadPage.HotCue, pad, _hotCueLight[deck, pad]);
    }

    private void PaintEchoPad(int deck) =>
        _surface.SetPadLight(deck, PadPage.PadFx1, EchoPad, _echo[deck] ? PadLight.On : PadLight.Off);

    /// <summary>Pads 1-3 are lit while their stem is audible, pads 5-7 while it is the only audible one,
    /// pads 4 and 8 stay dark.</summary>
    private void PaintSamplerPads(int deck)
    {
        for (var stem = 0; stem < Stems; stem++)
        {
            _surface.SetPadLight(deck, PadPage.Sampler, PadOfStem(stem), _stemLit[deck, stem] ? PadLight.On : PadLight.Off);
            _surface.SetPadLight(deck, PadPage.Sampler, SoloPadBase + PadOfStem(stem), OnlyAudible(deck, stem) ? PadLight.On : PadLight.Off);
        }
    }

    private bool OnlyAudible(int deck, int stem)
    {
        for (var other = 0; other < Stems; other++)
            if (_stemLit[deck, other] != (other == stem)) return false;
        return true;
    }

    /// <summary>The pads no event drives: the roll, crush and trans pads are always lit, and so is every BEAT JUMP and BEAT LOOP
    /// pad; every pad of the pages with no job (KEYBOARD, PAD FX2, KEY SHIFT) is dark.</summary>
    private void PaintStaticPads(int deck)
    {
        _surface.SetPadLight(deck, PadPage.PadFx1, RollPad, PadLight.On);
        _surface.SetPadLight(deck, PadPage.PadFx1, CrushPad, PadLight.On);
        _surface.SetPadLight(deck, PadPage.PadFx1, TransPad, PadLight.On);
        for (var pad = 0; pad < PadsPerPage; pad++)
        {
            _surface.SetPadLight(deck, PadPage.BeatJump, pad, PadLight.On);
            _surface.SetPadLight(deck, PadPage.BeatLoop, pad, PadLight.On);
            _surface.SetPadLight(deck, PadPage.Keyboard, pad, PadLight.Off);
            _surface.SetPadLight(deck, PadPage.PadFx2, pad, PadLight.Off);
            _surface.SetPadLight(deck, PadPage.KeyShift, pad, PadLight.Off);
        }
    }

    private void Unsubscribe()
    {
        foreach (var s in _subscriptions) s.Dispose();
        _subscriptions.Clear();
    }

    private bool InRange(int deck) => deck is >= 0 and < Decks;
}
