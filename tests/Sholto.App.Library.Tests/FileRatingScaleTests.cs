using Sholto.App.Library;

namespace Sholto.App.Library.Tests;

public class FileRatingScaleTests
{
    private readonly FileRatingScale _scale = new();

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(31, 1)]
    [InlineData(32, 2)]
    [InlineData(64, 2)]
    [InlineData(95, 2)]
    [InlineData(96, 3)]
    [InlineData(128, 3)]
    [InlineData(159, 3)]
    [InlineData(160, 4)]
    [InlineData(196, 4)]
    [InlineData(223, 4)]
    [InlineData(224, 5)]
    [InlineData(255, 5)]
    public void A_popm_byte_maps_the_windows_media_way(int popm, int stars) =>
        Assert.Equal(stars, _scale.StarsFromPopm(popm));

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(999, 5)]
    public void A_popm_byte_out_of_range_is_clamped(int popm, int stars) =>
        Assert.Equal(stars, _scale.StarsFromPopm(popm));

    [Theory]
    [InlineData(null, 0)]
    [InlineData(0f, 0)]
    [InlineData(1f, 5)]
    [InlineData(0.5f, 3)]
    [InlineData(64 / 255f, 2)]
    [InlineData(196 / 255f, 4)]
    [InlineData(1.7f, 5)]
    [InlineData(float.NaN, 0)]
    public void A_popularity_fraction_goes_through_the_same_byte_scale(float? popularity, int stars) =>
        Assert.Equal(stars, _scale.StarsFromPopularity(popularity));
}
