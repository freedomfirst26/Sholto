using Sholto.Interface.Bench.Phrases;

namespace Sholto.Interface.Bench.Tests.Phrases;

public sealed class PhraseBoundaryMatcherTests
{
    private readonly PhraseBoundaryMatcher _matcher = new();

    [Fact]
    public void OneBoundaryServesOnlyOneLabel()
    {
        var matching = _matcher.Match([10.0, 10.2], [10.1], 0.5);

        Assert.Equal(1, matching.Matched);
        Assert.True(matching.DetectedMatched.Single());
    }

    [Fact]
    public void ABoundaryOutsideTheToleranceIsNotMatched()
    {
        var matching = _matcher.Match([10.0], [13.5], 3.0);

        Assert.Equal(0, matching.Matched);
        Assert.False(matching.DetectedMatched.Single());
    }

    [Fact]
    public void TheToleranceIsInclusive()
    {
        Assert.Equal(1, _matcher.Match([10.0], [13.0], 3.0).Matched);
    }

    [Fact]
    public void ClosestPairsAreTakenFirstSoALabelDoesNotStealAFartherBoundary()
    {
        // 11 is 1 s from label 10 and 1 s from label 12; 9.8 is only near label 10.
        var matching = _matcher.Match([10.0, 12.0], [9.8, 12.1], 3.0);

        Assert.Equal(2, matching.Matched);
    }

    [Fact]
    public void NothingDetectedMatchesNothing()
    {
        Assert.Equal(0, _matcher.Match([10.0], [], 3.0).Matched);
    }
}
