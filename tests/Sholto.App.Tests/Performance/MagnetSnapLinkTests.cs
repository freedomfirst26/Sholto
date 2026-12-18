using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Performance;
using Sholto.Data;
using Sholto.TestSupport;
using Xunit;

namespace Sholto.App.Tests;

/// <summary>The magnet link: Off, Eligible and Locked, and what takes a lock away.</summary>
public class MagnetSnapLinkTests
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
    private readonly List<MagnetLink> _links = [];
    private readonly MagnetismOptions _options = new();

    private MagnetSnap Magnet(DeckSessionRig deck1, DeckSessionRig deck2)
    {
        var magnet = new MagnetSnap(new TwoDecks(deck1.Session, deck2.Session), _recency, new BeatPositionReader(), _clock,
            Options.Create(_options), new RecordingLogFactory().Create("Magnet"), new BarPhaseError());
        magnet.LinkChanged += _links.Add;
        return magnet;
    }

    [Fact]
    public void Sync_gives_a_locked_link()
    {
        var deck1 = _decks.Create(120, 1.0, 5.1);
        var deck2 = _decks.Create(120, 1.0, 9.3);
        var magnet = Magnet(deck1, deck2);

        Assert.True(magnet.SyncTo(1));
        magnet.Update();

        Assert.Equal(MagnetLink.Locked, _links[^1]);
    }

    [Fact]
    public void A_jog_after_the_lock_takes_it_away()
    {
        var magnet = Magnet(_decks.Create(120, 1.0, 5.1), _decks.Create(120, 1.0, 9.3));
        magnet.SyncTo(1);
        magnet.Update();

        _recency.LastJogAt2 = _clock.Now.AddMilliseconds(50);
        magnet.Update();

        Assert.NotEqual(MagnetLink.Locked, _links[^1]);
    }

    [Fact]
    public void A_tempo_change_after_the_lock_takes_it_away()
    {
        var deck1 = _decks.Create(120, 1.0, 5.1);
        var deck2 = _decks.Create(120, 1.0, 9.3);
        var magnet = Magnet(deck1, deck2);
        deck2.Session.SetTempoPosition(0.5);
        magnet.SyncTo(1);
        magnet.Update();

        deck2.Session.SetTempoPosition(0.9);
        magnet.Update();

        Assert.True(_links[^1] is MagnetLink.Eligible or MagnetLink.Off);
    }

    private void Advance(DeckSessionRig deck1, DeckSessionRig deck2, int ms)
    {
        _clock.Now += TimeSpan.FromMilliseconds(ms);
        ((ScriptedPorts)deck1.Ports).ScriptedPlayhead.PositionFrames += ms * 48;
        ((ScriptedPorts)deck2.Ports).ScriptedPlayhead.PositionFrames += ms * 48;
    }

    [Fact]
    public void A_small_phase_error_is_held_locked_and_nudged_not_unlocked()
    {
        var deck1 = _decks.Create(120, 1.0, 5.0);
        var deck2 = _decks.Create(120, 1.0, 9.030);
        var magnet = Magnet(deck1, deck2);
        magnet.SyncTo(1);
        magnet.Update();

        Advance(deck1, deck2, 300);
        magnet.Update();

        Assert.True(magnet.IsLocked);
        Assert.Equal(MagnetLink.Locked, _links[^1]);
        double ratio = deck2.Session.EffectiveBpm / deck1.Session.EffectiveBpm;
        Assert.InRange(ratio, 0.995, 0.9999);
    }

    [Fact]
    public void The_leaders_tempo_fader_carries_the_follower_along()
    {
        var deck1 = _decks.Create(120, 1.0, 5.0);
        var deck2 = _decks.Create(120, 1.0, 9.0);
        var magnet = Magnet(deck1, deck2);
        magnet.SyncTo(1);
        magnet.Update();

        deck1.Session.SetTempoPosition(0.6);
        Advance(deck1, deck2, 300);
        magnet.Update();

        Assert.True(magnet.IsLocked);
        Assert.Equal(deck1.Session.EffectiveBpm, deck2.Session.EffectiveBpm, 2);
    }

    [Fact]
    public void A_seek_on_the_follower_alone_unlocks()
    {
        var deck1 = _decks.Create(120, 1.0, 5.0);
        var deck2 = _decks.Create(120, 1.0, 9.0);
        var magnet = Magnet(deck1, deck2);
        magnet.SyncTo(1);
        magnet.Update();
        Advance(deck1, deck2, 300);
        magnet.Update();

        ((ScriptedPorts)deck2.Ports).ScriptedPlayhead.PositionFrames += 2 * 48000;
        Advance(deck1, deck2, 50);
        magnet.Update();

        Assert.False(magnet.IsLocked);
    }

    [Fact]
    public void A_beat_jump_on_the_leader_realigns_the_follower_and_keeps_the_lock()
    {
        var deck1 = _decks.Create(120, 1.0, 5.0);
        var deck2 = _decks.Create(120, 1.0, 9.0);
        var magnet = Magnet(deck1, deck2);
        magnet.SyncTo(1);
        magnet.Update();
        Advance(deck1, deck2, 300);
        magnet.Update();

        ((ScriptedPorts)deck1.Ports).ScriptedPlayhead.PositionFrames += 48000;
        Advance(deck1, deck2, 50);
        magnet.Update();

        Assert.True(magnet.IsLocked);
        Assert.Equal(1.0, Math.Abs(((ScriptedPorts)deck2.Ports).Spy.LastSeekRelativeSeconds!.Value), 3);
    }

    [Fact]
    public void Pausing_either_deck_unlocks()
    {
        var deck1 = _decks.Create(120, 1.0, 5.0);
        var deck2 = _decks.Create(120, 1.0, 9.0);
        var magnet = Magnet(deck1, deck2);
        magnet.SyncTo(1);
        magnet.Update();

        ((ScriptedPorts)deck1.Ports).Spy.Pause();
        Advance(deck1, deck2, 50);
        magnet.Update();

        Assert.False(magnet.IsLocked);
    }

    [Fact]
    public void A_forty_ms_offset_inside_the_settle_window_does_not_unlock()
    {
        var deck1 = _decks.Create(120, 1.0, 5.1);
        var deck2 = _decks.Create(120, 1.0, 9.3);
        var magnet = Magnet(deck1, deck2);
        magnet.SyncTo(1);
        magnet.Update();

        ((ScriptedPorts)deck2.Ports).ScriptedPlayhead.PositionFrames += (long)(0.040 * 48000);
        _clock.Now = _clock.Now + TimeSpan.FromMilliseconds(50);
        magnet.Update();

        Assert.Equal(MagnetLink.Locked, _links[^1]);
    }
}
