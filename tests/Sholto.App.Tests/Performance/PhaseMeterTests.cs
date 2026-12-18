using Sholto.App.Decks;
using Sholto.App.Performance;
using Sholto.Data;
using Sholto.TestSupport;
using Xunit;

namespace Sholto.App.Tests;

/// <summary>The phase meter over two decks at 120 BPM (beats every 0.5 s).</summary>
public class PhaseMeterTests
{
    private sealed class TwoDecks(IDeckSession deck1, IDeckSession deck2) : IDecks
    {
        public IDeckSession Deck1 { get; } = deck1;
        public IDeckSession Deck2 { get; } = deck2;
        public IDeckSession DeckFor(int deck) => deck == 0 ? Deck1 : Deck2;
    }

    private readonly PhaseDeckRig _decks = new();
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly RecordingHandler<PhaseMeterFrame> _frames = new();
    private readonly SettableFrameClock _clock = new();
    private readonly StubJogRecency _recency = new();

    private PhaseMeter Meter(DeckSessionRig deck1, DeckSessionRig deck2)
    {
        _bus.Subscribe(_frames);
        return new PhaseMeter(_clock, new TwoDecks(deck1.Session, deck2.Session), new BeatPositionReader(), _recency, _bus, new BarPhaseError(), new F9FakeMagnetSnap());
    }

    [Fact]
    public void Both_playing_decks_set_BothPlaying()
    {
        var meter = Meter(_decks.Create(120, 1.0, 3.0), _decks.Create(120, 1.0, 3.012));
        meter.OnFrame(_clock.Now);
        Assert.True(Assert.Single(_frames.Received).BothPlaying);
    }

    [Fact]
    public void A_stopped_deck_clears_BothPlaying()
    {
        var stopped = _decks.Create(120, 1.0, 3.012);
        stopped.Session.TogglePlay();
        var meter = Meter(_decks.Create(120, 1.0, 3.0), stopped);
        meter.OnFrame(_clock.Now);
        Assert.False(Assert.Single(_frames.Received).BothPlaying);
    }

    [Fact]
    public void Deck_2_twelve_ms_ahead_reads_plus_twelve()
    {
        var meter = Meter(_decks.Create(120, 1.0, 3.0), _decks.Create(120, 1.0, 3.012));

        meter.OnFrame(_clock.Now);

        var frame = Assert.Single(_frames.Received);
        Assert.True(frame.HasOffset);
        Assert.Equal(12.0, frame.OffsetMs, 0.1);
    }

    [Fact]
    public void Jogged_deck_1_behind_by_twelve_ms_must_go_forward_so_the_arrow_points_right()
    {
        _recency.LastJogAt1 = _clock.Now;
        var meter = Meter(_decks.Create(120, 1.0, 3.0), _decks.Create(120, 1.0, 3.012));
        meter.OnFrame(_clock.Now);
        var frame = Assert.Single(_frames.Received);
        Assert.Equal(1, frame.NudgedDeck);
        Assert.Equal(12.0, frame.OffsetMs, 0.1);
    }

    [Fact]
    public void Right_hand_deck_behind_must_go_forward_which_is_mirrored_to_a_left_arrow()
    {
        _recency.LastJogAt2 = _clock.Now;
        var meter = Meter(_decks.Create(120, 1.0, 3.0), _decks.Create(120, 1.0, 2.988));
        meter.OnFrame(_clock.Now);
        var frame = Assert.Single(_frames.Received);
        Assert.Equal(2, frame.NudgedDeck);
        Assert.Equal(-12.0, frame.OffsetMs, 0.1);
    }

    [Fact]
    public void A_beat_off_is_not_in_time_because_the_downbeat_is_what_counts()
    {
        // Deck 2 is exactly one beat into the bar: beat phases match, bar phases are a beat (500 ms) apart.
        _recency.LastJogAt1 = _clock.Now;
        var meter = Meter(_decks.Create(120, 1.0, 3.0), _decks.Create(120, 1.0, 3.5));
        meter.OnFrame(_clock.Now);
        var frame = Assert.Single(_frames.Received);
        Assert.Equal(1.0, frame.OffsetBeats, 0.001);
        Assert.Equal(500.0, frame.OffsetMs, 0.5);
    }

    [Fact]
    public void Bar_phases_across_the_bar_line_take_the_short_way_round()
    {
        // Deck 2 is at 0.95 of its bar, deck 1 at 0: the downbeat is 0.05 bar (100 ms) behind deck 1, not 0.95 ahead.
        _recency.LastJogAt1 = _clock.Now;
        var meter = Meter(_decks.Create(120, 1.0, 3.0), _decks.Create(120, 1.0, 4.9));
        meter.OnFrame(_clock.Now);
        Assert.Equal(-100.0, Assert.Single(_frames.Received).OffsetMs, 0.5);
    }

    [Fact]
    public void A_deck_without_a_grid_gives_no_offset()
    {
        var meter = Meter(_decks.Create(120, 1.0, 3.0), _decks.Create(120, 1.0, 3.0, withBeats: false));

        meter.OnFrame(_clock.Now);

        Assert.False(Assert.Single(_frames.Received).HasOffset);
    }

    [Fact]
    public void Nothing_is_published_when_nothing_moved_by_half_a_millisecond()
    {
        var deck2 = _decks.Create(120, 1.0, 3.012);
        var meter = Meter(_decks.Create(120, 1.0, 3.0), deck2);
        meter.OnFrame(_clock.Now);

        ((ScriptedPorts)deck2.Ports).ScriptedPlayhead.PositionFrames += 6; // 0.125 ms
        meter.OnFrame(_clock.Now);

        Assert.Single(_frames.Received);
    }
}
