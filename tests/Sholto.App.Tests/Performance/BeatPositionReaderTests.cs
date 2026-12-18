using Sholto.App.Performance;
using Xunit;

namespace Sholto.App.Tests;

/// <summary>Beats every 0.5 s from 1.0 s (120 BPM), downbeats every 2.0 s from 1.0 s.</summary>
public class BeatPositionReaderTests
{
    private readonly PhaseDeckRig _decks = new();
    private readonly BeatPositionReader _reader = new();

    [Fact]
    public void On_the_first_beat_it_is_beat_1_with_no_fraction()
    {
        var p = _reader.Read(_decks.Create(120, 1.0, 1.0).Session);

        Assert.True(p.Valid);
        Assert.Equal(1, p.BeatInBar);
        Assert.Equal(0.0, p.BeatFraction, 6);
    }

    [Fact]
    public void Past_the_third_beat_it_is_beat_3_and_a_bit()
    {
        var p = _reader.Read(_decks.Create(120, 1.0, 2.26).Session);

        Assert.True(p.Valid);
        Assert.Equal(3, p.BeatInBar);
        Assert.Equal(0.52, p.BeatFraction, 6);
    }

    [Fact]
    public void Before_the_first_beat_it_is_not_valid()
    {
        Assert.False(_reader.Read(_decks.Create(120, 1.0, 0.5).Session).Valid);
    }

    [Fact]
    public void Past_the_last_beat_it_is_not_valid()
    {
        Assert.False(_reader.Read(_decks.Create(120, 1.0, 1.0 + 800 * 0.5 + 1).Session).Valid);
    }

    [Fact]
    public void An_empty_section_grid_means_four_beats_per_bar()
    {
        Assert.Equal(4, _reader.Read(_decks.Create(120, 1.0, 2.26).Session).BeatsPerBar);
    }
}
