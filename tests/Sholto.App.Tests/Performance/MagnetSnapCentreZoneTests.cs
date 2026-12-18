using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Performance;
using Sholto.Data;
using Sholto.TestSupport;
using Xunit;

namespace Sholto.App.Tests;

/// <summary>The centre-zone snap: both decks playing, bar-phase error inside the zone for the dwell, no jog needed.</summary>
public class MagnetSnapCentreZoneTests
{
    private sealed class TwoDecks(IDeckSession deck1, IDeckSession deck2) : IDecks
    {
        public IDeckSession Deck1 { get; } = deck1;
        public IDeckSession Deck2 { get; } = deck2;
        public IDeckSession DeckFor(int deck) => deck == 0 ? Deck1 : Deck2;
    }

    private readonly PhaseDeckRig _decks = new();
    private readonly SettableFrameClock _clock = new();
    private readonly StubJogRecency _recency = new();
    private readonly MagnetismOptions _options = new();

    private MagnetSnap Magnet(DeckSessionRig deck1, DeckSessionRig deck2) =>
        new(new TwoDecks(deck1.Session, deck2.Session), _recency, new BeatPositionReader(), _clock,
            Options.Create(_options), new RecordingLogFactory().Create("Magnet"), new BarPhaseError());

    private static double? Seek(DeckSessionRig deck) => ((ScriptedPorts)deck.Ports).Spy.LastSeekRelativeSeconds;

    [Fact]
    public void Inside_the_zone_for_the_dwell_snaps_to_the_downbeat()
    {
        var deck1 = _decks.Create(120, 1.0, 3.0);
        var deck2 = _decks.Create(120, 1.0, 3.020);
        var magnet = Magnet(deck1, deck2);

        magnet.Update();
        _clock.Now += TimeSpan.FromMilliseconds(_options.CentreDwellMs + 10);
        magnet.Update();

        Assert.Equal(-0.020, Seek(deck2)!.Value, 3);
    }

    [Fact]
    public void Inside_the_zone_for_less_than_the_dwell_does_not_snap()
    {
        var deck1 = _decks.Create(120, 1.0, 3.0);
        var deck2 = _decks.Create(120, 1.0, 3.020);
        var magnet = Magnet(deck1, deck2);

        magnet.Update();
        _clock.Now += TimeSpan.FromMilliseconds(_options.CentreDwellMs / 2);
        magnet.Update();

        Assert.Null(Seek(deck2));
    }

    [Fact]
    public void Outside_the_zone_does_not_snap()
    {
        var deck1 = _decks.Create(120, 1.0, 3.0);
        var deck2 = _decks.Create(120, 1.0, 3.080);
        var magnet = Magnet(deck1, deck2);

        magnet.Update();
        _clock.Now += TimeSpan.FromMilliseconds(_options.CentreDwellMs + 10);
        magnet.Update();

        Assert.Null(Seek(deck2));
    }

    [Fact]
    public void A_beat_off_is_not_the_centre_zone_because_bars_are_what_count()
    {
        var deck1 = _decks.Create(120, 1.0, 3.0);
        var deck2 = _decks.Create(120, 1.0, 3.5);
        var magnet = Magnet(deck1, deck2);

        magnet.Update();
        _clock.Now += TimeSpan.FromMilliseconds(_options.CentreDwellMs + 10);
        magnet.Update();

        Assert.Null(Seek(deck2));
    }

    [Fact]
    public void A_deck_being_jogged_right_now_holds_the_snap_off()
    {
        var deck1 = _decks.Create(120, 1.0, 3.0);
        var deck2 = _decks.Create(120, 1.0, 3.020);
        var magnet = Magnet(deck1, deck2);

        magnet.Update();
        _clock.Now += TimeSpan.FromMilliseconds(_options.CentreDwellMs + 10);
        _recency.LastJogAt = _clock.Now;
        magnet.Update();

        Assert.Null(Seek(deck2));
    }

    [Fact]
    public void It_does_not_fire_again_while_locked()
    {
        var deck1 = _decks.Create(120, 1.0, 3.0);
        var deck2 = _decks.Create(120, 1.0, 3.020);
        var magnet = Magnet(deck1, deck2);
        magnet.Update();
        _clock.Now += TimeSpan.FromMilliseconds(_options.CentreDwellMs + 10);
        magnet.Update();
        ((ScriptedPorts)deck2.Ports).Spy.SeekRelative(0);

        // Time passes with both decks playing on, so the lock holds and nothing re-snaps.
        for (int i = 0; i < 6; i++)
        {
            int ms = (int)_options.CentreDwellMs / 2;
            _clock.Now += TimeSpan.FromMilliseconds(ms);
            ((ScriptedPorts)deck1.Ports).ScriptedPlayhead.PositionFrames += ms * 48;
            ((ScriptedPorts)deck2.Ports).ScriptedPlayhead.PositionFrames += ms * 48;
            magnet.Update();
        }

        Assert.Equal(0, Seek(deck2)!.Value);
    }
}
