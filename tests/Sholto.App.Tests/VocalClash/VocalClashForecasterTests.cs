using Microsoft.Extensions.Options;
using Sholto.App.VocalClash;
using Sholto.Data;
using Xunit;

namespace Sholto.App.Tests;

/// <summary>The vocal-clash projection at 120 BPM (a bar is 2 s, 32 bars = 64 s).</summary>
public class VocalClashForecasterTests
{
    private const double Bpm = 120;

    private readonly VocalClashForecaster _forecaster = new(Options.Create(new VocalClashOptions()));

    private static DeckVocalSnapshot Snap(double pos, double speed, bool audible, double? loopStart, double? loopEnd, params (double s, double e)[]? regions) =>
        new(pos, speed, 600, loopStart, loopEnd,
            regions?.Select(r => new VocalRegion(r.s, r.e)).ToArray(), audible, true, false, Bpm);

    private static DeckVocalSnapshot Deck(double pos, params (double s, double e)[] regions) => Snap(pos, 1.0, true, null, null, regions);

    [Fact]
    public void Synced_overlap_is_one_live_span_at_the_same_place_on_both_decks()
    {
        var f = _forecaster.Forecast(Deck(4, (20, 30)), Deck(4, (20, 25)), Bpm);

        Assert.Equal(VocalClashState.Ahead, f.State);
        Assert.True(f.Live);
        Assert.Equal(1, f.Deck1.Count);
        Assert.Equal(1, f.Deck2.Count);
        Assert.Equal(20, f.Deck1.Start(0), 6);
        Assert.Equal(25, f.Deck1.End(0), 6);
        Assert.Equal(20, f.Deck2.Start(0), 6);
        Assert.Equal(25, f.Deck2.End(0), 6);
    }

    [Fact]
    public void Unsynced_decks_get_spans_whose_lengths_are_in_the_speed_ratio()
    {
        var f = _forecaster.Forecast(Snap(0, 1.00, true, null, null, (10, 20)), Snap(0, 1.06, true, null, null, (10, 20)), Bpm);

        var len1 = f.Deck1.End(0) - f.Deck1.Start(0);
        var len2 = f.Deck2.End(0) - f.Deck2.Start(0);
        Assert.Equal(1.06, len2 / len1, 6);
    }

    [Fact]
    public void No_overlap_is_None_with_no_spans()
    {
        var f = _forecaster.Forecast(Deck(0, (10, 20)), Deck(0, (30, 40)), Bpm);

        Assert.Equal(VocalClashState.None, f.State);
        Assert.Equal(0, f.Deck1.Count);
        Assert.Equal(0, f.Deck2.Count);
    }

    [Fact]
    public void Overlap_under_way_is_Now_with_the_rest_of_it_in_bars()
    {
        var f = _forecaster.Forecast(Deck(12, (10, 20)), Deck(12, (10, 20)), Bpm);

        Assert.Equal(VocalClashState.Now, f.State);
        Assert.Equal(0, f.BarsToClash);
        Assert.Equal(4, f.ClashBars);
        Assert.Equal(10, f.Deck1.Start(0), 6);
    }

    [Fact]
    public void A_deck_without_a_vocal_map_is_Unknown_and_names_the_deck()
    {
        var f = _forecaster.Forecast(Deck(0, (10, 20)), Snap(0, 1, true, null, null, null), Bpm);

        Assert.Equal(VocalClashState.Unknown, f.State);
        Assert.Equal(2, f.UnknownDeck);
    }

    [Fact]
    public void One_silenced_side_is_Potential_with_non_live_spans()
    {
        var f = _forecaster.Forecast(Deck(0, (10, 20)), Snap(0, 1, false, null, null, (10, 20)), Bpm);

        Assert.Equal(VocalClashState.Potential, f.State);
        Assert.False(f.Live);
        Assert.Equal(1, f.Deck1.Count);
    }

    [Fact]
    public void A_looping_deck_repeats_the_clash_until_the_horizon()
    {
        // Deck 1 loops 8..12 s with vocals at 8..10, so it sings at tau 0-2, 4-6, 8-10 ...
        var looping = Snap(8, 1, true, 8, 12, (8, 10));
        var other = Deck(0, (16, 17), (20, 21), (24, 25));

        var f = _forecaster.Forecast(looping, other, Bpm);

        Assert.Equal(3, f.Deck2.Count);
        Assert.Equal(1, f.Deck1.Count);
        Assert.Equal(8, f.Deck1.Start(0), 6);
        Assert.Equal(9, f.Deck1.End(0), 6);
    }

    [Fact]
    public void An_overlap_shorter_than_half_a_second_is_dropped()
    {
        var f = _forecaster.Forecast(Deck(0, (10, 20)), Deck(0, (19.7, 30)), Bpm);

        Assert.Equal(VocalClashState.None, f.State);
    }

    [Fact]
    public void A_clash_starting_past_the_horizon_is_excluded()
    {
        var f = _forecaster.Forecast(Deck(0, (70, 80)), Deck(0, (70, 80)), Bpm);

        Assert.Equal(VocalClashState.None, f.State);
    }

    [Fact]
    public void A_clash_starting_inside_the_horizon_is_kept_unclipped()
    {
        var f = _forecaster.Forecast(Deck(0, (60, 100)), Deck(0, (60, 100)), Bpm);

        Assert.Equal(VocalClashState.Ahead, f.State);
        Assert.Equal(100, f.Deck1.End(0), 6);
    }

    [Fact]
    public void Eight_bars_at_120_BPM_is_sixteen_seconds()
    {
        var f = _forecaster.Forecast(Deck(0, (16, 20)), Deck(0, (16, 20)), Bpm);

        Assert.Equal(16, f.StartSec, 6);
        Assert.Equal(8, f.BarsToClash);
        Assert.Equal(0, f.BeatsToClash);
        Assert.Equal(2, f.ClashBars);
    }

    [Fact]
    public void Under_a_bar_away_it_reports_beats_and_is_Soon()
    {
        var f = _forecaster.Forecast(Deck(0, (1.2, 5)), Deck(0, (1.2, 5)), Bpm);

        Assert.Equal(VocalClashState.Soon, f.State);
        Assert.Equal(1, f.BarsToClash);
        Assert.Equal(3, f.BeatsToClash);
    }
}
