using Sholto.App.BeatTracking.Tracking;

namespace Sholto.App.BeatTracking.Tests;

public sealed class PeakPickerTests
{
    private readonly PeakPicker _picker = new();

    [Fact]
    public void A_peak_needs_a_positive_logit_and_to_be_the_local_maximum()
    {
        var x = new float[30];
        x[5] = 1; x[6] = 0.5f;   // 5 is a peak
        x[15] = -1;              // negative: ignored
        x[20] = 2; x[22] = 1;    // 22 is within 3 of a larger value
        Assert.Equal(new[] { 5.0, 20.0 }, _picker.Pick(x));
    }

    [Fact]
    public void Three_adjacent_equal_peaks_merge_by_a_running_mean_that_the_third_falls_outside_of()
    {
        // The reference deduplication compares each peak with the running mean: 9 and 10 merge to 9.5,
        // and 11 is then 1.5 away, so it stands alone.
        var x = new float[20];
        x[9] = 1; x[10] = 1; x[11] = 1;
        Assert.Equal(new[] { 9.5, 11.0 }, _picker.Pick(x));
    }

    [Fact]
    public void Two_equal_neighbours_merge_to_a_half_frame()
    {
        var x = new float[20];
        x[9] = 1; x[10] = 1;
        Assert.Equal(new[] { 9.5 }, _picker.Pick(x));
    }

    [Fact]
    public void Peaks_more_than_one_frame_apart_stay_separate()
    {
        var x = new float[20];
        x[5] = 1; x[8] = 1;
        Assert.Equal(new[] { 5.0, 8.0 }, _picker.Pick(x));
    }
}
