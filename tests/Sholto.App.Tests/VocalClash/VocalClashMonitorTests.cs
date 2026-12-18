using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.VocalClash;
using Sholto.Data;
using Sholto.TestSupport;
using Sholto.TestSupport.Allocation;
using Xunit;

namespace Sholto.App.Tests;

/// <summary>The vocal-clash monitor over two scripted decks at 120 BPM.</summary>
public class VocalClashMonitorTests
{
    private sealed class TwoDecks(IDeckSession deck1, IDeckSession deck2) : IDecks
    {
        public IDeckSession Deck1 { get; } = deck1;
        public IDeckSession Deck2 { get; } = deck2;
        public IDeckSession DeckFor(int deck) => deck == 0 ? Deck1 : Deck2;
    }

    private readonly PhaseDeckRig _rig = new();
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly RecordingHandler<VocalClashSpansChanged> _spans = new();
    private readonly RecordingHandler<VocalClashWarning> _warnings = new();
    private readonly SettableFrameClock _clock = new();
    private readonly FakeDeckVocalSnapshotReader _reader = new();
    private readonly IDeckSession _d1;
    private readonly IDeckSession _d2;
    private readonly VocalClashMonitor _monitor;

    public VocalClashMonitorTests()
    {
        _d1 = _rig.Create(120, 1.0, 3.0).Session;
        _d2 = _rig.Create(120, 1.0, 3.0).Session;
        _bus.Subscribe(_spans);
        _bus.Subscribe(_warnings);
        var options = Options.Create(new VocalClashOptions());
        _monitor = new VocalClashMonitor(_clock, new TwoDecks(_d1, _d2), _reader, new VocalClashForecaster(options), _bus, options);
    }

    private static DeckVocalSnapshot Snap(double pos, bool audible = true, bool playing = true, bool frozen = false) =>
        new(pos, 1.0, 600, null, null, [new VocalRegion(20, 30)], audible, playing, frozen, 120);

    private void Script(DeckVocalSnapshot a, DeckVocalSnapshot b)
    {
        _reader.Set(_d1, a);
        _reader.Set(_d2, b);
    }

    [Fact]
    public void A_stopped_deck_publishes_None_and_empty_spans()
    {
        Script(Snap(4), Snap(4, playing: false));

        _monitor.OnFrame(_clock.Now);

        Assert.Equal(VocalClashState.None, Assert.Single(_warnings.Received).State);
        Assert.Equal(2, _spans.Received.Count);
        Assert.All(_spans.Received, s => Assert.Empty(s.Spans));
    }

    [Fact]
    public void Sixty_steady_frames_publish_the_spans_once()
    {
        Script(Snap(4), Snap(4));

        for (var i = 0; i < 60; i++) _monitor.OnFrame(_clock.Now);

        Assert.Equal(2, _spans.Received.Count);
        Assert.Single(_warnings.Received);
        Assert.Equal(VocalClashState.Ahead, _warnings.Received[0].State);
        Assert.Equal(8, _warnings.Received[0].BarsToClash);
    }

    [Fact]
    public void A_seek_republishes()
    {
        Script(Snap(4), Snap(4));
        _monitor.OnFrame(_clock.Now);
        _spans.Received.Clear();

        Script(Snap(4), Snap(6));
        _monitor.OnFrame(_clock.Now);

        Assert.Equal(2, _spans.Received.Count);
    }

    [Fact]
    public void Scrubbing_freezes_publishing_until_released()
    {
        Script(Snap(4), Snap(4));
        _monitor.OnFrame(_clock.Now);
        _spans.Received.Clear();
        _warnings.Received.Clear();

        Script(Snap(4, frozen: true), Snap(9));
        _monitor.OnFrame(_clock.Now);
        Assert.Empty(_spans.Received);
        Assert.Empty(_warnings.Received);

        Script(Snap(4), Snap(9));
        _monitor.OnFrame(_clock.Now);
        Assert.NotEmpty(_spans.Received);
    }

    [Fact]
    public void Raising_the_fader_turns_Potential_into_Ahead()
    {
        Script(Snap(4), Snap(4, audible: false));
        _monitor.OnFrame(_clock.Now);
        Assert.Equal(VocalClashState.Potential, _warnings.Received[^1].State);
        Assert.False(_spans.Received[^1].Spans[0].Live);

        Script(Snap(4), Snap(4));
        _monitor.OnFrame(_clock.Now);

        Assert.Equal(VocalClashState.Ahead, _warnings.Received[^1].State);
        Assert.True(_spans.Received[^1].Spans[0].Live);
    }

    [Fact]
    public void Steady_frames_allocate_nothing_after_warm_up()
    {
        Script(Snap(4), Snap(4));
        for (var i = 0; i < 2_000; i++) _monitor.OnFrame(_clock.Now);

        var result = new AllocationWindows(5).Measure(() =>
        {
            for (var i = 0; i < 10_000; i++) _monitor.OnFrame(_clock.Now);
        });

        Assert.True(result.AllocatingWindows <= 1, result.ToString());
    }
}
